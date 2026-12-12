namespace SistemaAsistencia.Web.Models;

/// <summary>
/// Representa un rol de seguridad almacenado en dbo.Roles.
/// </summary>
public class Rol
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
}
