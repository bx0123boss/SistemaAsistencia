using System.ComponentModel.DataAnnotations;

namespace SistemaAsistencia.Web.DTOs;

public class IncidenciaListadoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public string TipoIncidencia { get; set; } = string.Empty;
    public bool AfectaAsistencia { get; set; }
    public bool AfectaSueldo { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
}

public class IncidenciaCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tipo de incidencia.")]
    public int TipoIncidenciaId { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(300)]
    public string Motivo { get; set; } = string.Empty;

    [StringLength(400)]
    public string? Observaciones { get; set; }
}

public class PermisoListadoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public string TipoPermiso { get; set; } = string.Empty;
    public bool ConGoce { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
}

public class PermisoCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un tipo de permiso.")]
    public int TipoPermisoId { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;
    public string? HoraInicioTexto { get; set; }
    public string? HoraFinTexto { get; set; }

    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(300)]
    public string Motivo { get; set; } = string.Empty;
}

public class DiaNoLaboradoGuardarDto
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "El nombre del día es obligatorio.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    public string Tipo { get; set; } = "DescansoObligatorio";

    [StringLength(300)]
    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
}

public class VacacionListadoDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime FechaSolicitud { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int DiasSolicitados { get; set; }
    public int? DiasAutorizados { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
}

public class VacacionCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    public DateTime FechaInicio { get; set; } = DateTime.Today;
    public DateTime FechaFin { get; set; } = DateTime.Today;

    [Range(1, 60, ErrorMessage = "Los días solicitados deben ser al menos 1.")]
    public int DiasSolicitados { get; set; } = 1;

    [StringLength(400)]
    public string? Observaciones { get; set; }
}

public class SaldoVacacionesDto
{
    public int EmpleadoId { get; set; }
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime FechaIngreso { get; set; }
    public int AniosAntiguedad { get; set; }
    public DateTime PeriodoInicio { get; set; }
    public int DiasCorrespondientes { get; set; }
    public int DiasDisfrutados { get; set; }
    public int DiasDisponibles => Math.Max(0, DiasCorrespondientes - DiasDisfrutados);
}
