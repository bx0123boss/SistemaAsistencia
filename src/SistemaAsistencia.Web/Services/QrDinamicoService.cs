using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using SistemaAsistencia.Web.DTOs;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Genera y valida el QR dinámico de recepción.
/// El token es HMAC-SHA256 sobre una ventana TOTP de 30 segundos; se acepta
/// la ventana actual y la anterior como tolerancia de red.
/// </summary>
public class QrDinamicoService
{
    private const string Prefijo = "SAREC";
    private const string Version = "v1";
    private const int VentanaSegundos = 30;

    private readonly IConfiguration _configuration;
    private readonly QrCodeImageService _qrCodeImageService;

    public QrDinamicoService(IConfiguration configuration, QrCodeImageService qrCodeImageService)
    {
        _configuration = configuration;
        _qrCodeImageService = qrCodeImageService;
    }

    public QrDinamicoDto GenerarQr(DateTime? fechaUtc = null)
    {
        DateTime utc = (fechaUtc ?? DateTime.UtcNow).ToUniversalTime();
        long timeStep = ObtenerTimeStep(utc);
        string token = ConstruirToken(timeStep);
        byte[] png = _qrCodeImageService.GenerarPng(token);

        int segundosRestantes = ObtenerSegundosRestantes(utc);
        return new QrDinamicoDto
        {
            Token = token,
            PngBase64 = Convert.ToBase64String(png),
            SegundosRestantes = segundosRestantes,
            ExpiraEn = utc.AddSeconds(segundosRestantes)
        };
    }

    public string GenerarToken(DateTime? fechaUtc = null)
    {
        DateTime utc = (fechaUtc ?? DateTime.UtcNow).ToUniversalTime();
        return ConstruirToken(ObtenerTimeStep(utc));
    }

    public bool ValidarToken(string? token, DateTime? fechaUtc = null)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        string[] partes = token.Trim().Split('|');
        if (partes.Length != 4)
            return false;

        if (!string.Equals(partes[0], Prefijo, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(partes[1], Version, StringComparison.OrdinalIgnoreCase))
            return false;

        if (!long.TryParse(partes[2], out long timeStep))
            return false;

        string firmaRecibida = partes[3].Trim().ToLowerInvariant();
        if (firmaRecibida.Length != 64)
            return false;

        DateTime utc = (fechaUtc ?? DateTime.UtcNow).ToUniversalTime();
        long actual = ObtenerTimeStep(utc);

        if (timeStep != actual && timeStep != actual - 1)
            return false;

        return CoincideFirma(timeStep, firmaRecibida);
    }

    private bool CoincideFirma(long timeStep, string firmaRecibida)
    {
        string esperada = CalcularFirma(timeStep);
        byte[] bytesEsperada = Encoding.UTF8.GetBytes(esperada);
        byte[] bytesRecibida = Encoding.UTF8.GetBytes(firmaRecibida);

        return bytesEsperada.Length == bytesRecibida.Length &&
               CryptographicOperations.FixedTimeEquals(bytesEsperada, bytesRecibida);
    }

    private string ConstruirToken(long timeStep)
    {
        string firma = CalcularFirma(timeStep);
        return $"{Prefijo}|{Version}|{timeStep}|{firma}";
    }

    private string CalcularFirma(long timeStep)
    {
        string secreto = ObtenerSecreto();
        byte[] datos = Encoding.UTF8.GetBytes($"{Prefijo}|{Version}|{timeStep}");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secreto));
        return Convert.ToHexString(hmac.ComputeHash(datos)).ToLowerInvariant();
    }

    private string ObtenerSecreto()
    {
        string? secreto = _configuration["Checador:QrDinamicoSecret"];
        if (string.IsNullOrWhiteSpace(secreto))
            throw new InvalidOperationException("Falta configurar Checador:QrDinamicoSecret.");

        return secreto;
    }

    private static long ObtenerTimeStep(DateTime utc) =>
        new DateTimeOffset(utc).ToUnixTimeSeconds() / VentanaSegundos;

    private static int ObtenerSegundosRestantes(DateTime utc)
    {
        long unix = new DateTimeOffset(utc).ToUnixTimeSeconds();
        int restante = VentanaSegundos - (int)(unix % VentanaSegundos);
        return restante <= 0 ? VentanaSegundos : restante;
    }
}
