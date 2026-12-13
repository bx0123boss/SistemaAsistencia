namespace SistemaAsistencia.Web.DTOs;

public class ResumenAsistenciaReporteDto
{
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public int DiasRegistrados { get; set; }
    public int Faltas { get; set; }
    public int DiasConRetardo { get; set; }
    public int MinutosRetardo { get; set; }
    public int MinutosTrabajados { get; set; }
    public int MinutosExtra { get; set; }

    public decimal HorasTrabajadas => Math.Round(MinutosTrabajados / 60m, 2, MidpointRounding.AwayFromZero);
    public decimal HorasExtra => Math.Round(MinutosExtra / 60m, 2, MidpointRounding.AwayFromZero);
}

public class HistorialPagoReporteDto
{
    public long PagoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public DateTime FechaPago { get; set; }
    public decimal Importe { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string? Referencia { get; set; }
}
