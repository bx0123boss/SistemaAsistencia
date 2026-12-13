using Microsoft.Data.SqlClient;
using SistemaAsistencia.Web.Data;
using SistemaAsistencia.Web.DTOs;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Consultas de reportes operativos (asistencia) y de nómina (historial de pagos).
/// </summary>
public class ReporteService
{
    private readonly Conexion _conexion;

    public ReporteService(Conexion conexion)
    {
        _conexion = conexion;
    }

    public async Task<List<ResumenAsistenciaReporteDto>> ObtenerResumenAsistenciaAsync(
        DateTime inicio, DateTime fin, int? empleadoId = null)
    {
        var lista = new List<ResumenAsistenciaReporteDto>();
        const string sql = @"
            SELECT
                a.EmpleadoId,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreCompleto,
                COUNT(1) AS DiasRegistrados,
                SUM(CASE WHEN a.EstadoAsistencia = N'Falta' THEN 1 ELSE 0 END) AS Faltas,
                SUM(CASE WHEN a.MinutosRetardo > 0 THEN 1 ELSE 0 END) AS DiasConRetardo,
                SUM(a.MinutosRetardo) AS MinutosRetardo,
                SUM(a.MinutosTrabajados) AS MinutosTrabajados,
                SUM(a.MinutosExtra) AS MinutosExtra
            FROM dbo.AsistenciaDiaria a
            INNER JOIN dbo.Empleados emp ON emp.Id = a.EmpleadoId
            WHERE a.Fecha BETWEEN @Inicio AND @Fin
              AND (@EmpleadoId IS NULL OR a.EmpleadoId = @EmpleadoId)
            GROUP BY a.EmpleadoId, emp.NumeroEmpleado, emp.Nombre, emp.ApellidoPaterno, emp.ApellidoMaterno
            ORDER BY emp.NumeroEmpleado;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);
        cmd.Parameters.AddWithValue("@EmpleadoId", (object?)empleadoId ?? DBNull.Value);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new ResumenAsistenciaReporteDto
            {
                EmpleadoId = reader.GetInt32(0),
                NumeroEmpleado = reader.GetString(1),
                NombreCompleto = reader.GetString(2),
                DiasRegistrados = reader.GetInt32(3),
                Faltas = reader.GetInt32(4),
                DiasConRetardo = reader.GetInt32(5),
                MinutosRetardo = reader.GetInt32(6),
                MinutosTrabajados = reader.GetInt32(7),
                MinutosExtra = reader.GetInt32(8)
            });
        }

        return lista;
    }

    public async Task<List<HistorialPagoReporteDto>> ObtenerHistorialPagosAsync(DateTime inicio, DateTime fin)
    {
        var lista = new List<HistorialPagoReporteDto>();
        const string sql = @"
            SELECT
                pg.Id,
                emp.NumeroEmpleado,
                LTRIM(RTRIM(CONCAT(emp.Nombre, N' ', emp.ApellidoPaterno, N' ', ISNULL(emp.ApellidoMaterno, N'')))) AS NombreCompleto,
                p.FechaInicio,
                p.FechaFin,
                pg.FechaPago,
                pg.Importe,
                pg.MetodoPago,
                pg.Referencia
            FROM dbo.PagosNomina pg
            INNER JOIN dbo.NominaEmpleados ne ON ne.Id = pg.NominaEmpleadoId
            INNER JOIN dbo.Nominas n ON n.Id = ne.NominaId
            INNER JOIN dbo.PeriodosNomina p ON p.Id = n.PeriodoNominaId
            INNER JOIN dbo.Empleados emp ON emp.Id = ne.EmpleadoId
            WHERE pg.FechaPago BETWEEN @Inicio AND @Fin
            ORDER BY pg.FechaPago DESC, pg.Id DESC;";

        await using var con = await _conexion.AbrirConexionAsync();
        await using var cmd = new SqlCommand(sql, con);
        cmd.Parameters.AddWithValue("@Inicio", inicio.Date);
        cmd.Parameters.AddWithValue("@Fin", fin.Date);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            lista.Add(new HistorialPagoReporteDto
            {
                PagoId = reader.GetInt64(0),
                NumeroEmpleado = reader.GetString(1),
                NombreCompleto = reader.GetString(2),
                FechaInicio = reader.GetDateTime(3),
                FechaFin = reader.GetDateTime(4),
                FechaPago = reader.GetDateTime(5),
                Importe = reader.GetDecimal(6),
                MetodoPago = reader.GetString(7),
                Referencia = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }

        return lista;
    }
}
