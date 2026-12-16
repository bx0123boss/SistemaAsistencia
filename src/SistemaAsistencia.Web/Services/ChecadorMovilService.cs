using Microsoft.AspNetCore.SignalR;
using SistemaAsistencia.Web.DTOs;
using SistemaAsistencia.Web.Hubs;
using SistemaAsistencia.Web.Models;

namespace SistemaAsistencia.Web.Services;

/// <summary>
/// Valida la llave del dispositivo y el QR dinámico de recepción, registra la
/// marcación con AsistenciaService y notifica a la app WinForms por SignalR.
/// </summary>
public class ChecadorMovilService
{
    private readonly DispositivoEmpleadoService _dispositivoService;
    private readonly QrDinamicoService _qrDinamicoService;
    private readonly EmpleadoService _empleadoService;
    private readonly AsistenciaService _asistenciaService;
    private readonly IHubContext<ChecadorHub> _hubContext;
    private readonly ILogger<ChecadorMovilService> _logger;

    public ChecadorMovilService(
        DispositivoEmpleadoService dispositivoService,
        QrDinamicoService qrDinamicoService,
        EmpleadoService empleadoService,
        AsistenciaService asistenciaService,
        IHubContext<ChecadorHub> hubContext,
        ILogger<ChecadorMovilService> logger)
    {
        _dispositivoService = dispositivoService;
        _qrDinamicoService = qrDinamicoService;
        _empleadoService = empleadoService;
        _asistenciaService = asistenciaService;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task<ChecadorRegistroRespuestaDto> RegistrarAsync(ChecadorMovilRegistroDto dto)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(dto.LlaveHash))
                return Error("El dispositivo no tiene una llave vinculada.");

            if (string.IsNullOrWhiteSpace(dto.TokenQr))
                return Error("Debes escanear el QR dinámico de recepción.");

            string tipoEvento = dto.TipoEvento.Trim();
            if (!TipoEventoAsistencia.Todos.Contains(tipoEvento))
                return Error("Tipo de evento de asistencia no válido.");

            if (!_qrDinamicoService.ValidarToken(dto.TokenQr))
                return Error("El QR de recepción expiró o no es válido. Vuelve a escanear el código actual.");

            var dispositivo = await _dispositivoService.ObtenerActivoPorLlaveAsync(dto.LlaveHash);
            if (dispositivo is null)
                return Error("Dispositivo no vinculado o revocado. Solicita un nuevo enlace de activación.");

            var empleado = await _empleadoService.ObtenerPorIdAsync(dispositivo.EmpleadoId);
            if (empleado is null)
                return Error("No se encontró el empleado asociado al dispositivo.");

            if (!empleado.Activo)
                return Error("El empleado está inactivo; no se puede registrar la marcación.");

            DateTime ahora = DateTime.Now;
            var registrarDto = new RegistrarEventoAsistenciaDto
            {
                EmpleadoId = empleado.Id,
                Fecha = ahora.Date,
                HoraTexto = ahora.ToString("HH:mm"),
                TipoEvento = tipoEvento,
                Origen = "CelularQR",
                DispositivoId = $"Celular-{dispositivo.Id}"
            };

            long eventoId = await _asistenciaService.RegistrarEventoAsync(registrarDto, null);

            var respuesta = new ChecadorRegistroRespuestaDto
            {
                Exito = true,
                Mensaje = "Marcación registrada correctamente.",
                EmpleadoId = empleado.Id,
                NumeroEmpleado = empleado.NumeroEmpleado,
                NombreEmpleado = empleado.NombreCompleto,
                TipoEvento = tipoEvento,
                FechaHora = ahora,
                EventoId = eventoId
            };

            await NotificarAsync(empleado, tipoEvento, ahora, dispositivo.Id);
            return respuesta;
        }
        catch (Exception ex)
        {
            return Error(ex.Message);
        }
    }

    private async Task NotificarAsync(Empleado empleado, string tipoEvento, DateTime fechaHora, int dispositivoId)
    {
        try
        {
            var notificacion = new ChecadorNotificacionDto
            {
                EmpleadoId = empleado.Id,
                NombreEmpleado = empleado.NombreCompleto,
                TipoEvento = tipoEvento,
                FechaHora = fechaHora,
                Origen = "CelularQR",
                DispositivoId = $"Celular-{dispositivoId}"
            };

            await _hubContext.Clients.All.SendAsync("MarcacionRegistrada", notificacion);
        }
        catch (Exception ex)
        {
            // La marcación ya quedó registrada; una falla de notificación no debe revertirla.
            _logger.LogWarning(ex, "No se pudo notificar la marcación móvil al checador.");
        }
    }

    private static ChecadorRegistroRespuestaDto Error(string mensaje) => new()
    {
        Exito = false,
        Mensaje = mensaje
    };
}
