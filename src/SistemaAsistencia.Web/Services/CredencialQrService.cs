using QRCoder;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Genera y valida la credencial QR única de un empleado.
/// El payload incluye datos del empleado + el token GUID almacenado en Empleados.CodigoQrToken.
/// </summary>
public class CredencialQrService
{
    private const string Prefijo = "SAQR";
    private const string Version = "v1";

    private readonly EmpleadoService _empleadoService;

    public CredencialQrService(EmpleadoService empleadoService)
    {
        _empleadoService = empleadoService;
    }

    public string ConstruirPayload(Empleado empleado)
    {
        string numero = Uri.EscapeDataString(empleado.NumeroEmpleado);
        return $"{Prefijo}|{Version}|{empleado.Id}|{numero}|{empleado.CodigoQrToken:N}";
    }

    public async Task<byte[]> GenerarPngAsync(int empleadoId)
    {
        var empleado = await _empleadoService.ObtenerPorIdAsync(empleadoId)
            ?? throw new InvalidOperationException("No se encontró el empleado para generar el QR.");

        if (empleado.CodigoQrToken == Guid.Empty)
            throw new InvalidOperationException("El empleado no tiene token QR. Regenera la credencial.");

        string payload = ConstruirPayload(empleado);

        using var generator = new QRCodeGenerator();
        using var qrData = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(20);
    }

    public async Task<Empleado?> ValidarCredencialAsync(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return null;

        string[] partes = payload.Trim().Split('|');
        if (partes.Length != 5)
            return null;

        if (!string.Equals(partes[0], Prefijo, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(partes[1], Version, StringComparison.OrdinalIgnoreCase))
            return null;

        if (!int.TryParse(partes[2], out int empleadoId))
            return null;

        if (!Guid.TryParseExact(partes[4], "N", out Guid token))
            return null;

        string numeroEmpleado = Uri.UnescapeDataString(partes[3]);

        var empleado = await _empleadoService.ObtenerPorIdAsync(empleadoId);
        if (empleado is null)
            return null;

        if (!string.Equals(empleado.NumeroEmpleado, numeroEmpleado, StringComparison.OrdinalIgnoreCase))
            return null;

        if (empleado.CodigoQrToken != token)
            return null;

        return empleado;
    }
}
