namespace SistemaAsistencia.Checador.Models;

public class ChecadorRegistroRequest
{
    public string CodigoQr { get; set; } = string.Empty;
    public string TipoEvento { get; set; } = string.Empty;
    public string Origen { get; set; } = "WebcamQR";
    public string? DispositivoId { get; set; }
}

public class ChecadorRespuesta
{
    public bool Exito { get; set; }
    public string Mensaje { get; set; } = string.Empty;
    public int? EmpleadoId { get; set; }
    public string? NumeroEmpleado { get; set; }
    public string? NombreEmpleado { get; set; }
    public string? TipoEvento { get; set; }
    public DateTime? FechaHora { get; set; }
    public long? EventoId { get; set; }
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
