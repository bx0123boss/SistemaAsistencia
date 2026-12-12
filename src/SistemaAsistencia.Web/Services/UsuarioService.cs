using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de administración de usuarios y asignación de roles.
/// </summary>
public class UsuarioService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public UsuarioService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<List<Rol>> ObtenerRolesActivosAsync()
    {
        var roles = new List<Rol>();
        const string sql = @"
            SELECT Id, Nombre, Descripcion, Activo, FechaCreacion
            FROM dbo.Roles
            WHERE Activo = 1
            ORDER BY Nombre;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            roles.Add(new Rol
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Descripcion = reader.IsDBNull(2) ? null : reader.GetString(2),
                Activo = reader.GetBoolean(3),
                FechaCreacion = reader.GetDateTime(4)
            });
        }

        return roles;
    }

    public async Task<List<UsuarioListadoDto>> ObtenerTodosAsync()
    {
        var usuarios = new Dictionary<int, UsuarioListadoDto>();

        const string sql = @"
            SELECT
                u.Id,
                u.NombreUsuario,
                u.NombreCompleto,
                u.Email,
                u.Activo,
                u.FechaCreacion,
                u.UltimoAcceso,
                r.Id AS RolId,
                r.Nombre AS RolNombre
            FROM dbo.Usuarios u
            LEFT JOIN dbo.UsuarioRoles ur ON ur.UsuarioId = u.Id
            LEFT JOIN dbo.Roles r ON r.Id = ur.RolId AND r.Activo = 1
            ORDER BY u.NombreCompleto, u.Id, r.Nombre;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            int id = reader.GetInt32(0);
            if (!usuarios.TryGetValue(id, out var dto))
            {
                dto = new UsuarioListadoDto
                {
                    Id = id,
                    NombreUsuario = reader.GetString(1),
                    NombreCompleto = reader.GetString(2),
                    Email = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Activo = reader.GetBoolean(4),
                    FechaCreacion = reader.GetDateTime(5),
                    UltimoAcceso = reader.IsDBNull(6) ? null : reader.GetDateTime(6)
                };
                usuarios[id] = dto;
            }

            if (!reader.IsDBNull(7))
            {
                dto.RolesIds.Add(reader.GetInt32(7));
                dto.Roles.Add(reader.GetString(8));
            }
        }

        return usuarios.Values.ToList();
    }

    public async Task<int> CrearAsync(UsuarioCrearDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlDup = "SELECT COUNT(1) FROM dbo.Usuarios WHERE NombreUsuario = @NombreUsuario;";
            await using (var cmdDup = new SqlCommand(sqlDup, con, tx))
            {
                cmdDup.Parameters.AddWithValue("@NombreUsuario", dto.NombreUsuario.Trim());
                if (Convert.ToInt32(await cmdDup.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException($"El usuario '{dto.NombreUsuario.Trim()}' ya existe.");
            }

            const string sqlInsert = @"
                INSERT INTO dbo.Usuarios (NombreUsuario, NombreCompleto, Email, PasswordHash, Activo)
                OUTPUT INSERTED.Id
                VALUES (@NombreUsuario, @NombreCompleto, @Email, @PasswordHash, @Activo);";

            int nuevoId;
            await using (var cmd = new SqlCommand(sqlInsert, con, tx))
            {
                cmd.Parameters.AddWithValue("@NombreUsuario", dto.NombreUsuario.Trim());
                cmd.Parameters.AddWithValue("@NombreCompleto", dto.NombreCompleto.Trim());
                cmd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(dto.Email) ? DBNull.Value : dto.Email.Trim());
                cmd.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(dto.Password));
                cmd.Parameters.AddWithValue("@Activo", dto.Activo);
                nuevoId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
            }

            await AsignarRolesAsync(con, tx, nuevoId, dto.RolesIds);

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "Usuarios", nuevoId.ToString(), "CREAR",
                null,
                new { dto.NombreUsuario, dto.NombreCompleto, dto.Email, dto.Activo, dto.RolesIds });

            await tx.CommitAsync();
            return nuevoId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task ActualizarAsync(UsuarioActualizarDto dto, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            object? valoresAnteriores = null;
            const string sqlPrev = @"
                SELECT NombreCompleto, Email, Activo
                FROM dbo.Usuarios
                WHERE Id = @Id;";

            await using (var cmdPrev = new SqlCommand(sqlPrev, con, tx))
            {
                cmdPrev.Parameters.AddWithValue("@Id", dto.Id);
                await using var reader = await cmdPrev.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("El usuario especificado no existe.");

                valoresAnteriores = new
                {
                    NombreCompleto = reader.GetString(0),
                    Email = reader.IsDBNull(1) ? null : reader.GetString(1),
                    Activo = reader.GetBoolean(2)
                };
            }

            bool cambiaPassword = !string.IsNullOrWhiteSpace(dto.NuevaPassword);
            string sqlUpdate = cambiaPassword
                ? @"
                    UPDATE dbo.Usuarios
                    SET NombreCompleto = @NombreCompleto,
                        Email = @Email,
                        Activo = @Activo,
                        PasswordHash = @PasswordHash
                    WHERE Id = @Id;"
                : @"
                    UPDATE dbo.Usuarios
                    SET NombreCompleto = @NombreCompleto,
                        Email = @Email,
                        Activo = @Activo
                    WHERE Id = @Id;";

            await using (var cmdUpd = new SqlCommand(sqlUpdate, con, tx))
            {
                cmdUpd.Parameters.AddWithValue("@Id", dto.Id);
                cmdUpd.Parameters.AddWithValue("@NombreCompleto", dto.NombreCompleto.Trim());
                cmdUpd.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(dto.Email) ? DBNull.Value : dto.Email.Trim());
                cmdUpd.Parameters.AddWithValue("@Activo", dto.Activo);
                if (cambiaPassword)
                    cmdUpd.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(dto.NuevaPassword!));

                await cmdUpd.ExecuteNonQueryAsync();
            }

            const string sqlDelRoles = "DELETE FROM dbo.UsuarioRoles WHERE UsuarioId = @UsuarioId;";
            await using (var cmdDel = new SqlCommand(sqlDelRoles, con, tx))
            {
                cmdDel.Parameters.AddWithValue("@UsuarioId", dto.Id);
                await cmdDel.ExecuteNonQueryAsync();
            }

            await AsignarRolesAsync(con, tx, dto.Id, dto.RolesIds);

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "Usuarios", dto.Id.ToString(), "ACTUALIZAR",
                valoresAnteriores,
                new { dto.NombreCompleto, dto.Email, dto.Activo, dto.RolesIds, PasswordActualizada = cambiaPassword });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task AsignarRolesAsync(SqlConnection con, SqlTransaction tx, int usuarioId, IEnumerable<int> rolesIds)
    {
        const string sqlInsertRol = @"
            INSERT INTO dbo.UsuarioRoles (UsuarioId, RolId)
            VALUES (@UsuarioId, @RolId);";

        foreach (int rolId in rolesIds.Distinct())
        {
            await using var cmdRol = new SqlCommand(sqlInsertRol, con, tx);
            cmdRol.Parameters.AddWithValue("@UsuarioId", usuarioId);
            cmdRol.Parameters.AddWithValue("@RolId", rolId);
            await cmdRol.ExecuteNonQueryAsync();
        }
    }
}
