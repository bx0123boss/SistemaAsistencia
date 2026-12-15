namespace SistemaAsistencia.Web.DTOs;

public class DashboardResumenDto
{
    public DateTime Hoy { get; set; }
    public int EmpleadosActivos { get; set; }
    public int AsistenciasHoy { get; set; }
    public int RetardosHoy { get; set; }
    public int FaltasHoy { get; set; }
    public int PeriodosAbiertos { get; set; }
    public int PeriodosCalculados { get; set; }
    public int PeriodosPagados { get; set; }
    public decimal TotalPagadoMes { get; set; }
}
