-- ============================================================================
-- Fase 6.3: Prima dominical / descanso obligatorio trabajado
-- Agrega una bandera a AsistenciaDiaria para identificar los días en que el
-- empleado laboró en un día de descanso obligatorio.
-- Migración idempotente.
-- ============================================================================

IF COL_LENGTH(N'dbo.AsistenciaDiaria', N'TrabajoDescansoObligatorio') IS NULL
BEGIN
    ALTER TABLE dbo.AsistenciaDiaria
        ADD TrabajoDescansoObligatorio BIT NOT NULL CONSTRAINT DF_AsistenciaDiaria_TrabajoDescansoObligatorio DEFAULT (0);
END;
GO
