namespace SistemaAsistencia.Web.DTOs;

public class DispositivoEmpleadoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string? NombreDispositivo { get; set; }
    public DateTime? FechaVinculacion { get; set; }
    public bool Activo { get; set; }
}

public class DispositivoTokenActivacionDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiraEn { get; set; }
}

public class DispositivoVincularDto
{
    public string Token { get; set; } = string.Empty;
    public string LlaveHash { get; set; } = string.Empty;
    public string? NombreDispositivo { get; set; }
}
