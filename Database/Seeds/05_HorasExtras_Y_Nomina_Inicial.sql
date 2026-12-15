-- ============================================================================
-- Seed inicial: ReglasHorasExtras, CalendarioNomina, ConceptosNomina
-- ============================================================================

INSERT INTO dbo.ReglasHorasExtras (Nombre, Descripcion, FactorPago, LimiteHoras, FechaInicioVigencia)
SELECT v.Nombre, v.Descripcion, v.FactorPago, v.LimiteHoras, v.FechaInicioVigencia
FROM (VALUES
    (N'Tarifa individual base', N'Cálculo directo con la tarifa individual vigente del empleado (factor 1.00).', 1.00, NULL, '2025-01-01')
) AS v(Nombre, Descripcion, FactorPago, LimiteHoras, FechaInicioVigencia)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ReglasHorasExtras r WHERE r.Nombre = v.Nombre);
GO

INSERT INTO dbo.CalendarioNomina (Nombre)
SELECT N'Calendario General'
WHERE NOT EXISTS (SELECT 1 FROM dbo.CalendarioNomina WHERE Nombre = N'Calendario General');
GO

INSERT INTO dbo.ConceptosNomina (Nombre, TipoConcepto, Descripcion)
SELECT v.Nombre, v.TipoConcepto, v.Descripcion
FROM (VALUES
    (N'Sueldo ordinario',                       N'Percepcion', N'Remuneración ordinaria del periodo.'),
    (N'Horas extras',                           N'Percepcion', N'Horas adicionales trabajadas.'),
    (N'Pago por descanso obligatorio trabajado', N'Percepcion', N'Concepto adicional por laborar en descanso obligatorio.'),
    (N'Prima vacacional',                        N'Percepcion', N'Prima sobre los días de vacaciones disfrutados en el periodo.'),
    (N'Bonificación',                           N'Percepcion', N'Bonificación adicional autorizada.'),
    (N'Ajuste positivo',                        N'Percepcion', N'Ajuste manual a favor del empleado.'),
    (N'Descuento por falta',                    N'Deduccion',  N'Deducción por falta injustificada.'),
    (N'Descuento por permiso sin goce',         N'Deduccion',  N'Deducción por permiso sin goce de sueldo.'),
    (N'Descuento por retardo',                  N'Deduccion',  N'Deducción por retardo conforme a la regla configurada.'),
    (N'Ajuste negativo',                        N'Deduccion',  N'Ajuste manual o descuento autorizado.')
) AS v(Nombre, TipoConcepto, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ConceptosNomina c WHERE c.Nombre = v.Nombre);
GO
