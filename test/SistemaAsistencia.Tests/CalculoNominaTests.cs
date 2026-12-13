using Microsoft.VisualStudio.TestTools.UnitTesting;
using SistemaAsistencia.Web.Models;
using SistemaAsistencia.Web.Services;

namespace SistemaAsistencia.Tests;

[TestClass]
public class CalculoNominaTests
{
    private static PeriodoNomina Periodo() => new()
    {
        Id = 1,
        FechaInicio = new DateTime(2026, 12, 1),
        FechaFin = new DateTime(2026, 12, 10),
        FechaPago = new DateTime(2026, 12, 15)
    };

    private static Dictionary<string, NominaService.ConceptoInfo> Conceptos() => new()
    {
        ["Sueldo ordinario"] = new NominaService.ConceptoInfo(1, "Sueldo ordinario", true),
        ["Horas extras"] = new NominaService.ConceptoInfo(2, "Horas extras", true),
        ["Descuento por falta"] = new NominaService.ConceptoInfo(3, "Descuento por falta", false),
        ["Descuento por permiso sin goce"] = new NominaService.ConceptoInfo(4, "Descuento por permiso sin goce", false)
    };

    [TestMethod]
    public void SueldoDiario_PagaTodoElPeriodo()
    {
        var periodo = Periodo(); // 10 días
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(periodo.FechaInicio, periodo.FechaFin, 300m, "Diario")
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "Diario", 300m, periodo, tramos,
            [], [], Conceptos());

        var sueldo = renglones.Single(r => r.EsPercepcion && r.ConceptoId == 1);
        Assert.AreEqual(10m, sueldo.Cantidad);
        Assert.AreEqual(3000m, sueldo.ImporteTotal);
    }

    [TestMethod]
    public void CambioSalarialDentroDelPeriodo_GeneraDosTramos()
    {
        var periodo = Periodo();
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(periodo.FechaInicio, new DateTime(2026, 12, 5), 300m, "Diario"),
            new(new DateTime(2026, 12, 6), periodo.FechaFin, 350m, "Diario")
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "Diario", 350m, periodo, tramos,
            [], [], Conceptos());

        var sueldos = renglones.Where(r => r.EsPercepcion && r.ConceptoId == 1).ToList();
        Assert.AreEqual(2, sueldos.Count);
        Assert.AreEqual(1500m, sueldos[0].ImporteTotal); // 5 días x 300
        Assert.AreEqual(1750m, sueldos[1].ImporteTotal); // 5 días x 350
    }

    [TestMethod]
    public void DescuentoPorFalta_SeAgregaComoDeduccion()
    {
        var periodo = Periodo();
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(periodo.FechaInicio, periodo.FechaFin, 300m, "Diario")
        };
        var asistencias = new List<NominaService.AsistenciaRow>
        {
            new(1, new DateTime(2026, 12, 3), 0, 0, "Falta")
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "Diario", 300m, periodo, tramos, asistencias,
            [], Conceptos());

        var falta = renglones.Single(r => !r.EsPercepcion && r.ConceptoId == 3);
        Assert.AreEqual(300m, falta.ImporteTotal);
    }

    [TestMethod]
    public void PermisoSinGoce_SeAgregaComoDeduccion()
    {
        var periodo = Periodo();
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(periodo.FechaInicio, periodo.FechaFin, 300m, "Diario")
        };
        var asistencias = new List<NominaService.AsistenciaRow>
        {
            new(2, new DateTime(2026, 12, 4), 0, 0, "PermisoSinGoce")
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "Diario", 300m, periodo, tramos, asistencias,
            [], Conceptos());

        Assert.IsTrue(renglones.Any(r => !r.EsPercepcion && r.ConceptoId == 4));
    }

    [TestMethod]
    public void HorasExtras_SeIncluyenComoPercepcion()
    {
        var periodo = Periodo();
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(periodo.FechaInicio, periodo.FechaFin, 300m, "Diario")
        };
        var horasExtras = new List<(long Id, DateTime Fecha, int Minutos, decimal Importe)>
        {
            (1, new DateTime(2026, 12, 2), 120, 100m)
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "Diario", 300m, periodo, tramos,
            [], horasExtras, Conceptos());

        var he = renglones.Single(r => r.EsPercepcion && r.ConceptoId == 2);
        Assert.AreEqual(2m, he.Cantidad);      // 120 min = 2 h
        Assert.AreEqual(100m, he.ImporteTotal);
    }

    [TestMethod]
    public void SueldoPorHora_CalculaPorHorasTrabajadas()
    {
        var periodo = Periodo();
        var asistencias = new List<NominaService.AsistenciaRow>
        {
            new(1, new DateTime(2026, 12, 1), 600, 0, "Asistencia") // 10 h
        };

        var renglones = NominaService.ConstruirRenglonesCalculo(
            "PorHora", 50m, periodo, [],
            asistencias, [], Conceptos());

        var sueldo = renglones.Single(r => r.EsPercepcion && r.ConceptoId == 1);
        Assert.AreEqual(10m, sueldo.Cantidad);
        Assert.AreEqual(500m, sueldo.ImporteTotal);
    }

    [TestMethod]
    public void TasaEnFecha_UsaTramoVigente_OFallback()
    {
        var tramos = new List<NominaService.TramoSueldo>
        {
            new(new DateTime(2026, 12, 1), new DateTime(2026, 12, 5), 300m, "Diario"),
            new(new DateTime(2026, 12, 6), new DateTime(2026, 12, 10), 350m, "Diario")
        };

        Assert.AreEqual(300m, NominaService.TasaEnFecha(tramos, new DateTime(2026, 12, 3), 999m));
        Assert.AreEqual(350m, NominaService.TasaEnFecha(tramos, new DateTime(2026, 12, 8), 999m));
        Assert.AreEqual(999m, NominaService.TasaEnFecha(tramos, new DateTime(2026, 11, 30), 999m));
    }
}
