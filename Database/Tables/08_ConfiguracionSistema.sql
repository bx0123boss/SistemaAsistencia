-- ============================================================================
-- Fase 6.2: Configuración del sistema (clave-valor)
-- Tabla genérica para reglas configurables de nómina y otros módulos.
-- Migración idempotente.
-- ============================================================================

IF OBJECT_ID(N'dbo.ConfiguracionSistema', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConfiguracionSistema
    (
        Clave       NVARCHAR(100)  NOT NULL CONSTRAINT PK_ConfiguracionSistema PRIMARY KEY,
        Valor       NVARCHAR(500)  NOT NULL,
        Tipo        NVARCHAR(30)   NOT NULL,
        Descripcion NVARCHAR(300)  NULL,
        Activo      BIT            NOT NULL CONSTRAINT DF_ConfiguracionSistema_Activo DEFAULT (1),
        CONSTRAINT CK_ConfiguracionSistema_Tipo CHECK (Tipo IN (N'entero', N'decimal', N'texto', N'booleano', N'json'))
    );
END;
GO

-- Valores por defecto (conforme a LFT, editables por cada empresa) -------------
INSERT INTO dbo.ConfiguracionSistema (Clave, Valor, Tipo, Descripcion)
SELECT v.Clave, v.Valor, v.Tipo, v.Descripcion
FROM (VALUES
    (N'Nomina.DescuentoRetardoTipo',    N'Ninguno',     N'texto',   N'Tipo de descuento por retardo: Ninguno / Proporcional / DiaCompleto.'),
    (N'Nomina.PrimaDominical',         N'0.25',        N'decimal', N'Porcentaje adicional por trabajar en día de descanso obligatorio (0.25 = 25%).'),
    (N'Nomina.PrimaVacacional',        N'0.25',        N'decimal', N'Porcentaje de prima vacacional (0.25 = 25%).'),
    (N'Nomina.RedondeoMinutos',        N'Floor',       N'texto',   N'Redondeo de minutos: Floor / Round / Ceil.'),
    (N'Nomina.RedondeoCentavos',       N'Round',       N'texto',   N'Redondeo de centavos: Floor / Round / Ceil.'),
    (N'Nomina.ToleranciaRetardoDefault', N'10',        N'entero',  N'Tolerancia de retardo por defecto en minutos (cuando el horario no la define).'),
    (N'Nomina.JornadaMinutos',         N'480',         N'entero',  N'Jornada diaria en minutos usada para prorratear el descuento por retardo (480 = 8 horas).')
) AS v(Clave, Valor, Tipo, Descripcion)
WHERE NOT EXISTS (SELECT 1 FROM dbo.ConfiguracionSistema c WHERE c.Clave = v.Clave);
GO
