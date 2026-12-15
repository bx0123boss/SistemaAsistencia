using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Orquesta la validación de la credencial QR y el registro de la marcación,
/// reutilizando las reglas de negocio de AsistenciaService.
/// </summary>
public class ChecadorService
{
    private readonly CredencialQrService _credencialQrService;
    private readonly AsistenciaService _asistenciaService;

    public ChecadorService(CredencialQrService credencialQrService, AsistenciaService asistenciaService)
    {
        _credencialQrService = credencialQrService;
        _asistenciaService = asistenciaService;
    }

    public async Task<ChecadorRegistroRespuestaDto> RegistrarAsync(
        string codigoQr,
        string tipoEvento,
        string origen,
        string? dispositivoId)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(codigoQr))
                return Error("El código QR es obligatorio.");

            string tipo = tipoEvento.Trim();
            if (!TipoEventoAsistencia.Todos.Contains(tipo))
                return Error("Tipo de evento de asistencia no válido.");

            string origenNormalizado = origen.Trim();
            if (!string.Equals(origenNormalizado, "WebcamQR", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(origenNormalizado, "Biometrico", StringComparison.OrdinalIgnoreCase))
            {
                return Error("El origen debe ser WebcamQR o Biometrico.");
            }

            if (origenNormalizado.Equals("WebcamQR", StringComparison.OrdinalIgnoreCase))
                origenNormalizado = "WebcamQR";
            else
                origenNormalizado = "Biometrico";

            var empleado = await _credencialQrService.ValidarCredencialAsync(codigoQr);
            if (empleado is null)
                return Error("Código QR no válido o credencial no reconocida.");

            if (!empleado.Activo)
                return Error("El empleado está inactivo; no se puede registrar la marcación.");

            DateTime ahora = DateTime.Now;
            var dto = new RegistrarEventoAsistenciaDto
            {
                EmpleadoId = empleado.Id,
                Fecha = ahora.Date,
                HoraTexto = ahora.ToString("HH:mm"),
                TipoEvento = tipo,
                Origen = origenNormalizado,
                DispositivoId = string.IsNullOrWhiteSpace(dispositivoId) ? null : dispositivoId.Trim()
            };

            long eventoId = await _asistenciaService.RegistrarEventoAsync(dto, null);

            return new ChecadorRegistroRespuestaDto
            {
                Exito = true,
                Mensaje = "Marcación registrada correctamente.",
                EmpleadoId = empleado.Id,
                NumeroEmpleado = empleado.NumeroEmpleado,
                NombreEmpleado = empleado.NombreCompleto,
                TipoEvento = tipo,
                FechaHora = ahora,
                EventoId = eventoId
            };
        }
        catch (Exception ex)
        {
            return Error(ex.Message);
        }
    }

    private static ChecadorRegistroRespuestaDto Error(string mensaje) => new()
    {
        Exito = false,
        Mensaje = mensaje
    };
}
