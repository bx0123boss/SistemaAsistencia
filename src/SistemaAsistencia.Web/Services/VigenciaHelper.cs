using Microsoft.Data.SqlClient;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Centraliza la validación y cierre automático de vigencias históricas sin traslapes.
/// </summary>
internal static class VigenciaHelper
{
    private static readonly HashSet<string> TablasPermitidas = new(StringComparer.Ordinal)
    {
        "HistorialSueldos",
        "ConfiguracionEmpleados",
        "AsignacionesHorario"
    };

    public static async Task PrepararVigenciaAsync(
        SqlConnection con,
        SqlTransaction tx,
        string tabla,
        int empleadoId,
        DateTime fechaInicio,
        DateTime? fechaFin)
    {
        if (!TablasPermitidas.Contains(tabla))
            throw new ArgumentException($"Tabla no permitida para vigencias: {tabla}", nameof(tabla));

        DateTime inicio = fechaInicio.Date;
        DateTime? fin = fechaFin?.Date;

        if (fin.HasValue && fin.Value < inicio)
            throw new InvalidOperationException("La fecha de fin de vigencia no puede ser menor a la fecha de inicio.");

        // Si existe una vigencia abierta anterior, se cierra un día antes de la nueva vigencia.
        string sqlCerrarAbierta = $@"
            UPDATE dbo.{tabla}
            SET FechaFinVigencia = DATEADD(DAY, -1, @Inicio)
            WHERE EmpleadoId = @EmpleadoId
              AND FechaFinVigencia IS NULL
              AND FechaInicioVigencia < @Inicio;";

        await using (var cmdCerrar = new SqlCommand(sqlCerrarAbierta, con, tx))
        {
            cmdCerrar.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmdCerrar.Parameters.AddWithValue("@Inicio", inicio);
            await cmdCerrar.ExecuteNonQueryAsync();
        }

        string sqlTraslape = $@"
            SELECT COUNT(1)
            FROM dbo.{tabla}
            WHERE EmpleadoId = @EmpleadoId
              AND FechaInicioVigencia <= ISNULL(@Fin, '9999-12-31')
              AND ISNULL(FechaFinVigencia, '9999-12-31') >= @Inicio;";

        await using (var cmdTraslape = new SqlCommand(sqlTraslape, con, tx))
        {
            cmdTraslape.Parameters.AddWithValue("@EmpleadoId", empleadoId);
            cmdTraslape.Parameters.AddWithValue("@Inicio", inicio);
            cmdTraslape.Parameters.AddWithValue("@Fin", (object?)fin ?? DBNull.Value);

            if (Convert.ToInt32(await cmdTraslape.ExecuteScalarAsync()) > 0)
                throw new InvalidOperationException("Las fechas de vigencia se traslapan con un registro existente.");
        }
    }
}
