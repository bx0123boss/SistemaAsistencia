using Microsoft.VisualStudio.TestTools.UnitTesting;
using SistemaAsistencia.Web.Models;
using SistemaAsistencia.Web.Services;

namespace SistemaAsistencia.Tests;

[TestClass]
public class CalculoAsistenciaTests
{
    private static DateTime Dia() => new(2026, 12, 12);

    private static HorarioDia HorarioBase() => new()
    {
        DiaLaborable = true,
        HoraEntrada = new TimeSpan(8, 0, 0),
        HoraSalida = new TimeSpan(18, 0, 0),
        HoraSalidaComida = new TimeSpan(13, 0, 0),
        HoraEntradaComida = new TimeSpan(14, 0, 0),
        ToleranciaRetardoMinutos = 10
    };

    private static List<(DateTime FechaHora, string TipoEvento)> Jornada(
        int horaEntrada = 8, int minEntrada = 0, int horaSalida = 18, int minSalida = 0)
    {
        var d = Dia();
        return
        [
            (d.AddHours(horaEntrada).AddMinutes(minEntrada), TipoEventoAsistencia.Entrada),
            (d.AddHours(13), TipoEventoAsistencia.SalidaComida),
            (d.AddHours(14), TipoEventoAsistencia.EntradaComida),
            (d.AddHours(horaSalida).AddMinutes(minSalida), TipoEventoAsistencia.Salida)
        ];
    }

    [TestMethod]
    public void Falta_CuandoNoHayEventosYDiaLaborable()
    {
        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), HorarioBase(), []);
        Assert.AreEqual("Falta", res.EstadoAsistencia);
    }

    [TestMethod]
    public void Descanso_CuandoDiaNoLaborableSinEventos()
    {
        var horario = HorarioBase();
        horario.DiaLaborable = false;

        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), horario, []);
        Assert.AreEqual("Descanso", res.EstadoAsistencia);
    }

    [TestMethod]
    public void Retardo_CuandoEntradaSuperaTolerancia()
    {
        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), HorarioBase(), Jornada(minEntrada: 25));
        Assert.AreEqual("Retardo", res.EstadoAsistencia);
        Assert.AreEqual(25, res.MinutosRetardo);
    }

    [TestMethod]
    public void SinRetardo_CuandoEntradaDentroDeTolerancia()
    {
        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), HorarioBase(), Jornada(minEntrada: 5));
        Assert.AreEqual("Asistencia", res.EstadoAsistencia);
        Assert.AreEqual(0, res.MinutosRetardo);
    }

    [TestMethod]
    public void HorasExtra_CuandoTrabajaMasDeLaJornada()
    {
        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), HorarioBase(), Jornada(horaSalida: 19));
        Assert.AreEqual(60, res.MinutosExtra);
    }

    [TestMethod]
    public void JornadaCompleta_SinHorasExtra()
    {
        var res = AsistenciaService.EvaluarAsistenciaDia(Dia(), HorarioBase(), Jornada());
        Assert.AreEqual("Asistencia", res.EstadoAsistencia);
        Assert.AreEqual(0, res.MinutosExtra);
        Assert.AreEqual(540, res.MinutosTrabajados);
    }
}
