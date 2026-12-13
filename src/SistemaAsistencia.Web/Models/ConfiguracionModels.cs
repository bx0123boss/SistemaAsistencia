namespace SistemaAsistencia.Web.Models;

public class ConfiguracionSistema
{
    public string Clave { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
    public string Tipo { get; set; } = "texto";
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
}
