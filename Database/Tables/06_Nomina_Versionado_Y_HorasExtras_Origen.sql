-- ============================================================================
-- Fase 5 (ajuste): Versionado real de nómina y origen de horas extras
-- Migración idempotente para bases de datos existentes.
--
-- Cambios:
--  1. HorasExtras.Origen (Automatico / Manual) para distinguir registros
--     calculados desde asistencia de los capturados/ajustados a mano.
--  2. NominaEmpleados: el detalle deja de sobrescribirse; cada recálculo o
--     ajuste genera una nueva fila por (NominaId, EmpleadoId, VersionCalculo).
--     Así el desglose anterior se conserva y los pagos quedan vinculados a la
--     versión sobre la que se hicieron.
-- Motor: SQL Server
-- ============================================================================

-- 1. Columna Origen en HorasExtras -------------------------------------------------
IF COL_LENGTH(N'dbo.HorasExtras', N'Origen') IS NULL
BEGIN
    ALTER TABLE dbo.HorasExtras
        ADD Origen NVARCHAR(20) NOT NULL CONSTRAINT DF_HorasExtras_Origen DEFAULT (N'Manual');
END;
GO

-- 2. Restricción de valores de Origen ---------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints cc
    WHERE cc.parent_object_id = OBJECT_ID(N'dbo.HorasExtras')
      AND cc.name = N'CK_HorasExtras_Origen'
)
BEGIN
    ALTER TABLE dbo.HorasExtras
        ADD CONSTRAINT CK_HorasExtras_Origen CHECK (Origen IN (N'Automatico', N'Manual'));
END;
GO

-- 3. Reclasificar registros generados automáticamente por la versión anterior -----
UPDATE dbo.HorasExtras
SET Origen = N'Automatico'
WHERE Origen = N'Manual'
  AND Observaciones LIKE N'Calculado automáticamente%';
GO

-- 4. Quitar la unicidad antigua (una fila por empleado) ---------------------------
IF EXISTS (
    SELECT 1
    FROM sys.key_constraints kc
    WHERE kc.parent_object_id = OBJECT_ID(N'dbo.NominaEmpleados')
      AND kc.name = N'UQ_NominaEmpleados_NomEmp'
)
BEGIN
    ALTER TABLE dbo.NominaEmpleados DROP CONSTRAINT UQ_NominaEmpleados_NomEmp;
END;
GO

-- 5. Unicidad versionada ----------------------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM sys.key_constraints kc
    WHERE kc.parent_object_id = OBJECT_ID(N'dbo.NominaEmpleados')
      AND kc.name = N'UQ_NominaEmpleados_NomEmpVersion'
)
BEGIN
    ALTER TABLE dbo.NominaEmpleados
        ADD CONSTRAINT UQ_NominaEmpleados_NomEmpVersion UNIQUE (NominaId, EmpleadoId, VersionCalculo);
END;
GO

-- 6. Índice de consulta por versión ----------------------------------------------
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    WHERE i.object_id = OBJECT_ID(N'dbo.NominaEmpleados')
      AND i.name = N'IX_NominaEmpleados_Nomina_Version'
)
BEGIN
    CREATE INDEX IX_NominaEmpleados_Nomina_Version
        ON dbo.NominaEmpleados (NominaId, VersionCalculo DESC);
END;
GO
