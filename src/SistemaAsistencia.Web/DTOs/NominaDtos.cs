using System.ComponentModel.DataAnnotations;

namespace SistemaAsistencia.Web.DTOs;

public class HoraExtraListadoDto
{
    public long Id { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public int Minutos { get; set; }
    public string Origen { get; set; } = "Manual";
    public int? ReglaHorasExtrasId { get; set; }
    public string? ReglaNombre { get; set; }
    public decimal TarifaVigente { get; set; }
    public decimal ImporteCalculado { get; set; }
    public string? Observaciones { get; set; }
    public bool EsManual => Origen == "Manual";
}

public class HoraExtraGuardarDto
{
    public long Id { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un empleado.")]
    public int EmpleadoId { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Today;

    [Range(0, 1440, ErrorMessage = "Los minutos deben estar entre 0 y 1440.")]
    public int Minutos { get; set; }

    public int? ReglaHorasExtrasId { get; set; }

    [Range(typeof(decimal), "0", "9999999.99", ErrorMessage = "El importe no puede ser negativo.")]
    public decimal? ImporteManual { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}

public class ReglaHorasExtrasGuardarDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre de la regla es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Descripcion { get; set; }

    [Range(typeof(decimal), "0", "999.99", ErrorMessage = "El factor de pago no puede ser negativo.")]
    public decimal FactorPago { get; set; } = 1.00m;

    [Range(typeof(decimal), "0", "999.99", ErrorMessage = "El límite de horas no puede ser negativo.")]
    public decimal? LimiteHoras { get; set; }

    public DateTime FechaInicioVigencia { get; set; } = DateTime.Today;
    public DateTime? FechaFinVigencia { get; set; }
    public bool Activo { get; set; } = true;
}

public class PeriodoNominaCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un calendario.")]
    public int CalendarioNominaId { get; set; } = 1;

    public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-14);
    public DateTime FechaFin { get; set; } = DateTime.Today;
    public DateTime FechaPago { get; set; } = DateTime.Today.AddDays(1);
}

public class PeriodoGenerarDto
{
    public int CalendarioNominaId { get; set; } = 1;

    [Required(ErrorMessage = "Selecciona una periodicidad.")]
    public string Periodicidad { get; set; } = "Mensual";

    [Range(0, 30, ErrorMessage = "Los días de pago deben estar entre 0 y 30.")]
    public int DiasPago { get; set; }

    [Range(1, 60, ErrorMessage = "La cantidad debe estar entre 1 y 60 periodos.")]
    public int Cantidad { get; set; } = 1;

    public DateTime Desde { get; set; } = DateTime.Today;
}

public class NominaResumenDto
{
    public int Id { get; set; }
    public int PeriodoNominaId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public DateTime FechaPago { get; set; }
    public DateTime FechaCalculo { get; set; }
    public DateTime? FechaModificacion { get; set; }
    public decimal TotalPercepciones { get; set; }
    public decimal TotalDeducciones { get; set; }
    public decimal TotalNeto { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;
    public int VersionActual { get; set; }
}

public class NominaEmpleadoListadoDto
{
    public long Id { get; set; }
    public int NominaId { get; set; }
    public int EmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public decimal SueldoBase { get; set; }
    public decimal TotalPercepciones { get; set; }
    public decimal TotalDeducciones { get; set; }
    public decimal TotalNeto { get; set; }
    public decimal TotalPagado { get; set; }
    public decimal Diferencia => TotalNeto - TotalPagado;
    public bool TieneAdvertenciaPago => TotalPagado > 0 && Diferencia != 0;
    public int VersionCalculo { get; set; }
}

public class DetalleNominaDto
{
    public long Id { get; set; }
    public long NominaEmpleadoId { get; set; }
    public int ConceptoNominaId { get; set; }
    public string ConceptoNombre { get; set; } = string.Empty;
    public string TipoConcepto { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Cantidad { get; set; }
    public decimal ImporteUnitario { get; set; }
    public decimal ImporteTotal { get; set; }
    public string? Origen { get; set; }
    public string? ReferenciaId { get; set; }
}

public class AjusteDetalleNominaDto
{
    public long NominaEmpleadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un concepto.")]
    public int ConceptoNominaId { get; set; }

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.0001", "999999", ErrorMessage = "La cantidad debe ser mayor a cero.")]
    public decimal Cantidad { get; set; } = 1m;

    [Range(typeof(decimal), "0.01", "9999999.99", ErrorMessage = "El importe unitario debe ser mayor a cero.")]
    public decimal ImporteUnitario { get; set; }

    [Required(ErrorMessage = "El motivo del ajuste es obligatorio.")]
    [StringLength(300)]
    public string Motivo { get; set; } = string.Empty;
}

public class PagoNominaCrearDto
{
    public long NominaEmpleadoId { get; set; }
    public DateTime FechaPago { get; set; } = DateTime.Today;

    [Range(typeof(decimal), "0.01", "9999999.99", ErrorMessage = "El importe debe ser mayor a cero.")]
    public decimal Importe { get; set; }

    [Required(ErrorMessage = "El método de pago es obligatorio.")]
    [StringLength(60)]
    public string MetodoPago { get; set; } = "Transferencia";

    [StringLength(100)]
    public string? Referencia { get; set; }

    [StringLength(300)]
    public string? Observaciones { get; set; }
}

public class PagoNominaListadoDto
{
    public long Id { get; set; }
    public long NominaEmpleadoId { get; set; }
    public string NumeroEmpleado { get; set; } = string.Empty;
    public string NombreEmpleado { get; set; } = string.Empty;
    public DateTime FechaPago { get; set; }
    public decimal Importe { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string? Referencia { get; set; }
    public string? Observaciones { get; set; }
}
