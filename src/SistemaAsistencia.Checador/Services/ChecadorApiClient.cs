using System.Net.Http.Json;
using System.Text.Json;
using SistemaAsistencia.Checador.Configuracion;
using SistemaAsistencia.Checador.Models;

namespace SistemaAsistencia.Checador.Services;

public class ChecadorApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public ChecadorApiClient(ChecadorSettings settings)
    {
        var handler = new HttpClientHandler();

        if (settings.IgnorarCertificadoLocal)
        {
            handler.ServerCertificateCustomValidationCallback = (request, _, _, errors) =>
            {
                // Solo relajamos la validación para el servidor local de desarrollo.
                if (request.RequestUri?.IsLoopback == true)
                    return true;

                return errors == System.Net.Security.SslPolicyErrors.None;
            };
        }

        _httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(EnsureTrailingSlash(settings.UrlBase)),
            Timeout = TimeSpan.FromSeconds(15)
        };
        _apiKey = settings.ApiKey;
    }

    public async Task<ChecadorRespuesta> ProbarConexionAsync(CancellationToken cancellationToken = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/checador/estado");
        AgregarApiKey(request);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await LeerRespuestaAsync(response, cancellationToken);
    }

    public async Task<ChecadorRespuesta> RegistrarAsync(
        string codigoQr,
        string tipoEvento,
        string origen,
        string dispositivoId,
        CancellationToken cancellationToken = default)
    {
        var payload = new ChecadorRegistroRequest
        {
            CodigoQr = codigoQr,
            TipoEvento = tipoEvento,
            Origen = origen,
            DispositivoId = dispositivoId
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/checador/registrar")
        {
            Content = JsonContent.Create(payload)
        };
        AgregarApiKey(request);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        return await LeerRespuestaAsync(response, cancellationToken);
    }

    private void AgregarApiKey(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(_apiKey))
            request.Headers.TryAddWithoutValidation("X-Api-Key", _apiKey);
    }

    private static async Task<ChecadorRespuesta> LeerRespuestaAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        ChecadorRespuesta? resultado = null;

        try
        {
            resultado = await response.Content.ReadFromJsonAsync<ChecadorRespuesta>(
                cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            // La respuesta no era JSON; se intenta leer como texto abajo.
        }

        if (resultado is null)
        {
            string texto = await response.Content.ReadAsStringAsync(cancellationToken);
            resultado = new ChecadorRespuesta
            {
                Exito = response.IsSuccessStatusCode,
                Mensaje = string.IsNullOrWhiteSpace(texto)
                    ? response.ReasonPhrase ?? "Error de comunicación con el servidor."
                    : texto
            };
        }

        if (!response.IsSuccessStatusCode)
            resultado.Exito = false;

        if (string.IsNullOrWhiteSpace(resultado.Mensaje) && !resultado.Exito)
            resultado.Mensaje = "No se pudo registrar la marcación.";

        return resultado;
    }

    private static string EnsureTrailingSlash(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "http://localhost:5279/";

        return url.EndsWith('/') ? url : url + "/";
    }
}
