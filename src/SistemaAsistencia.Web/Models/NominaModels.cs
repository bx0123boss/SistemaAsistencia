namespace SistemaAsistencia.Web.Models;

public class ReglaHorasExtras
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal FactorPago { get; set; }
    public decimal? LimiteHoras { get; set; }
    public DateTime FechaInicioVigencia { get; set; }
    public DateTime? FechaFinVigencia { get; set; }
    public bool Activo { get; set; } = true;
}

public class CalendarioNomina
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    public string Periodicidad { get; set; } = "Mensual";
    public int DiasPago { get; set; }
}

public class PeriodoNomina
{
    public int Id { get; set; }
    public int CalendarioNominaId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public DateTime FechaPago { get; set; }
    public string Estado { get; set; } = "Abierto";
    public DateTime FechaRegistro { get; set; }
}

public class ConceptoNomina
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string TipoConcepto { get; set; } = "Percepcion";
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
}

public class HistorialNominaRegistro
{
    public long Id { get; set; }
    public int NominaId { get; set; }
    public int Version { get; set; }
    public DateTime Fecha { get; set; }
    public string? UsuarioNombre { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Motivo { get; set; } = string.Empty;
    public string? DatosAnteriores { get; set; }
    public string? DatosNuevos { get; set; }
}
