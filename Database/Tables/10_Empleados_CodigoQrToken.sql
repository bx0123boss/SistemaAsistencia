-- ============================================================================
-- Fase 7.1: Credencial QR única por empleado
-- Agrega Empleados.CodigoQrToken (GUID único), rellena empleados existentes
-- y deja el valor por defecto para nuevas altas.
-- Script idempotente.
-- ============================================================================

IF COL_LENGTH(N'dbo.Empleados', N'CodigoQrToken') IS NULL
BEGIN
    ALTER TABLE dbo.Empleados
        ADD CodigoQrToken UNIQUEIDENTIFIER NULL;
END;
GO

-- Rellenar empleados existentes con un token único.
UPDATE dbo.Empleados
SET CodigoQrToken = NEWID()
WHERE CodigoQrToken IS NULL;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.default_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.Empleados')
      AND name = N'DF_Empleados_CodigoQrToken'
)
BEGIN
    ALTER TABLE dbo.Empleados
        ADD CONSTRAINT DF_Empleados_CodigoQrToken DEFAULT (NEWID()) FOR CodigoQrToken;
END;
GO

-- Verificación final de nulos antes de endurecer la columna.
UPDATE dbo.Empleados
SET CodigoQrToken = NEWID()
WHERE CodigoQrToken IS NULL;
GO

IF EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Empleados')
      AND name = N'CodigoQrToken'
      AND is_nullable = 1
)
BEGIN
    ALTER TABLE dbo.Empleados
        ALTER COLUMN CodigoQrToken UNIQUEIDENTIFIER NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.Empleados')
      AND name = N'UQ_Empleados_CodigoQrToken'
)
BEGIN
    CREATE UNIQUE INDEX UQ_Empleados_CodigoQrToken
        ON dbo.Empleados (CodigoQrToken);
END;
GO
