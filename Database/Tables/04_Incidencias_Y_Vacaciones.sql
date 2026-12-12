-- ============================================================================
-- Fase 4: Incidencias, Permisos, Días No Laborados y Vacaciones
-- Tablas: TiposIncidencia, Incidencias, TiposPermiso, Permisos,
--         DiasNoLaborados, Vacaciones
-- Motor: SQL Server
-- ============================================================================

IF OBJECT_ID(N'dbo.TiposIncidencia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TiposIncidencia
    (
        Id               INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposIncidencia PRIMARY KEY,
        Nombre           NVARCHAR(80)      NOT NULL,
        Descripcion      NVARCHAR(250)     NULL,
        AfectaAsistencia BIT               NOT NULL CONSTRAINT DF_TiposIncidencia_AfectaAsistencia DEFAULT (1),
        AfectaSueldo     BIT               NOT NULL CONSTRAINT DF_TiposIncidencia_AfectaSueldo DEFAULT (0),
        Activo           BIT               NOT NULL CONSTRAINT DF_TiposIncidencia_Activo DEFAULT (1),
        CONSTRAINT UQ_TiposIncidencia_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.Incidencias', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Incidencias
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Incidencias PRIMARY KEY,
        EmpleadoId        INT               NOT NULL,
        TipoIncidenciaId  INT               NOT NULL,
        FechaInicio       DATE              NOT NULL,
        FechaFin          DATE              NOT NULL,
        Motivo            NVARCHAR(300)     NOT NULL,
        Observaciones     NVARCHAR(400)     NULL,
        Estado            NVARCHAR(30)      NOT NULL CONSTRAINT DF_Incidencias_Estado DEFAULT (N'Pendiente'),
        UsuarioRegistroId INT               NULL,
        FechaRegistro     DATETIME2(0)      NOT NULL CONSTRAINT DF_Incidencias_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_Incidencias_Empleados FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_Incidencias_Tipos     FOREIGN KEY (TipoIncidenciaId)  REFERENCES dbo.TiposIncidencia(Id),
        CONSTRAINT FK_Incidencias_Usuarios  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_Incidencias_Fechas    CHECK (FechaFin >= FechaInicio),
        CONSTRAINT CK_Incidencias_Estado    CHECK (Estado IN (N'Pendiente', N'Autorizada', N'Rechazada'))
    );

    CREATE INDEX IX_Incidencias_Empleado_Fechas
        ON dbo.Incidencias (EmpleadoId, FechaInicio, FechaFin, Estado);
END;
GO

IF OBJECT_ID(N'dbo.TiposPermiso', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TiposPermiso
    (
        Id      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TiposPermiso PRIMARY KEY,
        Nombre  NVARCHAR(80)      NOT NULL,
        ConGoce BIT               NOT NULL CONSTRAINT DF_TiposPermiso_ConGoce DEFAULT (1),
        Activo  BIT               NOT NULL CONSTRAINT DF_TiposPermiso_Activo DEFAULT (1),
        CONSTRAINT UQ_TiposPermiso_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.Permisos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Permisos
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permisos PRIMARY KEY,
        EmpleadoId        INT               NOT NULL,
        TipoPermisoId     INT               NOT NULL,
        FechaInicio       DATE              NOT NULL,
        FechaFin          DATE              NOT NULL,
        HoraInicio        TIME(0)           NULL,
        HoraFin           TIME(0)           NULL,
        Motivo            NVARCHAR(300)     NOT NULL,
        Estado            NVARCHAR(30)      NOT NULL CONSTRAINT DF_Permisos_Estado DEFAULT (N'Pendiente'),
        UsuarioRegistroId INT               NULL,
        FechaRegistro     DATETIME2(0)      NOT NULL CONSTRAINT DF_Permisos_FechaRegistro DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_Permisos_Empleados FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_Permisos_Tipos     FOREIGN KEY (TipoPermisoId)     REFERENCES dbo.TiposPermiso(Id),
        CONSTRAINT FK_Permisos_Usuarios  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_Permisos_Fechas    CHECK (FechaFin >= FechaInicio),
        CONSTRAINT CK_Permisos_Estado    CHECK (Estado IN (N'Pendiente', N'Autorizado', N'Rechazado'))
    );

    CREATE INDEX IX_Permisos_Empleado_Fechas
        ON dbo.Permisos (EmpleadoId, FechaInicio, FechaFin, Estado);
END;
GO

IF OBJECT_ID(N'dbo.DiasNoLaborados', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.DiasNoLaborados
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_DiasNoLaborados PRIMARY KEY,
        Fecha       DATE              NOT NULL,
        Nombre      NVARCHAR(120)     NOT NULL,
        Tipo        NVARCHAR(40)      NOT NULL,
        Descripcion NVARCHAR(300)     NULL,
        Activo      BIT               NOT NULL CONSTRAINT DF_DiasNoLaborados_Activo DEFAULT (1),
        CONSTRAINT UQ_DiasNoLaborados_Fecha UNIQUE (Fecha),
        CONSTRAINT CK_DiasNoLaborados_Tipo  CHECK (Tipo IN (N'DescansoObligatorio', N'Empresa'))
    );
END;
GO

IF OBJECT_ID(N'dbo.Vacaciones', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Vacaciones
    (
        Id                INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vacaciones PRIMARY KEY,
        EmpleadoId        INT               NOT NULL,
        FechaSolicitud    DATE              NOT NULL CONSTRAINT DF_Vacaciones_FechaSolicitud DEFAULT (CAST(GETDATE() AS DATE)),
        FechaInicio       DATE              NOT NULL,
        FechaFin          DATE              NOT NULL,
        DiasSolicitados   INT               NOT NULL,
        DiasAutorizados   INT               NULL,
        Estado            NVARCHAR(30)      NOT NULL CONSTRAINT DF_Vacaciones_Estado DEFAULT (N'Pendiente'),
        Observaciones     NVARCHAR(400)     NULL,
        UsuarioRegistroId INT               NULL,
        CONSTRAINT FK_Vacaciones_Empleados FOREIGN KEY (EmpleadoId)        REFERENCES dbo.Empleados(Id),
        CONSTRAINT FK_Vacaciones_Usuarios  FOREIGN KEY (UsuarioRegistroId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT CK_Vacaciones_Fechas    CHECK (FechaFin >= FechaInicio),
        CONSTRAINT CK_Vacaciones_Dias      CHECK (DiasSolicitados > 0 AND (DiasAutorizados IS NULL OR DiasAutorizados >= 0)),
        CONSTRAINT CK_Vacaciones_Estado    CHECK (Estado IN (N'Pendiente', N'Autorizada', N'Rechazada'))
    );

    CREATE INDEX IX_Vacaciones_Empleado_Fechas
        ON dbo.Vacaciones (EmpleadoId, FechaInicio, FechaFin, Estado);
END;
GO
