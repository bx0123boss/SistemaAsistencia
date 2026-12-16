namespace SistemaAsistencia.Web.DTOs;

public class ChecadorMovilRegistroDto
{
    public string LlaveHash { get; set; } = string.Empty;
    public string TokenQr { get; set; } = string.Empty;
    public string TipoEvento { get; set; } = string.Empty;
}

public class QrDinamicoDto
{
    public string Token { get; set; } = string.Empty;
    public string PngBase64 { get; set; } = string.Empty;
    public int SegundosRestantes { get; set; }
    public DateTime ExpiraEn { get; set; }
}

public class ChecadorNotificacionDto
{
    public int EmpleadoId { get; set; }
    public string? NombreEmpleado { get; set; }
    public string? TipoEvento { get; set; }
    public DateTime FechaHora { get; set; }
    public string? Origen { get; set; }
    public string? DispositivoId { get; set; }
}
