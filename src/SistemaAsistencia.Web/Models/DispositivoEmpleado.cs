namespace SistemaAsistencia.Web.Models;

public class DispositivoEmpleado
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string? LlaveHash { get; set; }
    public string? TokenActivacion { get; set; }
    public DateTime? TokenActivacionExpira { get; set; }
    public string? NombreDispositivo { get; set; }
    public DateTime? FechaVinculacion { get; set; }
    public bool Activo { get; set; }
}
