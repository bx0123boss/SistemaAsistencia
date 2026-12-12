using System.ComponentModel.DataAnnotations;

namespace SistemaAsistencia.Web.DTOs;

public class UsuarioListadoDto
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? UltimoAcceso { get; set; }
    public List<int> RolesIds { get; set; } = new();
    public List<string> Roles { get; set; } = new();
}

public class UsuarioCrearDto
{
    [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
    [StringLength(60)]
    public string NombreUsuario { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(150)]
    public string NombreCompleto { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
    [StringLength(150)]
    public string? Email { get; set; }

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    public string Password { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;
    public List<int> RolesIds { get; set; } = new();
}

public class UsuarioActualizarDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(150)]
    public string NombreCompleto { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El correo electrónico no tiene un formato válido.")]
    [StringLength(150)]
    public string? Email { get; set; }

    public string? NuevaPassword { get; set; }
    public bool Activo { get; set; } = true;
    public List<int> RolesIds { get; set; } = new();
}

public class UsuarioSesionDto
{
    public int Id { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public List<string> Roles { get; set; } = new();
    public List<string> Permisos { get; set; } = new();
}
