using Microsoft.AspNetCore.SignalR.Client;
using SistemaAsistencia.Checador.Configuracion;
using SistemaAsistencia.Checador.Models;

namespace SistemaAsistencia.Checador.Services;

/// <summary>
/// Conexión SignalR del checador para recibir las marcaciones móviles.
/// </summary>
public class ChecadorRealtimeClient : IAsyncDisposable
{
    private readonly HubConnection _connection;

    public event Action<ChecadorNotificacionDto>? MarcacionRegistrada;

    public ChecadorRealtimeClient(ChecadorSettings settings)
    {
        string baseUrl = EnsureTrailingSlash(settings.UrlBase);
        string url = $"{baseUrl}hubs/checador?apiKey={Uri.EscapeDataString(settings.ApiKey ?? string.Empty)}";

        _connection = new HubConnectionBuilder()
            .WithUrl(url, options =>
            {
                if (settings.IgnorarCertificadoLocal)
                {
                    options.HttpMessageHandlerFactory = _ => CrearHandlerLocal();
                }
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<ChecadorNotificacionDto>(
            "MarcacionRegistrada",
            notificacion => MarcacionRegistrada?.Invoke(notificacion));
    }

    public async Task IniciarAsync(CancellationToken cancellationToken = default)
    {
        if (_connection.State == HubConnectionState.Disconnected)
            await _connection.StartAsync(cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }

    private static HttpMessageHandler CrearHandlerLocal()
    {
        var handler = new HttpClientHandler();
        handler.ServerCertificateCustomValidationCallback = (request, _, _, errors) =>
        {
            if (request.RequestUri?.IsLoopback == true)
                return true;

            return errors == System.Net.Security.SslPolicyErrors.None;
        };
        return handler;
    }

    private static string EnsureTrailingSlash(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return "http://localhost:5279/";

        return url.EndsWith('/') ? url : url + "/";
    }
}
