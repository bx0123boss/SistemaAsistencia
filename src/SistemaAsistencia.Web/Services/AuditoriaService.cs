using System.Text.Json;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Servicio reutilizable para registrar y consultar la bitácora en dbo.Auditoria.
/// </summary>
public class AuditoriaService
{
    private readonly Conexion _conexion;

    public AuditoriaService(Conexion conexion)
    {
        _conexion = conexion;
    }

    public async Task RegistrarAsync(
        int? usuarioId,
        string tablaAfectada,
        string? registroId,
        string accion,
        object? valoresAnteriores = null,
        object? valoresNuevos = null)
    {
        await using var con = await _conexion.AbrirConexionAsync();
        await RegistrarAsync(con, null, usuarioId, tablaAfectada, registroId, accion, valoresAnteriores, valoresNuevos);
    }

    public async Task RegistrarAsync(
        SqlConnection con,
        SqlTransaction? tx,
        int? usuarioId,
        string tablaAfectada,
        string? registroId,
        string accion,
        object? valoresAnteriores = null,
        object? valoresNuevos = null)
    {
        const string sql = @"
            INSERT INTO dbo.Auditoria
                (UsuarioId, TablaAfectada, RegistroId, Accion, ValoresAnteriores, ValoresNuevos)
            VALUES
                (@UsuarioId, @TablaAfectada, @RegistroId, @Accion, @ValoresAnteriores, @ValoresNuevos);";

        await using var cmd = new SqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@UsuarioId", (object?)usuarioId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@TablaAfectada", tablaAfectada);
        cmd.Parameters.AddWithValue("@RegistroId", (object?)registroId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Accion", accion);
        cmd.Parameters.AddWithValue("@ValoresAnteriores", (object?)Serializar(valoresAnteriores) ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@ValoresNuevos", (object?)Serializar(valoresNuevos) ?? DBNull.Value);

        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<AuditoriaRegistro>> ConsultarAsync(
        string? tablaAfectada = null,
        string? accion = null,
        int limite = 100)
    {
        var lista = new List<AuditoriaRegistro>();
        int top = Math.Clamp(limite, 1, 500);

        const string sql = @"
            SELECT TOP (@Top)
                a.Id,
                a.UsuarioId,
                u.NombreUsuario,
                a.Fecha,
                a.TablaAfectada,
                a.RegistroId,
                a.Accion,
                a.ValoresAnteriores,
                a.ValoresNuevos
            FROM dbo.Auditoria a
            LEFT JOIN dbo.Usuarios u ON u.Id = a.UsuarioId
            WHERE (@TablaAfectada IS NULL OR a.TablaAfectada = @TablaAfectada)
              AND (@Accion IS NULL OR a.Accion = @Accion)
            ORDER BY a.Fecha DESC, a.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Top", top);
        cmd.Parameters.AddWithValue("@TablaAfectada",
            string.IsNullOrWhiteSpace(tablaAfectada) ? DBNull.Value : tablaAfectada.Trim());
        cmd.Parameters.AddWithValue("@Accion",
            string.IsNullOrWhiteSpace(accion) ? DBNull.Value : accion.Trim());

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new AuditoriaRegistro
            {
                Id = reader.GetInt64(0),
                UsuarioId = reader.IsDBNull(1) ? null : reader.GetInt32(1),
                NombreUsuario = reader.IsDBNull(2) ? null : reader.GetString(2),
                Fecha = reader.GetDateTime(3),
                TablaAfectada = reader.GetString(4),
                RegistroId = reader.IsDBNull(5) ? null : reader.GetString(5),
                Accion = reader.GetString(6),
                ValoresAnteriores = reader.IsDBNull(7) ? null : reader.GetString(7),
                ValoresNuevos = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return lista;
    }

    private static string? Serializar(object? valor)
    {
        if (valor is null)
            return null;
        if (valor is string s)
            return s;
        return JsonSerializer.Serialize(valor);
    }
}
