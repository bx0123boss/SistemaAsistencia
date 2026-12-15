namespace SistemaAsistencia.Web.Models;

public static class TipoEventoAsistencia
{
    public const string Entrada = "Entrada";
    public const string SalidaComida = "SalidaComida";
    public const string EntradaComida = "EntradaComida";
    public const string Salida = "Salida";

    public static readonly string[] Todos =
    [
        Entrada,
        SalidaComida,
        EntradaComida,
        Salida
    ];

    public static string Etiqueta(string tipo) => tipo switch
    {
        Entrada => "Entrada",
        SalidaComida => "Salida a comer",
        EntradaComida => "Entrada de comer",
        Salida => "Salida",
        _ => tipo
    };
}

public class EventoAsistencia
{
    public long Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaHora { get; set; }
    public string TipoEvento { get; set; } = string.Empty;
    public string Origen { get; set; } = "Manual";
    public string? DispositivoId { get; set; }
    public DateTime FechaRegistro { get; set; }
}

public class CorreccionAsistencia
{
    public long Id { get; set; }
    public long EventoAsistenciaId { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaHoraOriginal { get; set; }
    public DateTime FechaHoraCorregida { get; set; }
    public string TipoEventoOriginal { get; set; } = string.Empty;
    public string TipoEventoCorregido { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public int? UsuarioRegistroId { get; set; }
    public DateTime FechaRegistro { get; set; }
}

public class AsistenciaDiaria
{
    public long Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime Fecha { get; set; }
    public TimeSpan? HoraEntrada { get; set; }
    public TimeSpan? HoraSalidaComida { get; set; }
    public TimeSpan? HoraEntradaComida { get; set; }
    public TimeSpan? HoraSalida { get; set; }
    public int MinutosRetardo { get; set; }
    public int MinutosTrabajados { get; set; }
    public int MinutosComida { get; set; }
    public int MinutosExtra { get; set; }
    public bool TrabajoDescansoObligatorio { get; set; }
    public string EstadoAsistencia { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public DateTime FechaCalculo { get; set; }
}
