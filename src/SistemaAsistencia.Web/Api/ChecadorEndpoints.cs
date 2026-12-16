using System.Security.Cryptography;
using System.Text;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Services;

namespace SistemaAsistencia.Web.Api;

public static class ChecadorEndpoints
{
    public static IEndpointRouteBuilder MapChecadorEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/checador");

        group.MapGet("/estado", (HttpContext httpContext, IConfiguration configuracion) =>
        {
            if (!ApiKeyValida(httpContext, configuracion))
                return Results.Json(Error("API key inválida o checador sin configurar."), statusCode: StatusCodes.Status401Unauthorized);

            return Results.Ok(new ChecadorRegistroRespuestaDto
            {
                Exito = true,
                Mensaje = "Checador conectado."
            });
        });

        group.MapGet("/qr-dinamico", (
            HttpContext httpContext,
            IConfiguration configuracion,
            QrDinamicoService qrDinamicoService) =>
        {
            if (!ApiKeyValida(httpContext, configuracion))
                return Results.Json(Error("API key inválida o checador sin configurar."), statusCode: StatusCodes.Status401Unauthorized);

            try
            {
                return Results.Ok(qrDinamicoService.GenerarQr());
            }
            catch (Exception ex)
            {
                return Results.Json(Error(ex.Message), statusCode: StatusCodes.Status500InternalServerError);
            }
        });

        group.MapPost("/registrar", async (
            HttpContext httpContext,
            IConfiguration configuracion,
            ChecadorService checadorService,
            ChecadorRegistroDto dto) =>
        {
            if (!ApiKeyValida(httpContext, configuracion))
                return Results.Json(Error("API key inválida o checador sin configurar."), statusCode: StatusCodes.Status401Unauthorized);

            if (string.IsNullOrWhiteSpace(dto.CodigoQr) || string.IsNullOrWhiteSpace(dto.TipoEvento))
                return Results.BadRequest(Error("Debes enviar el código QR y el tipo de evento."));

            var respuesta = await checadorService.RegistrarAsync(
                dto.CodigoQr,
                dto.TipoEvento,
                dto.Origen,
                dto.DispositivoId);

            return respuesta.Exito
                ? Results.Ok(respuesta)
                : Results.BadRequest(respuesta);
        });

        return app;
    }

    private static ChecadorRegistroRespuestaDto Error(string mensaje) => new()
    {
        Exito = false,
        Mensaje = mensaje
    };

    private static bool ApiKeyValida(HttpContext httpContext, IConfiguration configuracion)
    {
        string? esperada = configuracion["Checador:ApiKey"];
        if (string.IsNullOrWhiteSpace(esperada))
            return false;

        string? recibida = httpContext.Request.Headers["X-Api-Key"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(recibida))
            return false;

        byte[] bytesEsperada = Encoding.UTF8.GetBytes(esperada);
        byte[] bytesRecibida = Encoding.UTF8.GetBytes(recibida);
        return bytesEsperada.Length == bytesRecibida.Length &&
               CryptographicOperations.FixedTimeEquals(bytesEsperada, bytesRecibida);
    }
}
