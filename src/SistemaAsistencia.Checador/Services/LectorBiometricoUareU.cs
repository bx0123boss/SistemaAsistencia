namespace SistemaAsistencia.Checador.Services;

/// <summary>
/// Adaptador preparado para DigitalPersona U.are.U 4500.
/// Por ahora permanece desconectado: no se asume ningún SDK ni hardware presente.
/// </summary>
public class LectorBiometricoUareU : ILectorBiometrico
{
    public string Nombre => "DigitalPersona U.are.U 4500";

    // El hardware/SDK se integrará cuando esté disponible físicamente.
    public bool Disponible => false;

    public string Estado => Disponible
        ? "Lector USB disponible."
        : "Lector USB desconectado (hardware/SDK no instalado).";

    public event EventHandler<HuellaCapturadaEventArgs>? HuellaCapturada;

    public Task IniciarAsync(CancellationToken cancellationToken = default)
    {
        // Pendiente: inicializar el SDK de DigitalPersona y suscribir el evento de captura.
        return Task.CompletedTask;
    }

    public Task DetenerAsync()
    {
        // Pendiente: liberar el SDK/captura cuando se integre el hardware.
        return Task.CompletedTask;
    }

    protected virtual void OnHuellaCapturada(HuellaCapturadaEventArgs e)
    {
        HuellaCapturada?.Invoke(this, e);
    }
}
