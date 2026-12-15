namespace SistemaAsistencia.Web.DTOs;

/// <summary>
/// Petición que envía la app cliente del checador para registrar una marcación.
/// </summary>
public class ChecadorRegistroDto
{
    public string CodigoQr { get; set; } = string.Empty;
    public string TipoEvento { get; set; } = string.Empty;
    public string Origen { get; set; } = "WebcamQR";
    public string? DispositivoId { get; set; }
}

/// <summary>
/// Respuesta de la API de checador para el cliente WinForms.
/// </summary>
public class ChecadorRegistroRespuestaDto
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
