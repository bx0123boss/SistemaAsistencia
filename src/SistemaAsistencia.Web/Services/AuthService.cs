using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio de autenticación y verificación de acceso inicial.
/// </summary>
public class AuthService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public AuthService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<bool> HayUsuariosAsync()
    {
        const string sql = "SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Usuarios) THEN 1 ELSE 0 END;";
        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        var result = await cmd.ExecuteScalarAsync();
        return Convert.ToInt32(result) == 1;
    }

    public async Task<UsuarioSesionDto?> AutenticarAsync(string nombreUsuario, string password)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(password))
            return null;

        await using var con = await _conexion.AbrirConexionAsync();

        int usuarioId;
        string usuarioNormalizado;
        string nombreCompleto;
        string passwordHash;
        bool activo;

        const string sqlUsuario = @"
            SELECT Id, NombreUsuario, NombreCompleto, PasswordHash, Activo
            FROM dbo.Usuarios
            WHERE NombreUsuario = @NombreUsuario;";

        await using (var cmd = new SqlCommand(sqlUsuario, con))
        {
            cmd.Parameters.AddWithValue("@NombreUsuario", nombreUsuario.Trim());
            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            usuarioId = reader.GetInt32(0);
            usuarioNormalizado = reader.GetString(1);
            nombreCompleto = reader.GetString(2);
            passwordHash = reader.GetString(3);
            activo = reader.GetBoolean(4);
        }

        if (!activo || !PasswordHasher.Verify(password, passwordHash))
        {
            await _auditoria.RegistrarAsync(
                con, null, usuarioId, "Usuarios", usuarioId.ToString(), "LOGIN_FALLIDO",
                null, new { NombreUsuario = usuarioNormalizado, Motivo = activo ? "Contraseña incorrecta" : "Usuario inactivo" });
            return null;
        }

        const string sqlUltimoAcceso = "UPDATE dbo.Usuarios SET UltimoAcceso = SYSUTCDATETIME() WHERE Id = @Id;";
        await using (var cmdUpdate = new SqlCommand(sqlUltimoAcceso, con))
        {
            cmdUpdate.Parameters.AddWithValue("@Id", usuarioId);
            await cmdUpdate.ExecuteNonQueryAsync();
        }

        var roles = await ObtenerRolesUsuarioAsync(con, usuarioId);
        var permisos = await ObtenerPermisosUsuarioAsync(con, usuarioId);

        await _auditoria.RegistrarAsync(
            con, null, usuarioId, "Usuarios", usuarioId.ToString(), "LOGIN",
            null, new { NombreUsuario = usuarioNormalizado });

        return new UsuarioSesionDto
        {
            Id = usuarioId,
            NombreUsuario = usuarioNormalizado,
            NombreCompleto = nombreCompleto,
            Roles = roles,
            Permisos = permisos
        };
    }

    /// <summary>
    /// Crea el primer usuario Administrador únicamente cuando no existen usuarios registrados.
    /// </summary>
    public async Task<int> CrearPrimerAdministradorAsync(string nombreUsuario, string nombreCompleto, string password)
    {
        if (string.IsNullOrWhiteSpace(nombreUsuario) || string.IsNullOrWhiteSpace(nombreCompleto) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("Todos los campos son obligatorios para crear el administrador inicial.");

        if (password.Length < 6)
            throw new InvalidOperationException("La contraseña debe tener al menos 6 caracteres.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlExiste = "SELECT COUNT(1) FROM dbo.Usuarios WITH (UPDLOCK, HOLDLOCK);";
            await using (var cmdExiste = new SqlCommand(sqlExiste, con, tx))
            {
                int total = Convert.ToInt32(await cmdExiste.ExecuteScalarAsync());
                if (total > 0)
                    throw new InvalidOperationException("Ya existen usuarios registrados en el sistema.");
            }

            const string sqlInsertUsuario = @"
                INSERT INTO dbo.Usuarios (NombreUsuario, NombreCompleto, PasswordHash, Activo)
                OUTPUT INSERTED.Id
                VALUES (@NombreUsuario, @NombreCompleto, @PasswordHash, 1);";

            int nuevoUsuarioId;
            await using (var cmdInsert = new SqlCommand(sqlInsertUsuario, con, tx))
            {
                cmdInsert.Parameters.AddWithValue("@NombreUsuario", nombreUsuario.Trim());
                cmdInsert.Parameters.AddWithValue("@NombreCompleto", nombreCompleto.Trim());
                cmdInsert.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(password));
                nuevoUsuarioId = Convert.ToInt32(await cmdInsert.ExecuteScalarAsync());
            }

            const string sqlAsignarRol = @"
                INSERT INTO dbo.UsuarioRoles (UsuarioId, RolId)
                SELECT @UsuarioId, Id
                FROM dbo.Roles
                WHERE Nombre = N'Administrador';";

            await using (var cmdRol = new SqlCommand(sqlAsignarRol, con, tx))
            {
                cmdRol.Parameters.AddWithValue("@UsuarioId", nuevoUsuarioId);
                await cmdRol.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, nuevoUsuarioId, "Usuarios", nuevoUsuarioId.ToString(), "CREAR_ADMIN_INICIAL",
                null, new { NombreUsuario = nombreUsuario.Trim(), NombreCompleto = nombreCompleto.Trim() });

            await tx.CommitAsync();
            return nuevoUsuarioId;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private static async Task<List<string>> ObtenerRolesUsuarioAsync(SqlConnection con, int usuarioId)
    {
        var roles = new List<string>();
        const string sql = @"
            SELECT r.Nombre
            FROM dbo.UsuarioRoles ur
            INNER JOIN dbo.Roles r ON r.Id = ur.RolId
            WHERE ur.UsuarioId = @UsuarioId AND r.Activo = 1
            ORDER BY r.Nombre;";

        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            roles.Add(reader.GetString(0));
        }

        return roles;
    }

    private static async Task<List<string>> ObtenerPermisosUsuarioAsync(SqlConnection con, int usuarioId)
    {
        var permisos = new List<string>();
        const string sql = @"
            SELECT DISTINCT p.Clave
            FROM dbo.UsuarioRoles ur
            INNER JOIN dbo.Roles r ON r.Id = ur.RolId
            INNER JOIN dbo.RolPermisos rp ON rp.RolId = r.Id
            INNER JOIN dbo.PermisosSistema p ON p.Id = rp.PermisoId
            WHERE ur.UsuarioId = @UsuarioId AND r.Activo = 1 AND p.Activo = 1
            ORDER BY p.Clave;";

        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            permisos.Add(reader.GetString(0));
        }

        return permisos;
    }
}
