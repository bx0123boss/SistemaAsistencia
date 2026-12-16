using QRCoder;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Generador común de imágenes PNG a partir de un contenido QR.
/// </summary>
public class QrCodeImageService
{
    public byte[] GenerarPng(string contenido, int pixelsPorModulo = 20)
    {
        if (string.IsNullOrWhiteSpace(contenido))
            throw new ArgumentException("El contenido del QR es obligatorio.", nameof(contenido));

        using var generator = new QRCodeGenerator();
        using var qrData = generator.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrData);
        return qrCode.GetGraphic(pixelsPorModulo);
    }
}
