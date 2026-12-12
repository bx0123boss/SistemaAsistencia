-- ============================================================================
-- Fase 1: Seguridad y Auditoría
-- Tablas: Roles, Usuarios, UsuarioRoles, PermisosSistema, RolPermisos, Auditoria
-- Motor: SQL Server
-- ============================================================================

IF OBJECT_ID(N'dbo.Roles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Roles
    (
        Id            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
        Nombre        NVARCHAR(80)      NOT NULL,
        Descripcion   NVARCHAR(250)     NULL,
        Activo        BIT               NOT NULL CONSTRAINT DF_Roles_Activo DEFAULT (1),
        FechaCreacion DATETIME2(0)      NOT NULL CONSTRAINT DF_Roles_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT UQ_Roles_Nombre UNIQUE (Nombre)
    );
END;
GO

IF OBJECT_ID(N'dbo.Usuarios', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Usuarios
    (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuarios PRIMARY KEY,
        NombreUsuario  NVARCHAR(60)      NOT NULL,
        NombreCompleto NVARCHAR(150)     NOT NULL,
        Email          NVARCHAR(150)     NULL,
        PasswordHash   NVARCHAR(512)     NOT NULL,
        Activo         BIT               NOT NULL CONSTRAINT DF_Usuarios_Activo DEFAULT (1),
        FechaCreacion  DATETIME2(0)      NOT NULL CONSTRAINT DF_Usuarios_FechaCreacion DEFAULT (SYSUTCDATETIME()),
        UltimoAcceso   DATETIME2(0)      NULL,
        CONSTRAINT UQ_Usuarios_NombreUsuario UNIQUE (NombreUsuario)
    );
END;
GO

IF OBJECT_ID(N'dbo.UsuarioRoles', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UsuarioRoles
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UsuarioRoles PRIMARY KEY,
        UsuarioId       INT               NOT NULL,
        RolId           INT               NOT NULL,
        FechaAsignacion DATETIME2(0)      NOT NULL CONSTRAINT DF_UsuarioRoles_FechaAsignacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_UsuarioRoles_Usuarios FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(Id),
        CONSTRAINT FK_UsuarioRoles_Roles    FOREIGN KEY (RolId)     REFERENCES dbo.Roles(Id),
        CONSTRAINT UQ_UsuarioRoles_Usuario_Rol UNIQUE (UsuarioId, RolId)
    );
END;
GO

IF OBJECT_ID(N'dbo.PermisosSistema', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PermisosSistema
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PermisosSistema PRIMARY KEY,
        Clave       NVARCHAR(100)     NOT NULL,
        Modulo      NVARCHAR(60)      NOT NULL,
        Descripcion NVARCHAR(250)     NULL,
        Activo      BIT               NOT NULL CONSTRAINT DF_PermisosSistema_Activo DEFAULT (1),
        CONSTRAINT UQ_PermisosSistema_Clave UNIQUE (Clave)
    );
END;
GO

IF OBJECT_ID(N'dbo.RolPermisos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RolPermisos
    (
        Id              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolPermisos PRIMARY KEY,
        RolId           INT               NOT NULL,
        PermisoId       INT               NOT NULL,
        FechaAsignacion DATETIME2(0)      NOT NULL CONSTRAINT DF_RolPermisos_FechaAsignacion DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_RolPermisos_Roles    FOREIGN KEY (RolId)     REFERENCES dbo.Roles(Id),
        CONSTRAINT FK_RolPermisos_Permisos FOREIGN KEY (PermisoId) REFERENCES dbo.PermisosSistema(Id),
        CONSTRAINT UQ_RolPermisos_Rol_Permiso UNIQUE (RolId, PermisoId)
    );
END;
GO

IF OBJECT_ID(N'dbo.Auditoria', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Auditoria
    (
        Id                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Auditoria PRIMARY KEY,
        UsuarioId         INT                  NULL,
        Fecha             DATETIME2(0)         NOT NULL CONSTRAINT DF_Auditoria_Fecha DEFAULT (SYSUTCDATETIME()),
        TablaAfectada     NVARCHAR(100)        NOT NULL,
        RegistroId        NVARCHAR(100)        NULL,
        Accion            NVARCHAR(60)         NOT NULL,
        ValoresAnteriores NVARCHAR(MAX)        NULL,
        ValoresNuevos     NVARCHAR(MAX)        NULL,
        CONSTRAINT FK_Auditoria_Usuarios FOREIGN KEY (UsuarioId) REFERENCES dbo.Usuarios(Id)
    );

    CREATE INDEX IX_Auditoria_Fecha ON dbo.Auditoria (Fecha DESC);
    CREATE INDEX IX_Auditoria_Tabla_Fecha ON dbo.Auditoria (TablaAfectada, Fecha DESC);
END;
GO
