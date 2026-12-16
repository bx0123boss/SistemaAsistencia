-- ============================================================================
-- Fase 7.3: Dispositivos móviles vinculados al empleado
-- Tabla: DispositivosEmpleado
-- Script idempotente.
-- ============================================================================

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.DispositivosEmpleado', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DispositivosEmpleado
    (
        Id                     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DispositivosEmpleado PRIMARY KEY,
        EmpleadoId             INT               NOT NULL,
        LlaveHash              NVARCHAR(128)     NULL,
        TokenActivacion        NVARCHAR(100)     NULL,
        TokenActivacionExpira  DATETIME2(0)      NULL,
        NombreDispositivo      NVARCHAR(150)     NULL,
        FechaVinculacion       DATETIME2(0)      NULL,
        Activo                 BIT               NOT NULL CONSTRAINT DF_DispositivosEmpleado_Activo DEFAULT (0),
        CONSTRAINT FK_DispositivosEmpleado_Empleados FOREIGN KEY (EmpleadoId) REFERENCES dbo.Empleados(Id),
        CONSTRAINT CK_DispositivosEmpleado_LlaveHash CHECK (LlaveHash IS NULL OR LEN(LlaveHash) = 64),
        CONSTRAINT CK_DispositivosEmpleado_Token CHECK (TokenActivacion IS NULL OR LEN(TokenActivacion) = 64)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DispositivosEmpleado')
      AND name = N'UQ_DispositivosEmpleado_LlaveHash'
)
BEGIN
    CREATE UNIQUE INDEX UQ_DispositivosEmpleado_LlaveHash
        ON dbo.DispositivosEmpleado (LlaveHash)
        WHERE LlaveHash IS NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DispositivosEmpleado')
      AND name = N'UQ_DispositivosEmpleado_EmpleadoActivo'
)
BEGIN
    CREATE UNIQUE INDEX UQ_DispositivosEmpleado_EmpleadoActivo
        ON dbo.DispositivosEmpleado (EmpleadoId)
        WHERE Activo = 1;
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DispositivosEmpleado')
      AND name = N'IX_DispositivosEmpleado_TokenActivacion'
)
BEGIN
    CREATE INDEX IX_DispositivosEmpleado_TokenActivacion
        ON dbo.DispositivosEmpleado (TokenActivacion)
        WHERE TokenActivacion IS NOT NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.DispositivosEmpleado')
      AND name = N'IX_DispositivosEmpleado_Empleado'
)
BEGIN
    CREATE INDEX IX_DispositivosEmpleado_Empleado
        ON dbo.DispositivosEmpleado (EmpleadoId);
END;
GO
