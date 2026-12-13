using System.Globalization;
using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Acceso a la configuración del sistema (tabla clave-valor ConfiguracionSistema).
/// </summary>
public class ConfiguracionService
{
    private readonly Conexion _conexion;

    public ConfiguracionService(Conexion conexion)
    {
        _conexion = conexion;
    }

    public async Task<List<ConfiguracionSistema>> ObtenerTodasAsync()
    {
        var lista = new List<ConfiguracionSistema>();
        const string sql = @"
            SELECT Clave, Valor, Tipo, Descripcion, Activo
            FROM dbo.ConfiguracionSistema
            ORDER BY Clave;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ConfiguracionSistema
            {
                Clave = reader.GetString(0),
                Valor = reader.GetString(1),
                Tipo = reader.GetString(2),
                Descripcion = reader.IsDBNull(3) ? null : reader.GetString(3),
                Activo = reader.GetBoolean(4)
            });
        }

        return lista;
    }

    public async Task GuardarAsync(ConfiguracionSistema item)
    {
        if (string.IsNullOrWhiteSpace(item.Clave))
            throw new InvalidOperationException("La clave de configuración es obligatoria.");

        string valor = item.Valor?.Trim() ?? string.Empty;
        ValidarValor(item.Tipo, valor);

        const string sql = @"
            IF EXISTS (SELECT 1 FROM dbo.ConfiguracionSistema WHERE Clave = @Clave)
                UPDATE dbo.ConfiguracionSistema
                SET Valor = @Valor, Tipo = @Tipo, Descripcion = @Descripcion
                WHERE Clave = @Clave;
            ELSE
                INSERT INTO dbo.ConfiguracionSistema (Clave, Valor, Tipo, Descripcion)
                VALUES (@Clave, @Valor, @Tipo, @Descripcion);";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Clave", item.Clave.Trim());
        cmd.Parameters.AddWithValue("@Valor", valor);
        cmd.Parameters.AddWithValue("@Tipo", item.Tipo);
        cmd.Parameters.AddWithValue("@Descripcion", (object?)item.Descripcion ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string?> ObtenerTextoAsync(string clave)
    {
        var val = await ObtenerValorAsync(clave);
        return string.IsNullOrWhiteSpace(val) ? null : val.Trim();
    }

    public async Task<decimal> ObtenerDecimalAsync(string clave, decimal defecto = 0m)
    {
        var val = await ObtenerValorAsync(clave);
        return decimal.TryParse(val, NumberStyles.Number, CultureInfo.InvariantCulture, out var r) ? r : defecto;
    }

    public async Task<int> ObtenerEnteroAsync(string clave, int defecto = 0)
    {
        var val = await ObtenerValorAsync(clave);
        return int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out var r) ? r : defecto;
    }

    public async Task<bool> ObtenerBooleanoAsync(string clave, bool defecto = false)
    {
        var val = await ObtenerValorAsync(clave);
        return bool.TryParse(val, out var r) ? r : defecto;
    }

    private async Task<string?> ObtenerValorAsync(string clave)
    {
        const string sql = "SELECT Valor FROM dbo.ConfiguracionSistema WHERE Clave = @Clave;";
        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Clave", clave);
        return await cmd.ExecuteScalarAsync() as string;
    }

    private static void ValidarValor(string tipo, string valor)
    {
        switch (tipo)
        {
            case "entero":
                if (!int.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
                    throw new InvalidOperationException($"El valor '{valor}' no es un número entero válido.");
                break;
            case "decimal":
                if (!decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out _))
                    throw new InvalidOperationException($"El valor '{valor}' no es un número decimal válido.");
                break;
            case "booleano":
                if (!bool.TryParse(valor, out _))
                    throw new InvalidOperationException($"El valor '{valor}' no es un booleano válido (true/false).");
                break;
            default: // texto y json
                break;
        }
    }
}
