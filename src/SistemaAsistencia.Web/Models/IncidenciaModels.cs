namespace SistemaAsistencia.Web.Models;

public class TipoIncidencia
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool AfectaAsistencia { get; set; }
    public bool AfectaSueldo { get; set; }
    public bool Activo { get; set; } = true;
}

public class Incidencia
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int TipoIncidenciaId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string? Observaciones { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public int? UsuarioRegistroId { get; set; }
    public DateTime FechaRegistro { get; set; }
}

public class TipoPermiso
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool ConGoce { get; set; }
    public bool Activo { get; set; } = true;
}

public class Permiso
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public int TipoPermisoId { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
    public string Motivo { get; set; } = string.Empty;
    public string Estado { get; set; } = "Pendiente";
    public int? UsuarioRegistroId { get; set; }
    public DateTime FechaRegistro { get; set; }
}

public class DiaNoLaborado
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Tipo { get; set; } = "DescansoObligatorio";
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;
}

public class Vacacion
{
    public int Id { get; set; }
    public int EmpleadoId { get; set; }
    public DateTime FechaSolicitud { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime FechaFin { get; set; }
    public int DiasSolicitados { get; set; }
    public int? DiasAutorizados { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public string? Observaciones { get; set; }
    public int? UsuarioRegistroId { get; set; }
}
