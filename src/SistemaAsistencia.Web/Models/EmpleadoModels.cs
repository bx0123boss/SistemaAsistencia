namespace SistemaAsistencia.Web.Models;

public class TipoSueldo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
}

public class Empleado
{
    public int Id { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string ApellidoPaterno { get; set; } = string.Empty;
    public string? ApellidoMaterno { get; set; }
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime? FechaBaja { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaRegistro { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public Guid CodigoQrToken { get; set; }

    public string NombreCompleto =>
        string.Join(" ", new[] { Nombre, ApellidoPaterno, ApellidoMaterno }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
}

public class HistorialSueldo
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int TipoSueldoId { get; set; }
    public decimal Importe { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int? UsuarioRegistroId { get; set; }
    public string? Observaciones { get; set; }
}

public class ConfiguracionEmpleado
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public decimal PrecioHoraExtra { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int? UsuarioRegistroId { get; set; }
    public string? Observaciones { get; set; }
}
