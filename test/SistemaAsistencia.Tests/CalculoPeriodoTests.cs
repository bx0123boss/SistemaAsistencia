using Microsoft.VisualStudio.TestTools.UnitTesting;
using SistemaAsistencia.Web.Services;

namespace SistemaAsistencia.Tests;

[TestClass]
public class CalculoPeriodoTests
{
    [TestMethod]
    public void Mensual_NormalizaAlMesCompleto()
    {
        var (inicio, fin, siguiente) = NominaService.CalcularPeriodo("Mensual", new DateTime(2026, 12, 12));
        Assert.AreEqual(new DateTime(2026, 12, 1), inicio);
        Assert.AreEqual(new DateTime(2026, 12, 31), fin);
        Assert.AreEqual(new DateTime(2027, 1, 1), siguiente);
    }

    [TestMethod]
    public void Quincenal_PrimeraQuincena()
    {
        var (inicio, fin, siguiente) = NominaService.CalcularPeriodo("Quincenal", new DateTime(2026, 12, 5));
        Assert.AreEqual(new DateTime(2026, 12, 1), inicio);
        Assert.AreEqual(new DateTime(2026, 12, 15), fin);
        Assert.AreEqual(new DateTime(2026, 12, 16), siguiente);
    }

    [TestMethod]
    public void Quincenal_SegundaQuincena()
    {
        var (inicio, fin, siguiente) = NominaService.CalcularPeriodo("Quincenal", new DateTime(2026, 12, 20));
        Assert.AreEqual(new DateTime(2026, 12, 16), inicio);
        Assert.AreEqual(new DateTime(2026, 12, 31), fin);
        Assert.AreEqual(new DateTime(2027, 1, 1), siguiente);
    }

    [TestMethod]
    public void Semanal_BloqueDeSieteDias()
    {
        var (inicio, fin, siguiente) = NominaService.CalcularPeriodo("Semanal", new DateTime(2026, 12, 12));
        Assert.AreEqual(new DateTime(2026, 12, 12), inicio);
        Assert.AreEqual(new DateTime(2026, 12, 18), fin);
        Assert.AreEqual(new DateTime(2026, 12, 19), siguiente);
    }

    [TestMethod]
    public void Mensual_FebreroBisiesto()
    {
        var (inicio, fin, siguiente) = NominaService.CalcularPeriodo("Mensual", new DateTime(2028, 2, 10));
        Assert.AreEqual(new DateTime(2028, 2, 1), inicio);
        Assert.AreEqual(new DateTime(2028, 2, 29), fin);
        Assert.AreEqual(new DateTime(2028, 3, 1), siguiente);
    }
}
