-- ============================================================================
-- Seed inicial: TiposIncidencia y TiposPermiso
-- ============================================================================

INSERT INTO dbo.TiposIncidencia (Nombre, Descripcion, AfectaAsistencia, AfectaSueldo)
SELECT v.Nombre, v.Descripcion, v.AfectaAsistencia, v.AfectaSueldo
FROM (VALUES
    (N'Falta',                N'Ausencia injustificada en día laborable.',                1, 1),
    (N'Retardo',              N'Llegada posterior a la tolerancia configurada.',         1, 0),
    (N'Ausencia justificada', N'Ausencia respaldada y autorizada sin descuento.',        0, 0),
    (N'Permiso con goce',     N'Ausencia cubierta por permiso con goce de sueldo.',      0, 0),
    (N'Permiso sin goce',     N'Ausencia cubierta por permiso sin goce de sueldo.',      0, 1),
    (N'Incapacidad',          N'Incapacidad médica registrada.',                         0, 0),
    (N'Otras incidencias',    N'Otra incidencia operativa registrada.',                  0, 0)
) AS v(Nombre, Descripcion, AfectaAsistencia, AfectaSueldo)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TiposIncidencia t WHERE t.Nombre = v.Nombre);
GO

INSERT INTO dbo.TiposPermiso (Nombre, ConGoce)
SELECT v.Nombre, v.ConGoce
FROM (VALUES
    (N'Permiso con goce de sueldo', 1),
    (N'Permiso sin goce de sueldo', 0)
) AS v(Nombre, ConGoce)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TiposPermiso tp WHERE tp.Nombre = v.Nombre);
GO
