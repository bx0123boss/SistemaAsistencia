-- ============================================================================
-- Seed inicial de Empleados y Horarios: TiposSueldo
-- ============================================================================

INSERT INTO dbo.TiposSueldo (Nombre, Descripcion)
SELECT v.Nombre, v.Descripcion
FROM (VALUES
    (N'Diario',  N'Remuneración calculada por día laborado o pagado.'),
    (N'PorHora', N'Remuneración calculada por hora laborada.')
) AS v(Nombre, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.TiposSueldo ts WHERE ts.Nombre = v.Nombre);
GO
