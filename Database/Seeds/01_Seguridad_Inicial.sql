-- ============================================================================
-- Seed inicial de Seguridad: Roles y Permisos del Sistema
-- ============================================================================

INSERT INTO dbo.Roles (Nombre, Descripcion)
SELECT v.Nombre, v.Descripcion
FROM (VALUES
    (N'Administrador',    N'Acceso total a configuración, seguridad, asistencia y nómina.'),
    (N'Recursos Humanos', N'Administración de empleados, incidencias, vacaciones y nómina.'),
    (N'Supervisor',       N'Consulta y autorización operativa de asistencia e incidencias.'),
    (N'Empleado',         N'Consulta de asistencia personal, vacaciones y recibos internos.')
) AS v(Nombre, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles r WHERE r.Nombre = v.Nombre);
GO

INSERT INTO dbo.PermisosSistema (Clave, Modulo, Descripcion)
SELECT v.Clave, v.Modulo, v.Descripcion
FROM (VALUES
    (N'Seguridad.Usuarios.Ver',        N'Seguridad',    N'Consultar usuarios y roles'),
    (N'Seguridad.Usuarios.Admin',      N'Seguridad',    N'Crear, editar y desactivar usuarios'),
    (N'Seguridad.Auditoria.Ver',       N'Seguridad',    N'Consultar bitácora de auditoría'),
    (N'Empleados.Ver',                 N'Empleados',    N'Consultar catálogo de empleados'),
    (N'Empleados.Admin',               N'Empleados',    N'Administrar empleados y sueldos'),
    (N'Horarios.Admin',                N'Horarios',     N'Configurar y asignar horarios'),
    (N'Asistencia.Registrar',          N'Asistencia',   N'Registrar marcaciones manuales'),
    (N'Asistencia.Corregir',           N'Asistencia',   N'Corregir marcaciones con auditoría'),
    (N'Incidencias.Admin',             N'Incidencias',  N'Registrar y autorizar incidencias y permisos'),
    (N'Vacaciones.Admin',              N'Vacaciones',   N'Administrar solicitudes y saldos de vacaciones'),
    (N'HorasExtras.Admin',             N'HorasExtras',  N'Configurar y autorizar horas extras'),
    (N'Nomina.Calcular',               N'Nomina',       N'Calcular, versionar y pagar nóminas'),
    (N'Reportes.Ver',                  N'Reportes',     N'Consultar reportes operativos y de nómina')
) AS v(Clave, Modulo, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PermisosSistema p WHERE p.Clave = v.Clave);
GO

-- Asignar todos los permisos al rol Administrador
INSERT INTO dbo.RolPermisos (RolId, PermisoId)
SELECT r.Id, p.Id
FROM dbo.Roles r
CROSS JOIN dbo.PermisosSistema p
WHERE r.Nombre = N'Administrador'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.RolPermisos rp
      WHERE rp.RolId = r.Id AND rp.PermisoId = p.Id
  );
GO
