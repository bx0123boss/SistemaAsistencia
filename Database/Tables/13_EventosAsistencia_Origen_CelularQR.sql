-- ============================================================================
-- Fase 7.3: Ampliar el origen de EventosAsistencia para CelularQR
-- Permite Manual, Biometrico, WebcamQR y CelularQR.
-- Script idempotente.
-- ============================================================================

IF OBJECT_ID(N'dbo.EventosAsistencia', N'U') IS NOT NULL
BEGIN
    IF EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.EventosAsistencia')
          AND name = N'CK_EventosAsistencia_Origen'
    )
    BEGIN
        ALTER TABLE dbo.EventosAsistencia
            DROP CONSTRAINT CK_EventosAsistencia_Origen;
    END;

    ALTER TABLE dbo.EventosAsistencia
        ADD CONSTRAINT CK_EventosAsistencia_Origen
        CHECK (Origen IN (N'Manual', N'Biometrico', N'WebcamQR', N'CelularQR'));
END;
GO
