-- ============================================================================
-- Fase 3: Asistencia Manual
-- Tablas: EventosAsistencia, CorreccionesAsistencia, AsistenciaDiaria
-- Motor: SQL Server
-- ============================================================================

IF OBJECT_ID(N'dbo.EventosAsistencia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EventosAsistencia
    (
        Id            BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EventosAsistencia PRIMARY KEY,
        EmpleadoId    INT                  NOT NULL,
        FechaHora     DATETIME2(0)         NOT NULL,
        TipoEvento    NVARCHAR(30)         NOT NULL,
        Origen        NVARCHAR(30)         NOT NULL CONSTRAINT DF_EventosAsistencia_Origen DEFAULT (N'Manual'),
        DispositivoId NVARCHAR(80)         NULL,
        FechaRegistro DATETIME2(0)         NOT NULL CONSTRAINT DF_EventosAsistencia_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_EventosAsistencia_Empleados  FOREIGN KEY (EmpleadoId) REFERENCES dbo.Empleados(Id),
        CONSTRAINT CK_EventosAsistencia_TipoEvento CHECK (TipoEvento IN (N'Entrada', N'SalidaComida', N'EntradaComida', N'Salida')),
        CONSTRAINT CK_EventosAsistencia_Origen     CHECK (Origen IN (N'Manual', N'Biometrico', N'WebcamQR', N'CelularQR'))
    );

    CREATE INDEX IX_EventosAsistencia_Empleado_FechaHora
        ON dbo.EventosAsistencia (EmpleadoId, FechaHora);
END;
GO

IF OBJECT_ID(N'dbo.CorreccionesAsistencia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CorreccionesAsistencia
    (
        Id                  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_CorreccionesAsistencia PRIMARY KEY,
        EventoAsistenciaId  BIGINT               NOT NULL,
        EmpleadoId          INT                  NOT NULL,
        FechaHoraOriginal   DATETIME2(0)         NOT NULL,
        FechaHoraCorregida  DATETIME2(0)         NOT NULL,
        TipoEventoOriginal  NVARCHAR(30)         NOT NULL,
        TipoEventoCorregido NVARCHAR(30)         NOT NULL,
        Motivo              NVARCHAR(300)        NOT NULL,
        UsuarioRegistroId   INT                  NULL,
        FechaRegistro       DATETIME2(0)         NOT NULL CONSTRAINT DF_CorreccionesAsistencia_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_CorreccionesAsistencia_Evento    FOREIGN KEY (EventoAsistenciaId) REFERENCES dbo.EventosAsistencia(Id),
        CONSTRAINT FK_CorreccionesAsistencia_Empleado  FOREIGN KEY (EmpleadoId)         REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_CorreccionesAsistencia_Usuario   FOREIGN KEY (UsuarioRegistroId)  REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_CorreccionesAsistencia_TipoCorr  CHECK (TipoEventoCorregido IN (N'Entrada', N'SalidaComida', N'EntradaComida', N'Salida'))
    );

    CREATE INDEX IX_CorreccionesAsistencia_Evento
        ON dbo.CorreccionesAsistencia (EventoAsistenciaId, Id DESC);
END;
GO

IF OBJECT_ID(N'dbo.AsistenciaDiaria', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AsistenciaDiaria
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AsistenciaDiaria PRIMARY KEY,
        EmpleadoId        INT                  NOT NULL,
        Fecha             DATE                 NOT NULL,
        HoraEntrada       TIME(0)              NULL,
        HoraSalidaComida  TIME(0)              NULL,
        HoraEntradaComida TIME(0)              NULL,
        HoraSalida        TIME(0)              NULL,
        MinutosRetardo    INT                  NOT NULL CONSTRAINT DF_AsistenciaDiaria_Retardo DEFAULT (0),
        MinutosTrabajados INT                  NOT NULL CONSTRAINT DF_AsistenciaDiaria_Trabajados DEFAULT (0),
        MinutosComida     INT                  NOT NULL CONSTRAINT DF_AsistenciaDiaria_Comida DEFAULT (0),
        MinutosExtra      INT                  NOT NULL CONSTRAINT DF_AsistenciaDiaria_Extra DEFAULT (0),
        EstadoAsistencia  NVARCHAR(40)         NOT NULL,
        Observaciones     NVARCHAR(400)        NULL,
        FechaCalculo      DATETIME2(0)         NOT NULL CONSTRAINT DF_AsistenciaDiaria_FechaCalculo DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_AsistenciaDiaria_Empleados FOREIGN KEY (EmpleadoId) REFERENCES dbo.Empleados(Id),
        CONSTRAINT UQ_AsistenciaDiaria_Empleado_Fecha UNIQUE (EmpleadoId, Fecha)
    );

    CREATE INDEX IX_AsistenciaDiaria_Fecha_Estado
        ON dbo.AsistenciaDiaria (Fecha, EstadoAsistencia);
END;
GO
