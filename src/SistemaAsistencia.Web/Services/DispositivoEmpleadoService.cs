using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Administra los dispositivos móviles vinculados a un empleado.
/// El secreto del navegador nunca se guarda: solo su hash SHA-256.
/// </summary>
public class DispositivoEmpleadoService
{
    private readonly Conexion _conexion;
    private readonly AuditoriaService _auditoria;

    public DispositivoEmpleadoService(Conexion conexion, AuditoriaService auditoria)
    {
        _conexion = conexion;
        _auditoria = auditoria;
    }

    public async Task<DispositivoEmpleadoDto?> ObtenerDispositivoActivoAsync(int empleadoId)
    {
        const string sql = @"
            SELECT TOP (1) Id, EmpleadoId, NombreDispositivo, FechaVinculacion, Activo
            FROM dbo.DispositivosEmpleado
            WHERE EmpleadoId = @EmpleadoId AND Activo = 1;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new DispositivoEmpleadoDto
        {
            Id = reader.GetInt32(0),
            EmpleadoId = reader.GetInt32(1),
            NombreDispositivo = reader.IsDBNull(2) ? null : reader.GetString(2),
            FechaVinculacion = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
            Activo = reader.GetBoolean(4)
        };
    }

    public async Task<DispositivoEmpleado?> ObtenerActivoPorLlaveAsync(string llaveHash)
    {
        string hash = NormalizarHash(llaveHash);
        if (!EsHashSha256Valido(hash))
            return null;

        const string sql = @"
            SELECT TOP (1) Id, EmpleadoId, LlaveHash, TokenActivacion, TokenActivacionExpira,
                          NombreDispositivo, FechaVinculacion, Activo
            FROM dbo.DispositivosEmpleado
            WHERE LlaveHash = @LlaveHash AND Activo = 1;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@LlaveHash", hash);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new DispositivoEmpleado
        {
            Id = reader.GetInt32(0),
            EmpleadoId = reader.GetInt32(1),
            LlaveHash = reader.IsDBNull(2) ? null : reader.GetString(2),
            TokenActivacion = reader.IsDBNull(3) ? null : reader.GetString(3),
            TokenActivacionExpira = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            NombreDispositivo = reader.IsDBNull(5) ? null : reader.GetString(5),
            FechaVinculacion = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            Activo = reader.GetBoolean(7)
        };
    }

    public async Task<DispositivoTokenActivacionDto> CrearTokenActivacionAsync(int empleadoId, int? operadorUsuarioId)
    {
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        DateTime expira = DateTime.UtcNow.AddMinutes(15);

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlEmpleado = @"
                SELECT TOP (1) Activo
                FROM dbo.Empleados
                WHERE Id = @EmpleadoId;";

            await using (var cmdEmpleado = new SqlCommand(sqlEmpleado, con, tx))
            {
                cmdEmpleado.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                object? activoObj = await cmdEmpleado.ExecuteScalarAsync();
                if (activoObj is null || activoObj == DBNull.Value)
                    throw new InvalidOperationException("El empleado no existe.");
                if (!Convert.ToBoolean(activoObj))
                    throw new InvalidOperationException("El empleado está inactivo; no se puede vincular un dispositivo.");
            }

            // Un nuevo enlace invalida cualquier token de activación pendiente del empleado.
            const string sqlLimpiarTokens = @"
                UPDATE dbo.DispositivosEmpleado
                SET TokenActivacion = NULL,
                    TokenActivacionExpira = NULL
                WHERE EmpleadoId = @EmpleadoId
                  AND TokenActivacion IS NOT NULL;";

            await using (var cmdLimpiar = new SqlCommand(sqlLimpiarTokens, con, tx))
            {
                cmdLimpiar.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                await cmdLimpiar.ExecuteNonQueryAsync();
            }

            const string sqlInsert = @"
                INSERT INTO dbo.DispositivosEmpleado
                    (EmpleadoId, LlaveHash, TokenActivacion, TokenActivacionExpira, NombreDispositivo, FechaVinculacion, Activo)
                OUTPUT INSERTED.Id
                VALUES
                    (@EmpleadoId, NULL, @TokenActivacion, @TokenActivacionExpira, NULL, NULL, 0);";

            long nuevoId;
            await using (var cmdInsert = new SqlCommand(sqlInsert, con, tx))
            {
                cmdInsert.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                cmdInsert.Parameters.AddWithValue("@TokenActivacion", token);
                cmdInsert.Parameters.AddWithValue("@TokenActivacionExpira", expira);
                nuevoId = Convert.ToInt64(await cmdInsert.ExecuteScalarAsync());
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "DispositivosEmpleado", nuevoId.ToString(), "CREAR_TOKEN_ACTIVACION",
                null, new { EmpleadoId = empleadoId, TokenActivacionExpira = expira });

            await tx.CommitAsync();
            return new DispositivoTokenActivacionDto { Token = token, ExpiraEn = expira };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task RevocarDispositivoAsync(int empleadoId, int? operadorUsuarioId)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sql = @"
                UPDATE dbo.DispositivosEmpleado
                SET Activo = 0,
                    TokenActivacion = NULL,
                    TokenActivacionExpira = NULL
                WHERE EmpleadoId = @EmpleadoId;";

            await using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                await cmd.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "DispositivosEmpleado", empleadoId.ToString(), "REVOCAR",
                null, new { EmpleadoId = empleadoId, Revocado = true });

            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<DispositivoEmpleadoDto> VincularDispositivoAsync(
        DispositivoVincularDto dto,
        int? operadorUsuarioId = null)
    {
        if (string.IsNullOrWhiteSpace(dto.Token))
            throw new InvalidOperationException("El enlace de activación es obligatorio.");

        string hash = NormalizarHash(dto.LlaveHash);
        if (!EsHashSha256Valido(hash))
            throw new InvalidOperationException("La llave del dispositivo no tiene un formato válido.");

        await using var con = await _conexion.AbrirConexionAsync();
        await using var tx = (SqlTransaction)await con.BeginTransactionAsync();

        try
        {
            const string sqlBuscar = @"
                SELECT TOP (1) d.Id, d.EmpleadoId, d.TokenActivacionExpira, e.Activo
                FROM dbo.DispositivosEmpleado d WITH (UPDLOCK, ROWLOCK)
                INNER JOIN dbo.Empleados e ON e.Id = d.EmpleadoId
                WHERE d.TokenActivacion = @TokenActivacion
                  AND d.Activo = 0;";

            int dispositivoId;
            int empleadoId;
            DateTime? expira;
            bool empleadoActivo;

            await using (var cmdBuscar = new SqlCommand(sqlBuscar, con, tx))
            {
                cmdBuscar.Parameters.AddWithValue("@TokenActivacion", dto.Token.Trim());
                await using var reader = await cmdBuscar.ExecuteReaderAsync();
                if (!await reader.ReadAsync())
                    throw new InvalidOperationException("El enlace de activación no existe, ya fue utilizado o fue reemplazado.");

                dispositivoId = reader.GetInt32(0);
                empleadoId = reader.GetInt32(1);
                expira = reader.IsDBNull(2) ? null : reader.GetDateTime(2);
                empleadoActivo = reader.GetBoolean(3);
            }

            if (expira is null || expira < DateTime.UtcNow)
                throw new InvalidOperationException("El enlace de activación expiró. Solicita uno nuevo.");

            if (!empleadoActivo)
                throw new InvalidOperationException("El empleado está inactivo; no se puede vincular el dispositivo.");

            const string sqlHashDuplicado = @"
                SELECT COUNT(1)
                FROM dbo.DispositivosEmpleado
                WHERE LlaveHash = @LlaveHash AND Id <> @Id;";

            await using (var cmdHash = new SqlCommand(sqlHashDuplicado, con, tx))
            {
                cmdHash.Parameters.AddWithValue("@LlaveHash", hash);
                cmdHash.Parameters.AddWithValue("@Id", dispositivoId);
                if (Convert.ToInt32(await cmdHash.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Esta llave ya está vinculada a otro dispositivo.");
            }

            // Solo un dispositivo activo por empleado.
            const string sqlDesactivar = @"
                UPDATE dbo.DispositivosEmpleado
                SET Activo = 0,
                    TokenActivacion = NULL,
                    TokenActivacionExpira = NULL
                WHERE EmpleadoId = @EmpleadoId;";

            await using (var cmdDesactivar = new SqlCommand(sqlDesactivar, con, tx))
            {
                cmdDesactivar.Parameters.AddWithValue("@EmpleadoId", empleadoId);
                await cmdDesactivar.ExecuteNonQueryAsync();
            }

            DateTime fechaVinculacion = DateTime.UtcNow;
            string? nombre = string.IsNullOrWhiteSpace(dto.NombreDispositivo)
                ? null
                : dto.NombreDispositivo.Trim();

            if (nombre is not null && nombre.Length > 150)
                nombre = nombre[..150];

            const string sqlActivar = @"
                UPDATE dbo.DispositivosEmpleado
                SET LlaveHash = @LlaveHash,
                    NombreDispositivo = @NombreDispositivo,
                    FechaVinculacion = @FechaVinculacion,
                    Activo = 1,
                    TokenActivacion = NULL,
                    TokenActivacionExpira = NULL
                WHERE Id = @Id;";

            await using (var cmdActivar = new SqlCommand(sqlActivar, con, tx))
            {
                cmdActivar.Parameters.AddWithValue("@Id", dispositivoId);
                cmdActivar.Parameters.AddWithValue("@LlaveHash", hash);
                cmdActivar.Parameters.AddWithValue("@NombreDispositivo", (object?)nombre ?? DBNull.Value);
                cmdActivar.Parameters.AddWithValue("@FechaVinculacion", fechaVinculacion);
                await cmdActivar.ExecuteNonQueryAsync();
            }

            await _auditoria.RegistrarAsync(
                con, tx, operadorUsuarioId, "DispositivosEmpleado", dispositivoId.ToString(), "VINCULAR",
                null, new { EmpleadoId = empleadoId, DispositivoId = dispositivoId, NombreDispositivo = nombre });

            await tx.CommitAsync();

            return new DispositivoEmpleadoDto
            {
                Id = dispositivoId,
                EmpleadoId = empleadoId,
                NombreDispositivo = nombre,
                FechaVinculacion = fechaVinculacion,
                Activo = true
            };
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public static bool EsHashSha256Valido(string? hash)
    {
        if (string.IsNullOrWhiteSpace(hash) || hash.Length != 64)
            return false;

        foreach (char c in hash)
        {
            bool esHex = (c >= '0' && c <= '9') ||
                         (c >= 'a' && c <= 'f') ||
                         (c >= 'A' && c <= 'F');
            if (!esHex)
                return false;
        }

        return true;
    }

    private static string NormalizarHash(string? hash) =>
        string.IsNullOrWhiteSpace(hash) ? string.Empty : hash.Trim().ToLowerInvariant();
}
