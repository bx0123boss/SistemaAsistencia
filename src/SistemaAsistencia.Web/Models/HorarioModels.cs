namespace SistemaAsistencia.Web.Models;

public class Horario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
}

public class HorarioDia
{
    public int Id { get; set; }
    public int HorarioId { get; set; }
    public byte DiaSemana { get; set; }
    public TimeSpan? HoraEntrada { get; set; }
    public TimeSpan? HoraSalida { get; set; }
    public TimeSpan? HoraSalidaComida { get; set; }
    public TimeSpan? HoraEntradaComida { get; set; }
    public bool DiaLaborable { get; set; } = true;
    public int ToleranciaRetardoMinutos { get; set; }
}

public class AsignacionHorario
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int HorarioId { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public DateTime FechaRegistro { get; set; }
    public int? UsuarioRegistroId { get; set; }
    public string? Observaciones { get; set; }
}
