using System.Text.Json;

namespace SistemaAsistencia.Checador.Configuracion;

public class ChecadorSettings
{
    public string UrlBase { get; set; } = "https://localhost:7064";
    public string ApiKey { get; set; } = "CAMBIAR-ESTA-CLAVE-CHECADOR-2026";
    public string DispositivoId { get; set; } = "Checador-PC";
    public string ModoEntrada { get; set; } = "WebcamQR";
    public string TipoEventoDefault { get; set; } = "Entrada";
    public bool IgnorarCertificadoLocal { get; set; } = true;

    public static ChecadorSettings Load()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            return new ChecadorSettings();

        try
        {
            string json = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<ChecadorSettings>(
                json,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            return settings ?? new ChecadorSettings();
        }
        catch
        {
            return new ChecadorSettings();
        }
    }
}
