-- ============================================================================
-- Fase 6.1: Periodicidad del calendario de nómina
-- Agrega Periodicidad y DiasPago a CalendarioNomina para la generación
-- automática de periodos.
-- Migración idempotente para bases de datos existentes.
-- ============================================================================

-- 1. Periodicidad -----------------------------------------------------------------
IF COL_LENGTH(N'dbo.CalendarioNomina', N'Periodicidad') IS NULL
BEGIN
    ALTER TABLE dbo.CalendarioNomina
        ADD Periodicidad NVARCHAR(20) NOT NULL CONSTRAINT DF_CalendarioNomina_Periodicidad DEFAULT (N'Mensual');
END;
GO

-- 2. Días después del fin del periodo para la fecha de pago ----------------------
IF COL_LENGTH(N'dbo.CalendarioNomina', N'DiasPago') IS NULL
BEGIN
    ALTER TABLE dbo.CalendarioNomina
        ADD DiasPago INT NOT NULL CONSTRAINT DF_CalendarioNomina_DiasPago DEFAULT (0);
END;
GO

-- 3. Restricción de valores de Periodicidad --------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints cc
    WHERE cc.parent_object_id = OBJECT_ID(N'dbo.CalendarioNomina')
      AND cc.name = N'CK_CalendarioNomina_Periodicidad'
)
BEGIN
    ALTER TABLE dbo.CalendarioNomina
        ADD CONSTRAINT CK_CalendarioNomina_Periodicidad CHECK (Periodicidad IN (N'Semanal', N'Quincenal', N'Mensual'));
END;
GO
