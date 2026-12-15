namespace SistemaAsistencia.Checador.Services;

/// <summary>
/// Contrato desacoplado para el lector de huellas USB.
/// La implementación real se integrará cuando el hardware y el SDK estén instalados.
/// </summary>
public interface ILectorBiometrico
{
    string Nombre { get; }
    bool Disponible { get; }
    string Estado { get; }

    event EventHandler<HuellaCapturadaEventArgs>? HuellaCapturada;

    Task IniciarAsync(CancellationToken cancellationToken = default);
    Task DetenerAsync();
}

public class HuellaCapturadaEventArgs : EventArgs
{
    /// <summary>
    /// Credencial o identificador con el que se debe registrar la marcación.
    /// La implementación real podrá obtener aquí el token/credencial del empleado identificado.
    /// </summary>
    public string CodigoCredencial { get; init; } = string.Empty;
}
