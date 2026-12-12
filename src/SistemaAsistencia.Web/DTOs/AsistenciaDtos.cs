using System.ComponentModel.DataAnnotations;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.DTOs;

public class RegistrarEventoAsistenciaDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    [Required(ErrorMessage = "La fecha es obligatoria.")]
    public DateTime Fecha { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "La hora es obligatoria.")]
    public string HoraTexto { get; set; } = DateTime.Now.ToString("HH:mm");

    [Required(ErrorMessage = "El tipo de evento es obligatorio.")]
    public string TipoEvento { get; set; } = TipoEventoAsistencia.Entrada;

    public string Origen { get; set; } = "Manual";
    public string? DispositivoId { get; set; }
}

public class CorregirEventoAsistenciaDto
{
    public long EventoAsistenciaId { get; set; }
    public int EmpleadoId { get; set; }

    public DateTime FechaCorregida { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "La hora corregida es obligatoria.")]
    public string HoraCorregidaTexto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El tipo de evento es obligatorio.")]
    public string TipoEventoCorregido { get; set; } = TipoEventoAsistencia.Entrada;

    [Required(ErrorMessage = "El motivo de la corrección es obligatorio.")]
    [StringLength(300)]
    public string Motivo { get; set; } = string.Empty;
}

public class EventoAsistenciaDto
{
    public long Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime FechaHoraOriginal { get; set; }
    public string TipoEventoOriginal { get; set; } = string.Empty;
    public DateTime FechaHoraEfectiva { get; set; }
    public string TipoEventoEfectivo { get; set; } = string.Empty;
    public bool FueCorregido { get; set; }
    public string Origen { get; set; } = string.Empty;
    public string? DispositivoId { get; set; }
}

public class AsistenciaDiariaDto
{
    public long Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public TimeSpan? HoraEntrada { get; set; }
    public TimeSpan? HoraSalidaComida { get; set; }
    public TimeSpan? HoraEntradaComida { get; set; }
    public TimeSpan? HoraSalida { get; set; }
    public int MinutosRetardo { get; set; }
    public int MinutosTrabajados { get; set; }
    public int MinutosComida { get; set; }
    public int MinutosExtra { get; set; }
    public string EstadoAsistencia { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public DateTime FechaCalculo { get; set; }
}

public class CorreccionAsistenciaListadoDto
{
    public long Id { get; set; }
    public long EventoAsistenciaId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime FechaHoraOriginal { get; set; }
    public DateTime FechaHoraCorregida { get; set; }
    public string TipoEventoOriginal { get; set; } = string.Empty;
    public string TipoEventoCorregido { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string? UsuarioNombre { get; set; }
    public DateTime FechaRegistro { get; set; }
}
