using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Indicadores operativos para el dashboard.
/// </summary>
public class DashboardService
{
    private readonly Conexion _conexion;

    public DashboardService(Conexion conexion)
    {
        _conexion = conexion;
    }

    public async Task<DashboardResumenDto> ObtenerResumenAsync()
    {
        var dto = new DashboardResumenDto { Hoy = DateTime.Today };
        DateTime inicioMes = new(DateTime.Today.Year, DateTime.Today.Month, 1);

        await using var con = await _conexion.AbrirConexionAsync();

        dto.EmpleadosActivos = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.Empleados WHERE Activo = 1;");
        dto.AsistenciasHoy = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.AsistenciaDiaria WHERE Fecha = @Hoy;", ("@Hoy", DateTime.Today));
        dto.RetardosHoy = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.AsistenciaDiaria WHERE Fecha = @Hoy AND MinutosRetardo > 0;", ("@Hoy", DateTime.Today));
        dto.FaltasHoy = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.AsistenciaDiaria WHERE Fecha = @Hoy AND EstadoAsistencia = N'Falta';", ("@Hoy", DateTime.Today));
        dto.PeriodosAbiertos = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.PeriodosNomina WHERE Estado = N'Abierto';");
        dto.PeriodosCalculados = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.PeriodosNomina WHERE Estado = N'Calculado';");
        dto.PeriodosPagados = await ContarAsync(con, "SELECT COUNT(1) FROM dbo.PeriodosNomina WHERE Estado = N'Pagado';");
        dto.TotalPagadoMes = await SumarAsync(con, "SELECT ISNULL(SUM(Importe), 0) FROM dbo.PagosNomina WHERE FechaPago >= @InicioMes;", ("@InicioMes", inicioMes));

        return dto;
    }

    private static async Task<int> ContarAsync(SqlConnection con, string sql, params (string Nombre, object Valor)[] parametros)
    {
        await using var cmd = new SqlCommand(sql, con);
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    private static async Task<decimal> SumarAsync(SqlConnection con, string sql, params (string Nombre, object Valor)[] parametros)
    {
        await using var cmd = new SqlCommand(sql, con);
        foreach (var (nombre, valor) in parametros)
            cmd.Parameters.AddWithValue(nombre, valor);
        object? val = await cmd.ExecuteScalarAsync();
        return val is null or DBNull ? 0m : Convert.ToDecimal(val);
    }
}
