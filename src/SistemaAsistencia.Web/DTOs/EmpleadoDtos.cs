using System.ComponentModel.DataAnnotations;

namespace SistemaAsistencia.Web.DTOs;

public class EmpleadoListadoDto
{
    public int Id { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Correo { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime? FechaBaja { get; set; }
    public bool Activo { get; set; }
    public string? TipoSueldoActual { get; set; }
    public decimal? SueldoActual { get; set; }
    public decimal? TarifaHoraExtraActual { get; set; }
    public string? HorarioActual { get; set; }
}

public class EmpleadoGuardarDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El número de empleado es obligatorio.")]
    [StringLength(30)]
    public string NumeroEmpleado { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido paterno es obligatorio.")]
    [StringLength(100)]
    public string ApellidoPaterno { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ApellidoMaterno { get; set; }

    [StringLength(30)]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [StringLength(150)]
    public string? Correo { get; set; }

    [Required(ErrorMessage = "La fecha de ingreso es obligatoria.")]
    public DateTime FechaIngreso { get; set; } = DateTime.Today;

    public DateTime? FechaBaja { get; set; }
    public bool Activo { get; set; } = true;
}

public class HistorialSueldoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int TipoSueldoId { get; set; }
    public string TipoSueldoNombre { get; set; } = string.Empty;
    public decimal Importe { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string? Observaciones { get; set; }
}

public class HistorialSueldoCrearDto
{
    public int EmpleadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tipo de sueldo.")]
    public int TipoSueldoId { get; set; }

    [Range(typeof(decimal), "0.01", "9999999.99", ErrorMessage = "El importe debe ser mayor a cero.")]
    public decimal Importe { get; set; }

    public DateTime FechaInicioVigencia { get; set; } = DateTime.Today;
    public DateTime? FechaFinVigencia { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}

public class ConfiguracionEmpleadoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public decimal PrecioHoraExtra { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string? Observaciones { get; set; }
}

public class ConfiguracionEmpleadoCrearDto
{
    public int EmpleadoId { get; set; }

    [Range(typeof(decimal), "0", "9999999.99", ErrorMessage = "El precio de hora extra no puede ser negativo.")]
    public decimal PrecioHoraExtra { get; set; }

    public DateTime FechaInicioVigencia { get; set; } = DateTime.Today;
    public DateTime? FechaFinVigencia { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}
