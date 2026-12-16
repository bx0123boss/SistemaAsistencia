using SistemaAsistencia.Checador.Configuracion;
using SistemaAsistencia.Checador.Forms;
using SistemaAsistencia.Checador.Services;

namespace SistemaAsistencia.Checador;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var settings = ChecadorSettings.Load();
        var apiClient = new ChecadorApiClient(settings);
        var lectorBiometrico = new LectorBiometricoUareU();
        var realtimeClient = new ChecadorRealtimeClient(settings);

        Application.Run(new MainForm(settings, apiClient, lectorBiometrico, realtimeClient));
    }
}
