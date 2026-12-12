namespace SistemaAsistencia.Web.Models;

/// <summary>
/// Representa una entrada de la bitácora dbo.Auditoria.
/// </summary>
public class AuditoriaRegistro
{
    public long Id { get; set; }
    public int? UsuarioId { get; set; }
    public string? NombreUsuario { get; set; }
    public DateTime Fecha { get; set; }
    public string TablaAfectada { get; set; } = string.Empty;
    public string? RegistroId { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string? ValoresAnteriores { get; set; }
    public string? ValoresNuevos { get; set; }
}
