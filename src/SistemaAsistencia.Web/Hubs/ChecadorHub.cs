using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.SignalR;

namespace SistemaAsistencia.Web.Hubs;

/// <summary>
/// Hub de notificaciones para la app WinForms de recepción.
/// El cliente se autentica con la API key compartida del checador.
/// </summary>
public class ChecadorHub : Hub
{
    private readonly IConfiguration _configuration;

    public ChecadorHub(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public override async Task OnConnectedAsync()
    {
        string? esperada = _configuration["Checador:ApiKey"];
        string? recibida = Context.GetHttpContext()?.Request.Query["apiKey"].FirstOrDefault();

        if (!SonIguales(esperada, recibida))
        {
            Context.Abort();
            return;
        }

        await base.OnConnectedAsync();
    }

    private static bool SonIguales(string? esperada, string? recibida)
    {
        if (string.IsNullOrWhiteSpace(esperada) || string.IsNullOrWhiteSpace(recibida))
            return false;

        byte[] bytesEsperada = Encoding.UTF8.GetBytes(esperada);
        byte[] bytesRecibida = Encoding.UTF8.GetBytes(recibida);

        return bytesEsperada.Length == bytesRecibida.Length &&
               CryptographicOperations.FixedTimeEquals(bytesEsperada, bytesRecibida);
    }
}
