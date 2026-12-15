-- ============================================================================
-- Fase 2: Empleados y Horarios
-- Tablas: TiposSueldo, Empleados, HistorialSueldos, ConfiguracionEmpleados,
--         Horarios, HorariosDias, AsignacionesHorario
-- Motor: SQL Server
-- ============================================================================

IF OBJECT_ID(N'dbo.TiposSueldo', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TiposSueldo
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposSueldo PRIMARY KEY,
        Nombre      NVARCHAR(50)      NOT NULL,
        Descripcion NVARCHAR(200)     NULL,
        Activo      BIT               NOT NULL CONSTRAINT DF_TiposSueldo_Activo DEFAULT (1),
        CONSTRAINT UQ_TiposSueldo_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.Empleados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Empleados
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Empleados PRIMARY KEY,
        NumeroEmpleado    NVARCHAR(30)      NOT NULL,
        Nombre            NVARCHAR(100)     NOT NULL,
        ApellidoPaterno   NVARCHAR(100)     NOT NULL,
        ApellidoMaterno   NVARCHAR(100)     NULL,
        Telefono          NVARCHAR(30)      NULL,
        Correo            NVARCHAR(150)     NULL,
        FechaIngreso      DATE              NOT NULL,
        FechaBaja         DATE              NULL,
        Activo            BIT               NOT NULL CONSTRAINT DF_Empleados_Activo DEFAULT (1),
        FechaRegistro     DATETIME2(0)      NOT NULL CONSTRAINT DF_Empleados_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        FechaModificacion DATETIME2(0)      NULL,
        CodigoQrToken     UNIQUEIDENTIFIER  NOT NULL CONSTRAINT DF_Empleados_CodigoQrToken DEFAULT (NEWID()),
        CONSTRAINT UQ_Empleados_NumeroEmpleado UNIQUE (NumeroEmpleado),
        CONSTRAINT UQ_Empleados_CodigoQrToken UNIQUE (CodigoQrToken)
    );
END;
GO

IF OBJECT_ID(N'dbo.HistorialSueldos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistorialSueldos
    (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HistorialSueldos PRIMARY KEY,
        EmpleadoId          INT               NOT NULL,
        TipoSueldoId        INT               NOT NULL,
        Importe             DECIMAL(18,2)     NOT NULL,
        FechaInicioVigencia DATE              NOT NULL,
        FechaFinVigencia    DATE              NULL,
        FechaRegistro       DATETIME2(0)      NOT NULL CONSTRAINT DF_HistorialSueldos_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        UsuarioRegistroId   INT               NULL,
        Observaciones       NVARCHAR(300)     NULL,
        CONSTRAINT FK_HistorialSueldos_Empleados  FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_HistorialSueldos_TiposSueldo FOREIGN KEY (TipoSueldoId)     REFERENCES dbo.TiposSueldo(Id),
        CONSTRAINT FK_HistorialSueldos_Usuarios   FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_HistorialSueldos_Importe    CHECK (Importe >= 0),
        CONSTRAINT CK_HistorialSueldos_Vigencia   CHECK (FechaFinVigencia IS NULL OR FechaFinVigencia >= FechaInicioVigencia)
    );

    CREATE INDEX IX_HistorialSueldos_Empleado_Vigencia
        ON dbo.HistorialSueldos (EmpleadoId, FechaInicioVigencia, FechaFinVigencia);
END;
GO

IF OBJECT_ID(N'dbo.ConfiguracionEmpleados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConfiguracionEmpleados
    (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConfiguracionEmpleados PRIMARY KEY,
        EmpleadoId          INT               NOT NULL,
        PrecioHoraExtra     DECIMAL(18,2)     NOT NULL,
        FechaInicioVigencia DATE              NOT NULL,
        FechaFinVigencia    DATE              NULL,
        FechaRegistro       DATETIME2(0)      NOT NULL CONSTRAINT DF_ConfiguracionEmpleados_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        UsuarioRegistroId   INT               NULL,
        Observaciones       NVARCHAR(300)     NULL,
        CONSTRAINT FK_ConfiguracionEmpleados_Empleados FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_ConfiguracionEmpleados_Usuarios  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_ConfiguracionEmpleados_Tarifa    CHECK (PrecioHoraExtra >= 0),
        CONSTRAINT CK_ConfiguracionEmpleados_Vigencia  CHECK (FechaFinVigencia IS NULL OR FechaFinVigencia >= FechaInicioVigencia)
    );

    CREATE INDEX IX_ConfiguracionEmpleados_Empleado_Vigencia
        ON dbo.ConfiguracionEmpleados (EmpleadoId, FechaInicioVigencia, FechaFinVigencia);
END;
GO

IF OBJECT_ID(N'dbo.Horarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Horarios
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Horarios PRIMARY KEY,
        Nombre      NVARCHAR(100)     NOT NULL,
        Descripcion NVARCHAR(250)     NULL,
        Activo      BIT               NOT NULL CONSTRAINT DF_Horarios_Activo DEFAULT (1),
        CONSTRAINT UQ_Horarios_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.HorariosDias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HorariosDias
    (
        Id                       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_HorariosDias PRIMARY KEY,
        HorarioId                INT               NOT NULL,
        DiaSemana                TINYINT           NOT NULL,
        HoraEntrada              TIME(0)           NULL,
        HoraSalida               TIME(0)           NULL,
        HoraSalidaComida         TIME(0)           NULL,
        HoraEntradaComida        TIME(0)           NULL,
        DiaLaborable             BIT               NOT NULL CONSTRAINT DF_HorariosDias_DiaLaborable DEFAULT (1),
        ToleranciaRetardoMinutos INT               NOT NULL CONSTRAINT DF_HorariosDias_Tolerancia DEFAULT (0),
        CONSTRAINT FK_HorariosDias_Horarios   FOREIGN KEY (HorarioId) REFERENCES dbo.Horarios(Id),
        CONSTRAINT UQ_HorariosDias_HorarioDia UNIQUE (HorarioId, DiaSemana),
        CONSTRAINT CK_HorariosDias_DiaSemana  CHECK (DiaSemana BETWEEN 1 AND 7),
        CONSTRAINT CK_HorariosDias_Tolerancia CHECK (ToleranciaRetardoMinutos >= 0)
    );
END;
GO

IF OBJECT_ID(N'dbo.AsignacionesHorario', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AsignacionesHorario
    (
        Id                  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AsignacionesHorario PRIMARY KEY,
        EmpleadoId          INT               NOT NULL,
        HorarioId           INT               NOT NULL,
        FechaInicioVigencia DATE              NOT NULL,
        FechaFinVigencia    DATE              NULL,
        FechaRegistro       DATETIME2(0)      NOT NULL CONSTRAINT DF_AsignacionesHorario_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        UsuarioRegistroId   INT               NULL,
        Observaciones       NVARCHAR(300)     NULL,
        CONSTRAINT FK_AsignacionesHorario_Empleados FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_AsignacionesHorario_Horarios  FOREIGN KEY (HorarioId)         REFERENCES dbo.Horarios(Id),
        CONSTRAINT FK_AsignacionesHorario_Usuarios  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_AsignacionesHorario_Vigencia  CHECK (FechaFinVigencia IS NULL OR FechaFinVigencia >= FechaInicioVigencia)
    );

    CREATE INDEX IX_AsignacionesHorario_Empleado_Vigencia
        ON dbo.AsignacionesHorario (EmpleadoId, FechaInicioVigencia, FechaFinVigencia);
END;
GO
