-- ============================================================================
-- Fase 5: Horas Extras y Nómina Versionada
-- Tablas: ReglasHorasExtras, HorasExtras, CalendarioNomina, PeriodosNomina,
--         Nominas, NominaEmpleados, ConceptosNomina, DetalleNomina,
--         HistorialNomina, PagosNomina
-- Motor: SQL Server
-- ============================================================================

IF OBJECT_ID(N'dbo.ReglasHorasExtras', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ReglasHorasExtras
    (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ReglasHorasExtras PRIMARY KEY,
        Nombre              NVARCHAR(100)     NOT NULL,
        Descripcion         NVARCHAR(250)     NULL,
        FactorPago          DECIMAL(6,2)      NOT NULL,
        LimiteHoras         DECIMAL(6,2)      NULL,
        FechaInicioVigencia DATE              NOT NULL,
        FechaFinVigencia    DATE              NULL,
        Activo              BIT               NOT NULL CONSTRAINT DF_ReglasHorasExtras_Activo DEFAULT (1),
        CONSTRAINT UQ_ReglasHorasExtras_Nombre UNIQUE (Nombre),
        CONSTRAINT CK_ReglasHorasExtras_Factor CHECK (FactorPago >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.HorasExtras', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HorasExtras
    (
        Id                 BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HorasExtras PRIMARY KEY,
        EmpleadoId         INT                  NOT NULL,
        Fecha              DATE                 NOT NULL,
        Minutos            INT                  NOT NULL,
        Origen             NVARCHAR(20)         NOT NULL CONSTRAINT DF_HorasExtras_Origen DEFAULT (N'Manual'),
        ReglaHorasExtrasId INT                  NULL,
        ImporteCalculado   DECIMAL(18,2)        NOT NULL,
        Observaciones      NVARCHAR(300)        NULL,
        UsuarioRegistroId  INT                  NULL,
        FechaRegistro      DATETIME2(0)         NOT NULL CONSTRAINT DF_HorasExtras_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_HorasExtras_Empleados FOREIGN KEY (EmpleadoId)         REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_HorasExtras_Reglas    FOREIGN KEY (ReglaHorasExtrasId) REFERENCES dbo.ReglasHorasExtras(Id),
        CONSTRAINT FK_HorasExtras_Usuarios  FOREIGN KEY (UsuarioRegistroId)  REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_HorasExtras_Minutos   CHECK (Minutos >= 0),
        CONSTRAINT CK_HorasExtras_Importe   CHECK (ImporteCalculado >= 0),
        CONSTRAINT CK_HorasExtras_Origen    CHECK (Origen IN (N'Automatico', N'Manual'))
    );

    CREATE INDEX IX_HorasExtras_Empleado_Fecha
        ON dbo.HorasExtras (EmpleadoId, Fecha);
END;
GO

IF OBJECT_ID(N'dbo.CalendarioNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CalendarioNomina
    (
        Id     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CalendarioNomina PRIMARY KEY,
        Nombre NVARCHAR(100)     NOT NULL,
        Activo BIT               NOT NULL CONSTRAINT DF_CalendarioNomina_Activo DEFAULT (1),
        CONSTRAINT UQ_CalendarioNomina_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.PeriodosNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PeriodosNomina
    (
        Id                 INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PeriodosNomina PRIMARY KEY,
        CalendarioNominaId INT               NOT NULL,
        FechaInicio        DATE              NOT NULL,
        FechaFin           DATE              NOT NULL,
        FechaPago          DATE              NOT NULL,
        Estado             NVARCHAR(30)      NOT NULL CONSTRAINT DF_PeriodosNomina_Estado DEFAULT (N'Abierto'),
        FechaRegistro      DATETIME2(0)      NOT NULL CONSTRAINT DF_PeriodosNomina_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_PeriodosNomina_Calendario FOREIGN KEY (CalendarioNominaId) REFERENCES dbo.CalendarioNomina(Id),
        CONSTRAINT CK_PeriodosNomina_Fechas     CHECK (FechaFin >= FechaInicio),
        CONSTRAINT CK_PeriodosNomina_Estado     CHECK (Estado IN (N'Abierto', N'Calculado', N'Pagado'))
    );

    CREATE INDEX IX_PeriodosNomina_Calendario_Fechas
        ON dbo.PeriodosNomina (CalendarioNominaId, FechaInicio, FechaFin);
END;
GO

IF OBJECT_ID(N'dbo.Nominas', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Nominas
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Nominas PRIMARY KEY,
        PeriodoNominaId   INT               NOT NULL,
        FechaCalculo      DATETIME2(0)      NOT NULL CONSTRAINT DF_Nominas_FechaCalculo DEFAULT (SYSUTCDATETIME()),
        TotalPercepciones DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Nominas_TotalPercepciones DEFAULT (0),
        TotalDeducciones  DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Nominas_TotalDeducciones DEFAULT (0),
        TotalNeto         DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Nominas_TotalNeto DEFAULT (0),
        Estado            NVARCHAR(30)      NOT NULL CONSTRAINT DF_Nominas_Estado DEFAULT (N'Calculada'),
        UsuarioCalculoId  INT               NULL,
        FechaModificacion DATETIME2(0)      NULL,
        CONSTRAINT FK_Nominas_Periodo  FOREIGN KEY (PeriodoNominaId)  REFERENCES dbo.PeriodosNomina(Id),
        CONSTRAINT FK_Nominas_Usuario  FOREIGN KEY (UsuarioCalculoId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT UQ_Nominas_Periodo  UNIQUE (PeriodoNominaId),
        CONSTRAINT CK_Nominas_Estado   CHECK (Estado IN (N'Calculada', N'Autorizada'))
    );
END;
GO

IF OBJECT_ID(N'dbo.NominaEmpleados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.NominaEmpleados
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NominaEmpleados PRIMARY KEY,
        NominaId          INT                  NOT NULL,
        EmpleadoId        INT                  NOT NULL,
        SueldoBase        DECIMAL(18,2)        NOT NULL,
        TotalPercepciones DECIMAL(18,2)        NOT NULL,
        TotalDeducciones  DECIMAL(18,2)        NOT NULL,
        TotalNeto         DECIMAL(18,2)        NOT NULL,
        FechaCalculo      DATETIME2(0)         NOT NULL CONSTRAINT DF_NominaEmpleados_FechaCalculo DEFAULT (SYSUTCDATETIME()),
        VersionCalculo    INT                  NOT NULL CONSTRAINT DF_NominaEmpleados_Version DEFAULT (1),
        CONSTRAINT FK_NominaEmpleados_Nomina   FOREIGN KEY (NominaId)   REFERENCES dbo.Nominas(Id),
        CONSTRAINT FK_NominaEmpleados_Empleado FOREIGN KEY (EmpleadoId) REFERENCES dbo.Empleados(Id),
        CONSTRAINT UQ_NominaEmpleados_NomEmpVersion UNIQUE (NominaId, EmpleadoId, VersionCalculo)
    );

    CREATE INDEX IX_NominaEmpleados_Nomina_Version
        ON dbo.NominaEmpleados (NominaId, VersionCalculo DESC);
END;
GO

IF OBJECT_ID(N'dbo.ConceptosNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConceptosNomina
    (
        Id           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConceptosNomina PRIMARY KEY,
        Nombre       NVARCHAR(100)     NOT NULL,
        TipoConcepto NVARCHAR(20)      NOT NULL,
        Descripcion  NVARCHAR(250)     NULL,
        Activo       BIT               NOT NULL CONSTRAINT DF_ConceptosNomina_Activo DEFAULT (1),
        CONSTRAINT UQ_ConceptosNomina_Nombre UNIQUE (Nombre),
        CONSTRAINT CK_ConceptosNomina_Tipo   CHECK (TipoConcepto IN (N'Percepcion', N'Deduccion'))
    );
END;
GO

IF OBJECT_ID(N'dbo.DetalleNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DetalleNomina
    (
        Id               BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DetalleNomina PRIMARY KEY,
        NominaEmpleadoId BIGINT               NOT NULL,
        ConceptoNominaId INT                  NOT NULL,
        Descripcion      NVARCHAR(250)        NOT NULL,
        Cantidad         DECIMAL(18,4)        NOT NULL,
        ImporteUnitario  DECIMAL(18,2)        NOT NULL,
        ImporteTotal     DECIMAL(18,2)        NOT NULL,
        Origen           NVARCHAR(60)         NULL,
        ReferenciaId     NVARCHAR(60)         NULL,
        CONSTRAINT FK_DetalleNomina_NomEmp   FOREIGN KEY (NominaEmpleadoId) REFERENCES dbo.NominaEmpleados(Id),
        CONSTRAINT FK_DetalleNomina_Concepto FOREIGN KEY (ConceptoNominaId) REFERENCES dbo.ConceptosNomina(Id)
    );

    CREATE INDEX IX_DetalleNomina_NominaEmpleado
        ON dbo.DetalleNomina (NominaEmpleadoId);
END;
GO

IF OBJECT_ID(N'dbo.HistorialNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialNomina
    (
        Id              BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HistorialNomina PRIMARY KEY,
        NominaId        INT                  NOT NULL,
        Version         INT                  NOT NULL,
        Fecha           DATETIME2(0)         NOT NULL CONSTRAINT DF_HistorialNomina_Fecha DEFAULT (SYSUTCDATETIME()),
        UsuarioId       INT                  NULL,
        Accion          NVARCHAR(50)         NOT NULL,
        Motivo          NVARCHAR(300)        NOT NULL,
        DatosAnteriores NVARCHAR(MAX)        NULL,
        DatosNuevos     NVARCHAR(MAX)        NULL,
        CONSTRAINT FK_HistorialNomina_Nomina  FOREIGN KEY (NominaId)  REFERENCES dbo.Nominas(Id),
        CONSTRAINT FK_HistorialNomina_Usuario FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(Id)
    );

    CREATE INDEX IX_HistorialNomina_Nomina_Version
        ON dbo.HistorialNomina (NominaId, Version DESC);
END;
GO

IF OBJECT_ID(N'dbo.PagosNomina', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PagosNomina
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PagosNomina PRIMARY KEY,
        NominaEmpleadoId  BIGINT               NOT NULL,
        FechaPago         DATE                 NOT NULL,
        Importe           DECIMAL(18,2)        NOT NULL,
        MetodoPago        NVARCHAR(60)         NOT NULL,
        Referencia        NVARCHAR(100)        NULL,
        Observaciones     NVARCHAR(300)        NULL,
        UsuarioRegistroId INT                  NULL,
        CONSTRAINT FK_PagosNomina_NomEmp  FOREIGN KEY (NominaEmpleadoId)  REFERENCES dbo.NominaEmpleados(Id),
        CONSTRAINT FK_PagosNomina_Usuario FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_PagosNomina_Importe CHECK (Importe > 0)
    );

    CREATE INDEX IX_PagosNomina_NominaEmpleado
        ON dbo.PagosNomina (NominaEmpleadoId);
END;
GO
