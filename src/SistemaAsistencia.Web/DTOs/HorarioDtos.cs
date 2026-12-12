using System.ComponentModel.DataAnnotations;

namespace SistemaAsistencia.Web.DTOs;

public class HorarioDiaDto
{
    public byte DiaSemana { get; set; }
    public bool DiaLaborable { get; set; } = true;
    public string? HoraEntradaTexto { get; set; } = "09:00";
    public string? HoraSalidaComidaTexto { get; set; } = "14:00";
    public string? HoraEntradaComidaTexto { get; set; } = "15:00";
    public string? HoraSalidaTexto { get; set; } = "18:00";

    [Range(0, 180, ErrorMessage = "La tolerancia debe estar entre 0 y 180 minutos.")]
    public int ToleranciaRetardoMinutos { get; set; } = 10;

    public string NombreDia => DiaSemana switch
    {
        1 => "Lunes",
        2 => "Martes",
        3 => "Miércoles",
        4 => "Jueves",
        5 => "Viernes",
        6 => "Sábado",
        7 => "Domingo",
        _ => $"Día {DiaSemana}"
    };
}

public class HorarioGuardarDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre del horario es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;
}

public class AsignacionHorarioDto
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int HorarioId { get; set; }
    public string HorarioNombre { get; set; } = string.Empty;
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public string? Observaciones { get; set; }
}

public class AsignacionHorarioCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un horario.")]
    public int HorarioId { get; set; }

    public DateTime FechaInicioVigencia { get; set; } = DateTime.Today;
    public DateTime? FechaFinVigencia { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}
