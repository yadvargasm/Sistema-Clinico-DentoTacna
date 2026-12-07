SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

USE master;
GO

IF DB_ID(N'DentoTacnaDB') IS NOT NULL
BEGIN
    ALTER DATABASE [DentoTacnaDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [DentoTacnaDB];
END
GO

CREATE DATABASE [DentoTacnaDB];
GO

USE [DentoTacnaDB];
GO

SET NOCOUNT ON;
GO

CREATE TABLE dbo.Rol (
    IdRol           TINYINT       NOT NULL CONSTRAINT PK_Rol PRIMARY KEY,
    Nombre          NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Rol_Nombre UNIQUE,
    Descripcion     NVARCHAR(200) NULL,
    Activo          BIT           NOT NULL CONSTRAINT DF_Rol_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.Especialidad (
    IdEspecialidad  TINYINT       NOT NULL CONSTRAINT PK_Especialidad PRIMARY KEY,
    Nombre          NVARCHAR(80)  NOT NULL CONSTRAINT UQ_Especialidad_Nombre UNIQUE,
    Activo          BIT           NOT NULL CONSTRAINT DF_Especialidad_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.EstadoCita (
    IdEstadoCita    TINYINT       NOT NULL CONSTRAINT PK_EstadoCita PRIMARY KEY,
    Nombre          NVARCHAR(30)  NOT NULL CONSTRAINT UQ_EstadoCita_Nombre UNIQUE,
    Orden           TINYINT       NOT NULL,
    OcupaHorario    BIT           NOT NULL CONSTRAINT DF_EstadoCita_OcupaHorario DEFAULT (1)
);
GO

CREATE TABLE dbo.EstadoPlan (
    IdEstadoPlan    TINYINT       NOT NULL CONSTRAINT PK_EstadoPlan PRIMARY KEY,
    Nombre          NVARCHAR(30)  NOT NULL CONSTRAINT UQ_EstadoPlan_Nombre UNIQUE,
    Orden           TINYINT       NOT NULL
);
GO

CREATE TABLE dbo.MetodoPago (
    IdMetodoPago      TINYINT      NOT NULL CONSTRAINT PK_MetodoPago PRIMARY KEY,
    Nombre            NVARCHAR(40) NOT NULL CONSTRAINT UQ_MetodoPago_Nombre UNIQUE,
    RequiereOperacion BIT          NOT NULL CONSTRAINT DF_MetodoPago_RequiereOperacion DEFAULT (1),
    Activo            BIT          NOT NULL CONSTRAINT DF_MetodoPago_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.TipoDocumento (
    IdTipoDocumento TINYINT       NOT NULL CONSTRAINT PK_TipoDocumento PRIMARY KEY,
    Codigo          VARCHAR(5)    NOT NULL CONSTRAINT UQ_TipoDocumento_Codigo UNIQUE,
    Nombre          NVARCHAR(40)  NOT NULL CONSTRAINT UQ_TipoDocumento_Nombre UNIQUE,
    LongitudMax     TINYINT       NOT NULL,
    Activo          BIT           NOT NULL CONSTRAINT DF_TipoDocumento_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.Programa (
    IdPrograma      TINYINT       NOT NULL CONSTRAINT PK_Programa PRIMARY KEY,
    Nombre          NVARCHAR(40)  NOT NULL CONSTRAINT UQ_Programa_Nombre UNIQUE,
    Activo          BIT           NOT NULL CONSTRAINT DF_Programa_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.PreguntaAnamnesis (
    IdPregunta      TINYINT       NOT NULL CONSTRAINT PK_PreguntaAnamnesis PRIMARY KEY,
    Orden           TINYINT       NOT NULL,
    Pregunta        NVARCHAR(100) NOT NULL CONSTRAINT UQ_PreguntaAnamnesis_Pregunta UNIQUE,
    TextoAlerta     NVARCHAR(60)  NOT NULL,
    RequiereDetalle BIT           NOT NULL CONSTRAINT DF_PreguntaAnamnesis_RequiereDetalle DEFAULT (0),
    TextoAyuda      NVARCHAR(60)  NULL,
    Activo          BIT           NOT NULL CONSTRAINT DF_PreguntaAnamnesis_Activo DEFAULT (1)
);
GO

CREATE TABLE dbo.EstadoPieza (
    IdEstadoPieza   TINYINT       NOT NULL CONSTRAINT PK_EstadoPieza PRIMARY KEY,
    Codigo          VARCHAR(20)   NOT NULL CONSTRAINT UQ_EstadoPieza_Codigo UNIQUE,
    Nombre          NVARCHAR(40)  NOT NULL CONSTRAINT UQ_EstadoPieza_Nombre UNIQUE,
    Orden           TINYINT       NOT NULL
);
GO

CREATE TABLE dbo.TipoArchivo (
    IdTipoArchivo   TINYINT       NOT NULL CONSTRAINT PK_TipoArchivo PRIMARY KEY,
    Nombre          NVARCHAR(40)  NOT NULL CONSTRAINT UQ_TipoArchivo_Nombre UNIQUE
);
GO

CREATE TABLE dbo.Usuario (
    IdUsuario       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Usuario PRIMARY KEY,
    IdRol           TINYINT       NOT NULL CONSTRAINT FK_Usuario_Rol REFERENCES dbo.Rol (IdRol),
    NombreUsuario   NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Usuario_NombreUsuario UNIQUE,
    NombreCompleto  NVARCHAR(120) NOT NULL,

    ClaveHash       VARBINARY(32) NOT NULL,
    Sal             VARBINARY(16) NOT NULL,
    IteracionesClave INT          NULL,
    CONSTRAINT CK_Usuario_IteracionesClave CHECK (IteracionesClave BETWEEN 600000 AND 2000000),
    IdOdontologo    INT           NULL,
    Activo          BIT           NOT NULL CONSTRAINT DF_Usuario_Activo DEFAULT (1),
    UltimoAcceso    DATETIME2(0)  NULL,
    FechaRegistro   DATETIME2(0)  NOT NULL CONSTRAINT DF_Usuario_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))
);
GO

CREATE TABLE dbo.Odontologo (
    IdOdontologo    INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Odontologo PRIMARY KEY,
    Codigo          AS ('OD-' + RIGHT('00' + CONVERT(VARCHAR(10), IdOdontologo), 2)) PERSISTED,
    Nombres         NVARCHAR(60)  NOT NULL,
    Apellidos       NVARCHAR(60)  NOT NULL,
    NumeroCOP       VARCHAR(10)   NOT NULL CONSTRAINT UQ_Odontologo_NumeroCOP UNIQUE,
    Telefono        VARCHAR(15)   NULL,
    Correo          NVARCHAR(100) NULL,
    IdEspecialidad  TINYINT       NOT NULL CONSTRAINT FK_Odontologo_Especialidad REFERENCES dbo.Especialidad (IdEspecialidad),
    Activo          BIT           NOT NULL CONSTRAINT DF_Odontologo_Activo DEFAULT (1),
    FechaRegistro   DATETIME2(0)  NOT NULL CONSTRAINT DF_Odontologo_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))
);
GO

ALTER TABLE dbo.Usuario
    ADD CONSTRAINT FK_Usuario_Odontologo FOREIGN KEY (IdOdontologo) REFERENCES dbo.Odontologo (IdOdontologo);
GO

CREATE TABLE dbo.Tratamiento (
    IdTratamiento   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tratamiento PRIMARY KEY,
    Codigo          AS ('TR-' + RIGHT('00' + CONVERT(VARCHAR(10), IdTratamiento), 2)) PERSISTED,
    Nombre          NVARCHAR(100) NOT NULL CONSTRAINT UQ_Tratamiento_Nombre UNIQUE,
    Descripcion     NVARCHAR(300) NULL,
    Precio          DECIMAL(10,2) NOT NULL CONSTRAINT CK_Tratamiento_Precio CHECK (Precio >= 0),
    DuracionMin     SMALLINT      NOT NULL CONSTRAINT DF_Tratamiento_DuracionMin DEFAULT (30)
                                           CONSTRAINT CK_Tratamiento_DuracionMin CHECK (DuracionMin > 0),
    Activo          BIT           NOT NULL CONSTRAINT DF_Tratamiento_Activo DEFAULT (1),
    FechaRegistro   DATETIME2(0)  NOT NULL CONSTRAINT DF_Tratamiento_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))
);
GO

CREATE TABLE dbo.Paciente (
    IdPaciente              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Paciente PRIMARY KEY,
    NumeroHistoria          AS ('HC-' + RIGHT('00000' + CONVERT(VARCHAR(10), IdPaciente), 5)) PERSISTED,
    IdTipoDocumento         TINYINT       NOT NULL CONSTRAINT FK_Paciente_TipoDocumento REFERENCES dbo.TipoDocumento (IdTipoDocumento)
                                                   CONSTRAINT DF_Paciente_IdTipoDocumento DEFAULT (1),
    NumeroDocumento         VARCHAR(12)   NOT NULL,
    FechaVerificacionReniec DATE          NULL,
    Nombres                 NVARCHAR(60)  NOT NULL,
    Apellidos               NVARCHAR(60)  NOT NULL,
    FechaNacimiento         DATE          NULL,
    Sexo                    CHAR(1)       NULL CONSTRAINT CK_Paciente_Sexo CHECK (Sexo IN ('F', 'M')),
    Telefono                VARCHAR(20)   NOT NULL,
    Correo                  NVARCHAR(100) NULL,
    Direccion               NVARCHAR(200) NULL,
    MotivoConsulta          NVARCHAR(300) NULL,
    IdPrograma              TINYINT       NOT NULL CONSTRAINT FK_Paciente_Programa REFERENCES dbo.Programa (IdPrograma)
                                                   CONSTRAINT DF_Paciente_IdPrograma DEFAULT (1),

    NombreResponsable       NVARCHAR(120) NULL,
    DNIResponsable          CHAR(8)       NULL CONSTRAINT CK_Paciente_DNIResponsable CHECK (DNIResponsable NOT LIKE '%[^0-9]%'),

    AnamnesisOtros          NVARCHAR(500) NULL,
    FechaAnamnesis          DATETIME2(0)  NULL,
    IdOdontologoAnamnesis   INT           NULL CONSTRAINT FK_Paciente_OdontologoAnamnesis REFERENCES dbo.Odontologo (IdOdontologo),
    Activo                  BIT           NOT NULL CONSTRAINT DF_Paciente_Activo DEFAULT (1),
    FechaRegistro           DATETIME2(0)  NOT NULL CONSTRAINT DF_Paciente_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro       INT           NULL CONSTRAINT FK_Paciente_Usuario REFERENCES dbo.Usuario (IdUsuario),
    CONSTRAINT UQ_Paciente_Documento UNIQUE (IdTipoDocumento, NumeroDocumento),

    CONSTRAINT CK_Paciente_DNI CHECK (IdTipoDocumento <> 1
                                      OR (LEN(NumeroDocumento) = 8 AND NumeroDocumento NOT LIKE '%[^0-9]%'))
);
GO

CREATE INDEX IX_Paciente_Apellidos ON dbo.Paciente (Apellidos, Nombres);
GO

CREATE TABLE dbo.PacienteAnamnesis (
    IdPaciente      INT           NOT NULL CONSTRAINT FK_PacienteAnamnesis_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdPregunta      TINYINT       NOT NULL CONSTRAINT FK_PacienteAnamnesis_Pregunta REFERENCES dbo.PreguntaAnamnesis (IdPregunta),
    Respuesta       BIT           NOT NULL,
    Detalle         NVARCHAR(200) NULL,
    CONSTRAINT PK_PacienteAnamnesis PRIMARY KEY (IdPaciente, IdPregunta)
);
GO

CREATE TABLE dbo.Odontograma (
    IdOdontograma       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Odontograma PRIMARY KEY,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_Odontograma_Paciente REFERENCES dbo.Paciente (IdPaciente),
    Tipo                CHAR(1)       NOT NULL CONSTRAINT CK_Odontograma_Tipo CHECK (Tipo IN ('I', 'F')),
    Fecha               DATE          NOT NULL CONSTRAINT DF_Odontograma_Fecha DEFAULT (CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))),
    IdOdontologo        INT           NULL CONSTRAINT FK_Odontograma_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    Observaciones       NVARCHAR(500) NULL,
    FechaRegistro       DATETIME2(0)  NOT NULL CONSTRAINT DF_Odontograma_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_Odontograma_Usuario REFERENCES dbo.Usuario (IdUsuario),
    CONSTRAINT UQ_Odontograma_PacienteTipo UNIQUE (IdPaciente, Tipo)
);
GO

CREATE TABLE dbo.OdontogramaPieza (
    IdOdontograma   INT           NOT NULL CONSTRAINT FK_OdontogramaPieza_Odontograma REFERENCES dbo.Odontograma (IdOdontograma),
    Pieza           TINYINT       NOT NULL,
    IdEstadoPieza   TINYINT       NOT NULL CONSTRAINT FK_OdontogramaPieza_EstadoPieza REFERENCES dbo.EstadoPieza (IdEstadoPieza),
    CONSTRAINT PK_OdontogramaPieza PRIMARY KEY (IdOdontograma, Pieza),
    CONSTRAINT CK_OdontogramaPieza_Pieza CHECK (
           (Pieza / 10 BETWEEN 1 AND 4 AND Pieza % 10 BETWEEN 1 AND 8)
        OR (Pieza / 10 BETWEEN 5 AND 8 AND Pieza % 10 BETWEEN 1 AND 5))
);
GO

CREATE TABLE dbo.PacienteArchivo (
    IdArchivo           INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PacienteArchivo PRIMARY KEY,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_PacienteArchivo_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdTipoArchivo       TINYINT       NOT NULL CONSTRAINT FK_PacienteArchivo_TipoArchivo REFERENCES dbo.TipoArchivo (IdTipoArchivo),
    Descripcion         NVARCHAR(150) NOT NULL,
    Fecha               DATE          NOT NULL CONSTRAINT DF_PacienteArchivo_Fecha DEFAULT (CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))),
    NombreArchivo       NVARCHAR(200) NOT NULL,
    TipoContenido       VARCHAR(50)   NOT NULL CONSTRAINT CK_PacienteArchivo_TipoContenido
                                               CHECK (TipoContenido IN ('image/jpeg', 'image/png', 'application/pdf')),
    Contenido           VARBINARY(MAX) NOT NULL,
    Activo              BIT           NOT NULL CONSTRAINT DF_PacienteArchivo_Activo DEFAULT (1),
    FechaRegistro       DATETIME2(0)  NOT NULL CONSTRAINT DF_PacienteArchivo_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_PacienteArchivo_Usuario REFERENCES dbo.Usuario (IdUsuario),
    CONSTRAINT CK_PacienteArchivo_Tamano CHECK (DATALENGTH(Contenido) <= 10485760)
);
GO

CREATE INDEX IX_PacienteArchivo_Paciente ON dbo.PacienteArchivo (IdPaciente, Fecha DESC);
GO

CREATE TABLE dbo.Cita (
    IdCita              INT IDENTITY(10000,1) NOT NULL CONSTRAINT PK_Cita PRIMARY KEY,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_Cita_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdOdontologo        INT           NOT NULL CONSTRAINT FK_Cita_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    IdTratamiento       INT           NOT NULL CONSTRAINT FK_Cita_Tratamiento REFERENCES dbo.Tratamiento (IdTratamiento),
    PiezaDental         VARCHAR(10)   NULL,
    Fecha               DATE          NOT NULL,
    Hora                TIME(0)       NOT NULL,
    IdEstadoCita        TINYINT       NOT NULL CONSTRAINT FK_Cita_EstadoCita REFERENCES dbo.EstadoCita (IdEstadoCita)
                                               CONSTRAINT DF_Cita_IdEstadoCita DEFAULT (1),
    Observaciones       NVARCHAR(500) NULL,

    RecordarDiaAntes    BIT           NOT NULL CONSTRAINT DF_Cita_RecordarDiaAntes DEFAULT (1),
    MostrarEnPanel      BIT           NOT NULL CONSTRAINT DF_Cita_MostrarEnPanel DEFAULT (1),
    FechaRecordatorio   DATETIME2(0)  NULL,
    RecordatorioEnviado AS (CONVERT(BIT, CASE WHEN FechaRecordatorio IS NULL THEN 0 ELSE 1 END)),
    FechaRegistro       DATETIME2(0)  NOT NULL CONSTRAINT DF_Cita_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    FechaModificacion   DATETIME2(0)  NULL,
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_Cita_Usuario REFERENCES dbo.Usuario (IdUsuario)
);
GO

CREATE INDEX IX_Cita_Fecha ON dbo.Cita (Fecha, Hora) INCLUDE (IdPaciente, IdOdontologo, IdEstadoCita);
CREATE INDEX IX_Cita_Odontologo ON dbo.Cita (IdOdontologo, Fecha, Hora);
CREATE INDEX IX_Cita_Paciente ON dbo.Cita (IdPaciente, Fecha);
GO

CREATE TABLE dbo.Atencion (
    IdAtencion          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Atencion PRIMARY KEY,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_Atencion_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdOdontologo        INT           NOT NULL CONSTRAINT FK_Atencion_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    IdCita              INT           NULL CONSTRAINT FK_Atencion_Cita REFERENCES dbo.Cita (IdCita),
    Fecha               DATE          NOT NULL CONSTRAINT DF_Atencion_Fecha DEFAULT (CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))),
    PiezaDental         VARCHAR(10)   NULL,
    Motivo              NVARCHAR(200) NOT NULL,
    Diagnostico         NVARCHAR(300) NOT NULL,
    Procedimiento       NVARCHAR(1000) NULL,
    FechaRegistro       DATETIME2(0)  NOT NULL CONSTRAINT DF_Atencion_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_Atencion_Usuario REFERENCES dbo.Usuario (IdUsuario)
);
GO

CREATE INDEX IX_Atencion_Paciente ON dbo.Atencion (IdPaciente, Fecha DESC);
CREATE INDEX IX_Atencion_Fecha ON dbo.Atencion (Fecha);
GO

CREATE TABLE dbo.PlanTratamiento (
    IdPlan              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlanTratamiento PRIMARY KEY,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_PlanTratamiento_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdOdontologo        INT           NULL CONSTRAINT FK_PlanTratamiento_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    FechaCreacion       DATE          NOT NULL CONSTRAINT DF_PlanTratamiento_FechaCreacion DEFAULT (CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))),
    Observaciones       NVARCHAR(500) NULL,
    Activo              BIT           NOT NULL CONSTRAINT DF_PlanTratamiento_Activo DEFAULT (1),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_PlanTratamiento_Usuario REFERENCES dbo.Usuario (IdUsuario)
);
GO

CREATE INDEX IX_PlanTratamiento_Paciente ON dbo.PlanTratamiento (IdPaciente);
GO

CREATE TABLE dbo.PlanTratamientoDetalle (
    IdPlanDetalle       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PlanTratamientoDetalle PRIMARY KEY,
    IdPlan              INT           NOT NULL CONSTRAINT FK_PlanDetalle_Plan REFERENCES dbo.PlanTratamiento (IdPlan),
    IdTratamiento       INT           NOT NULL CONSTRAINT FK_PlanDetalle_Tratamiento REFERENCES dbo.Tratamiento (IdTratamiento),
    IdOdontologo        INT           NULL CONSTRAINT FK_PlanDetalle_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    Fecha               DATE          NULL,
    PiezaDental         VARCHAR(10)   NULL,
    Precio              DECIMAL(10,2) NOT NULL CONSTRAINT CK_PlanDetalle_Precio CHECK (Precio > 0),
    FirmaPaciente       BIT           NOT NULL CONSTRAINT DF_PlanDetalle_FirmaPaciente DEFAULT (0),
    IdEstadoPlan        TINYINT       NOT NULL CONSTRAINT FK_PlanDetalle_EstadoPlan REFERENCES dbo.EstadoPlan (IdEstadoPlan)
                                               CONSTRAINT DF_PlanDetalle_IdEstadoPlan DEFAULT (1),
    FechaRegistro       DATETIME2(0)  NOT NULL CONSTRAINT DF_PlanDetalle_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_PlanDetalle_Usuario REFERENCES dbo.Usuario (IdUsuario)
);
GO

CREATE INDEX IX_PlanDetalle_Plan ON dbo.PlanTratamientoDetalle (IdPlan);
GO

CREATE TABLE dbo.Consentimiento (
    IdConsentimiento            INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Consentimiento PRIMARY KEY,
    IdPaciente                  INT            NOT NULL CONSTRAINT FK_Consentimiento_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdOdontologo                INT            NOT NULL CONSTRAINT FK_Consentimiento_Odontologo REFERENCES dbo.Odontologo (IdOdontologo),
    IdPlan                      INT            NULL CONSTRAINT FK_Consentimiento_Plan REFERENCES dbo.PlanTratamiento (IdPlan),
    Diagnostico                 NVARCHAR(300)  NULL,
    Procedimiento               NVARCHAR(500)  NOT NULL,
    Riesgos                     NVARCHAR(500)  NULL,
    Alternativas                NVARCHAR(300)  NULL,
    ConsecuenciasNoTratamiento  NVARCHAR(300)  NULL,

    ExplicacionClara            BIT            NOT NULL CONSTRAINT DF_Consentimiento_ExplicacionClara  DEFAULT (0),
    AutorizaRegistros           BIT            NOT NULL CONSTRAINT DF_Consentimiento_AutorizaRegistros DEFAULT (0),
    AceptaPresupuesto           BIT            NOT NULL CONSTRAINT DF_Consentimiento_AceptaPresupuesto DEFAULT (0),
    Firmado                     BIT            NOT NULL CONSTRAINT DF_Consentimiento_Firmado           DEFAULT (0),
    Lugar                       NVARCHAR(100)  NOT NULL CONSTRAINT DF_Consentimiento_Lugar DEFAULT (N'Tacna'),
    Fecha                       DATE           NOT NULL CONSTRAINT DF_Consentimiento_Fecha DEFAULT (CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))),
    FechaRegistro               DATETIME2(0)   NOT NULL CONSTRAINT DF_Consentimiento_FechaRegistro DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    IdUsuarioRegistro           INT            NULL CONSTRAINT FK_Consentimiento_Usuario REFERENCES dbo.Usuario (IdUsuario)
);
GO

CREATE INDEX IX_Consentimiento_Paciente ON dbo.Consentimiento (IdPaciente, Fecha DESC);
GO

CREATE TABLE dbo.Pago (
    IdPago              INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Pago PRIMARY KEY,
    NumeroRecibo        AS ('R-' + RIGHT('000000' + CONVERT(VARCHAR(10), IdPago), 6)) PERSISTED,
    IdPaciente          INT           NOT NULL CONSTRAINT FK_Pago_Paciente REFERENCES dbo.Paciente (IdPaciente),
    IdMetodoPago        TINYINT       NOT NULL CONSTRAINT FK_Pago_MetodoPago REFERENCES dbo.MetodoPago (IdMetodoPago),
    TipoPago            CHAR(1)       NOT NULL CONSTRAINT CK_Pago_TipoPago CHECK (TipoPago IN ('T', 'C')),
    NumeroOperacion     VARCHAR(30)   NULL,
    FechaHora           DATETIME2(0)  NOT NULL CONSTRAINT DF_Pago_FechaHora DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    Total               DECIMAL(10,2) NOT NULL CONSTRAINT CK_Pago_Total CHECK (Total > 0),
    MontoRecibido       DECIMAL(10,2) NOT NULL,
    Vuelto              AS (MontoRecibido - Total) PERSISTED,
    Anulado             BIT           NOT NULL CONSTRAINT DF_Pago_Anulado DEFAULT (0),
    IdUsuarioRegistro   INT           NULL CONSTRAINT FK_Pago_Usuario REFERENCES dbo.Usuario (IdUsuario),
    ReferenciaPasarela  VARCHAR(64)   NULL,
    CONSTRAINT CK_Pago_MontoRecibido CHECK (MontoRecibido >= Total),

    CONSTRAINT CK_Pago_Vuelto     CHECK (IdMetodoPago = 1 OR MontoRecibido = Total),
    CONSTRAINT CK_Pago_Operacion  CHECK (IdMetodoPago = 1 OR NumeroOperacion IS NOT NULL)
);
GO

CREATE UNIQUE INDEX UQ_Pago_NumeroRecibo ON dbo.Pago (NumeroRecibo);
CREATE INDEX IX_Pago_FechaHora ON dbo.Pago (FechaHora) INCLUDE (Total, Anulado);
CREATE INDEX IX_Pago_Paciente ON dbo.Pago (IdPaciente);

CREATE UNIQUE INDEX UQ_Pago_ReferenciaPasarela ON dbo.Pago (ReferenciaPasarela)
    WHERE ReferenciaPasarela IS NOT NULL;
GO

CREATE TABLE dbo.PagoDetalle (
    IdPago              INT           NOT NULL CONSTRAINT FK_PagoDetalle_Pago REFERENCES dbo.Pago (IdPago),
    IdPlanDetalle       INT           NOT NULL CONSTRAINT FK_PagoDetalle_PlanDetalle REFERENCES dbo.PlanTratamientoDetalle (IdPlanDetalle),
    Monto               DECIMAL(10,2) NOT NULL CONSTRAINT CK_PagoDetalle_Monto CHECK (Monto > 0),
    CONSTRAINT PK_PagoDetalle PRIMARY KEY (IdPago, IdPlanDetalle)
);
GO

CREATE INDEX IX_PagoDetalle_PlanDetalle ON dbo.PagoDetalle (IdPlanDetalle) INCLUDE (Monto);
GO

CREATE TABLE dbo.ConsultaAsistente (
    IdConsulta          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ConsultaAsistente PRIMARY KEY,
    IdUsuario           INT           NOT NULL CONSTRAINT FK_ConsultaAsistente_Usuario REFERENCES dbo.Usuario (IdUsuario),
    Pregunta            NVARCHAR(1000) NOT NULL,
    Respuesta           NVARCHAR(MAX) NULL,
    FechaHora           DATETIME2(0)  NOT NULL CONSTRAINT DF_ConsultaAsistente_FechaHora DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'))
);
GO

CREATE INDEX IX_ConsultaAsistente_Usuario ON dbo.ConsultaAsistente (IdUsuario, FechaHora DESC);
GO

CREATE VIEW dbo.vw_AlertasPaciente
AS
SELECT  p.IdPaciente,
        p.NumeroHistoria,
        p.Nombres + N' ' + p.Apellidos AS Paciente,
        STUFF((SELECT N' · ' + q.TextoAlerta + ISNULL(N' (' + a.Detalle + N')', N'')
               FROM   dbo.PacienteAnamnesis a
               JOIN   dbo.PreguntaAnamnesis q ON q.IdPregunta = a.IdPregunta
               WHERE  a.IdPaciente = p.IdPaciente AND a.Respuesta = 1
               ORDER BY q.Orden
               FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 3, N'') AS Alertas
FROM    dbo.Paciente p
WHERE   EXISTS (SELECT 1 FROM dbo.PacienteAnamnesis a
                WHERE a.IdPaciente = p.IdPaciente AND a.Respuesta = 1);
GO

CREATE VIEW dbo.vw_Citas
AS
SELECT  c.IdCita,
        c.Fecha,
        c.Hora,
        p.IdPaciente,
        p.NumeroHistoria,
        p.Nombres + N' ' + p.Apellidos       AS Paciente,
        p.NumeroDocumento,
        p.Telefono,
        pr.Nombre                             AS Programa,
        t.IdTratamiento,
        t.Nombre + ISNULL(N' pieza ' + c.PiezaDental, N'') AS Tratamiento,
        t.DuracionMin,
        o.IdOdontologo,
        o.Nombres + N' ' + o.Apellidos       AS Odontologo,
        e.IdEstadoCita,
        e.Nombre                              AS Estado,
        c.Observaciones,
        c.RecordarDiaAntes,
        c.MostrarEnPanel,
        c.FechaRecordatorio,
        CASE WHEN c.RecordarDiaAntes = 0     THEN N'No aplica'
             WHEN c.FechaRecordatorio IS NULL THEN N'Pendiente'
             ELSE N'Enviado' END              AS Recordatorio
FROM    dbo.Cita c
JOIN    dbo.Paciente    p  ON p.IdPaciente    = c.IdPaciente
JOIN    dbo.Programa    pr ON pr.IdPrograma   = p.IdPrograma
JOIN    dbo.Odontologo  o  ON o.IdOdontologo  = c.IdOdontologo
JOIN    dbo.Tratamiento t  ON t.IdTratamiento = c.IdTratamiento
JOIN    dbo.EstadoCita  e  ON e.IdEstadoCita  = c.IdEstadoCita;
GO

CREATE VIEW dbo.vw_PlanSaldo
AS
SELECT  d.IdPlanDetalle,
        d.IdPlan,
        pl.IdPaciente,
        p.NumeroHistoria,
        p.Nombres + N' ' + p.Apellidos            AS Paciente,
        d.Fecha,
        o.Nombres + N' ' + o.Apellidos            AS Odontologo,
        t.Nombre                                   AS Tratamiento,
        d.PiezaDental,
        d.Precio                                   AS Total,
        ISNULL(pg.Pagado, 0)                       AS ACuenta,
        d.Precio - ISNULL(pg.Pagado, 0)            AS Saldo,
        d.FirmaPaciente,
        ep.Nombre                                  AS Estado
FROM    dbo.PlanTratamientoDetalle d
JOIN    dbo.PlanTratamiento pl ON pl.IdPlan        = d.IdPlan
JOIN    dbo.Paciente        p  ON p.IdPaciente     = pl.IdPaciente
JOIN    dbo.Tratamiento     t  ON t.IdTratamiento  = d.IdTratamiento
JOIN    dbo.EstadoPlan      ep ON ep.IdEstadoPlan  = d.IdEstadoPlan
LEFT JOIN dbo.Odontologo    o  ON o.IdOdontologo   = d.IdOdontologo
OUTER APPLY (
        SELECT SUM(x.Monto) AS Pagado
        FROM   dbo.PagoDetalle x
        JOIN   dbo.Pago pa ON pa.IdPago = x.IdPago
        WHERE  x.IdPlanDetalle = d.IdPlanDetalle AND pa.Anulado = 0
) pg
WHERE   pl.Activo = 1
  AND   d.IdEstadoPlan <> 4;
GO

CREATE VIEW dbo.vw_SaldoPaciente
AS
SELECT  IdPaciente,
        NumeroHistoria,
        Paciente,
        SUM(Total)   AS Total,
        SUM(ACuenta) AS TotalPagado,
        SUM(Saldo)   AS Saldo
FROM    dbo.vw_PlanSaldo
GROUP BY IdPaciente, NumeroHistoria, Paciente
HAVING  SUM(Saldo) > 0;
GO

CREATE VIEW dbo.vw_Pagos
AS
SELECT  pa.IdPago,
        pa.NumeroRecibo,
        pa.FechaHora,
        CONVERT(DATE, pa.FechaHora)          AS Fecha,
        CONVERT(TIME(0), pa.FechaHora)       AS Hora,
        p.IdPaciente,
        p.NumeroHistoria,
        p.Nombres + N' ' + p.Apellidos       AS Paciente,
        STUFF((SELECT N', ' + t.Nombre + ISNULL(N' ' + d.PiezaDental, N'')
               FROM   dbo.PagoDetalle x
               JOIN   dbo.PlanTratamientoDetalle d ON d.IdPlanDetalle = x.IdPlanDetalle
               JOIN   dbo.Tratamiento t ON t.IdTratamiento = d.IdTratamiento
               WHERE  x.IdPago = pa.IdPago
               FOR XML PATH(''), TYPE).value('.', 'NVARCHAR(MAX)'), 1, 2, N'') AS Concepto,
        CASE pa.TipoPago WHEN 'T' THEN N'Total' ELSE N'A cuenta' END AS Tipo,
        m.Nombre                              AS Metodo,
        pa.NumeroOperacion,
        pa.Total                              AS Importe,
        pa.MontoRecibido,
        pa.Vuelto
FROM    dbo.Pago pa
JOIN    dbo.Paciente   p ON p.IdPaciente   = pa.IdPaciente
JOIN    dbo.MetodoPago m ON m.IdMetodoPago = pa.IdMetodoPago
WHERE   pa.Anulado = 0;
GO

CREATE VIEW dbo.vw_Atenciones
AS
SELECT  a.IdAtencion,
        a.Fecha,
        p.IdPaciente,
        p.NumeroHistoria,
        p.Nombres + N' ' + p.Apellidos       AS Paciente,
        o.Nombres + N' ' + o.Apellidos       AS Odontologo,
        a.PiezaDental,
        a.Motivo,
        a.Diagnostico,
        a.Procedimiento,
        a.IdCita
FROM    dbo.Atencion a
JOIN    dbo.Paciente   p ON p.IdPaciente   = a.IdPaciente
JOIN    dbo.Odontologo o ON o.IdOdontologo = a.IdOdontologo;
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarEspecialidades
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdEspecialidad, Nombre
    FROM   dbo.Especialidad
    WHERE  Activo = 1
    ORDER BY Nombre;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarOdontologos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  o.IdOdontologo, o.Codigo, o.Nombres, o.Apellidos, o.NumeroCOP,
            o.Telefono, o.Correo, o.IdEspecialidad, e.Nombre AS Especialidad, o.Activo
    FROM    dbo.Odontologo o
    JOIN    dbo.Especialidad e ON e.IdEspecialidad = o.IdEspecialidad
    ORDER BY o.IdOdontologo;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ExisteNumeroCOP
    @NumeroCOP     VARCHAR(10),
    @IdOdontologo  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Odontologo
                             WHERE NumeroCOP = @NumeroCOP
                               AND (@IdOdontologo IS NULL OR IdOdontologo <> @IdOdontologo))
                THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarOdontologo
    @Nombres         NVARCHAR(60),
    @Apellidos       NVARCHAR(60),
    @NumeroCOP       VARCHAR(10),
    @Telefono        VARCHAR(15)   = NULL,
    @Correo          NVARCHAR(100) = NULL,
    @IdEspecialidad  TINYINT,
    @Activo          BIT = 1,
    @IdOdontologo    INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Odontologo (Nombres, Apellidos, NumeroCOP, Telefono, Correo, IdEspecialidad, Activo)
    VALUES (@Nombres, @Apellidos, @NumeroCOP, @Telefono, @Correo, @IdEspecialidad, @Activo);
    SET @IdOdontologo = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ActualizarOdontologo
    @IdOdontologo    INT,
    @Nombres         NVARCHAR(60),
    @Apellidos       NVARCHAR(60),
    @NumeroCOP       VARCHAR(10),
    @Telefono        VARCHAR(15)   = NULL,
    @Correo          NVARCHAR(100) = NULL,
    @IdEspecialidad  TINYINT,
    @Activo          BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Odontologo
    SET    Nombres = @Nombres, Apellidos = @Apellidos, NumeroCOP = @NumeroCOP,
           Telefono = @Telefono, Correo = @Correo, IdEspecialidad = @IdEspecialidad, Activo = @Activo
    WHERE  IdOdontologo = @IdOdontologo;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_DesactivarOdontologo
    @IdOdontologo INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Odontologo SET Activo = 0 WHERE IdOdontologo = @IdOdontologo;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarTratamientos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdTratamiento, Codigo, Nombre, Descripcion, Precio, DuracionMin, Activo
    FROM    dbo.Tratamiento
    WHERE   Activo = 1
    ORDER BY IdTratamiento;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ExisteNombreTratamiento
    @Nombre         NVARCHAR(100),
    @IdTratamiento  INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.Tratamiento
                             WHERE Nombre = @Nombre
                               AND (@IdTratamiento IS NULL OR IdTratamiento <> @IdTratamiento))
                THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarTratamiento
    @Nombre         NVARCHAR(100),
    @Descripcion    NVARCHAR(300) = NULL,
    @Precio         DECIMAL(10,2),
    @DuracionMin    SMALLINT,
    @IdTratamiento  INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Tratamiento (Nombre, Descripcion, Precio, DuracionMin)
    VALUES (@Nombre, @Descripcion, @Precio, @DuracionMin);
    SET @IdTratamiento = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ActualizarTratamiento
    @IdTratamiento  INT,
    @Nombre         NVARCHAR(100),
    @Descripcion    NVARCHAR(300) = NULL,
    @Precio         DECIMAL(10,2),
    @DuracionMin    SMALLINT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tratamiento
    SET    Nombre = @Nombre, Descripcion = @Descripcion, Precio = @Precio, DuracionMin = @DuracionMin
    WHERE  IdTratamiento = @IdTratamiento;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_DesactivarTratamiento
    @IdTratamiento INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Tratamiento SET Activo = 0 WHERE IdTratamiento = @IdTratamiento;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER FUNCTION dbo.fn_CrucesCita
(
    @IdCita         INT,
    @IdPaciente     INT,
    @IdOdontologo   INT,
    @IdTratamiento  INT,
    @Fecha          DATE,
    @Hora           TIME(0)
)
RETURNS TABLE
AS
RETURN
    SELECT  c.IdCita,
            c.Hora,
            DATEADD(MINUTE, t.DuracionMin, c.Hora)                   AS HoraFin,
            CASE WHEN c.IdOdontologo = @IdOdontologo THEN 'O' ELSE 'P' END AS Tipo,
            p.Nombres + N' ' + p.Apellidos                           AS Paciente,
            o.Nombres + N' ' + o.Apellidos                           AS Odontologo
    FROM    dbo.Cita c
    JOIN    dbo.EstadoCita  e ON e.IdEstadoCita  = c.IdEstadoCita
    JOIN    dbo.Tratamiento t ON t.IdTratamiento = c.IdTratamiento
    JOIN    dbo.Paciente    p ON p.IdPaciente    = c.IdPaciente
    JOIN    dbo.Odontologo  o ON o.IdOdontologo  = c.IdOdontologo
    CROSS APPLY (SELECT DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), @Hora) AS Inicio,
                        DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), @Hora)
                        + (SELECT DuracionMin FROM dbo.Tratamiento WHERE IdTratamiento = @IdTratamiento) AS Fin) n
    WHERE   c.Fecha = @Fecha
      AND   e.OcupaHorario = 1
      AND   (@IdCita IS NULL OR c.IdCita <> @IdCita)
      AND   (c.IdOdontologo = @IdOdontologo OR c.IdPaciente = @IdPaciente)
      AND   DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), c.Hora) < n.Fin
      AND   n.Inicio < DATEDIFF(MINUTE, CAST('00:00' AS TIME(0)), c.Hora) + t.DuracionMin;
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarCitas
    @Fecha         DATE    = NULL,
    @IdOdontologo  INT     = NULL,
    @IdEstadoCita  TINYINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  v.IdCita, v.Fecha, v.Hora, v.IdPaciente, v.NumeroHistoria, v.Paciente, v.Telefono,
            v.IdTratamiento, v.Tratamiento, c.PiezaDental, v.DuracionMin,
            v.IdOdontologo, v.Odontologo, v.IdEstadoCita, v.Estado, v.Observaciones,
            v.RecordarDiaAntes, v.MostrarEnPanel, v.Recordatorio
    FROM    dbo.vw_Citas v
    JOIN    dbo.Cita c ON c.IdCita = v.IdCita
    WHERE   (@Fecha        IS NULL OR v.Fecha        = @Fecha)
      AND   (@IdOdontologo IS NULL OR v.IdOdontologo = @IdOdontologo)
      AND   (@IdEstadoCita IS NULL OR v.IdEstadoCita = @IdEstadoCita)
    ORDER BY v.Fecha, v.Hora, v.Odontologo;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarEstadosCita
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdEstadoCita, Nombre, OcupaHorario FROM dbo.EstadoCita ORDER BY Orden;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarPacientesActivos
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPaciente, NumeroHistoria, Nombres, Apellidos, NumeroDocumento, Telefono
    FROM    dbo.Paciente
    WHERE   Activo = 1
    ORDER BY Apellidos, Nombres;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_BuscarCruceCita
    @IdCita         INT = NULL,
    @IdPaciente     INT,
    @IdOdontologo   INT,
    @IdTratamiento  INT,
    @Fecha          DATE,
    @Hora           TIME(0)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) IdCita, Hora, HoraFin, Tipo, Paciente, Odontologo
    FROM   dbo.fn_CrucesCita(@IdCita, @IdPaciente, @IdOdontologo, @IdTratamiento, @Fecha, @Hora)
    ORDER BY CASE Tipo WHEN 'O' THEN 0 ELSE 1 END, Hora;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarCita
    @IdPaciente         INT,
    @IdOdontologo       INT,
    @IdTratamiento      INT,
    @PiezaDental        VARCHAR(10)   = NULL,
    @Fecha              DATE,
    @Hora               TIME(0),
    @IdEstadoCita       TINYINT       = 1,
    @Observaciones      NVARCHAR(500) = NULL,
    @RecordarDiaAntes   BIT           = 1,
    @MostrarEnPanel     BIT           = 1,
    @IdUsuarioRegistro  INT           = NULL,
    @IdCita             INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

        EXEC sp_getapplock @Resource = 'DentoTacna_Agenda', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        IF EXISTS (SELECT 1 FROM dbo.EstadoCita WHERE IdEstadoCita = @IdEstadoCita AND OcupaHorario = 1)
           AND EXISTS (SELECT 1 FROM dbo.fn_CrucesCita(NULL, @IdPaciente, @IdOdontologo, @IdTratamiento, @Fecha, @Hora))
            THROW 50001, N'El horario se cruza con otra cita del odontólogo o del paciente.', 1;

        INSERT INTO dbo.Cita (IdPaciente, IdOdontologo, IdTratamiento, PiezaDental, Fecha, Hora, IdEstadoCita,
                              Observaciones, RecordarDiaAntes, MostrarEnPanel, IdUsuarioRegistro)
        VALUES (@IdPaciente, @IdOdontologo, @IdTratamiento, @PiezaDental, @Fecha, @Hora, @IdEstadoCita,
                @Observaciones, @RecordarDiaAntes, @MostrarEnPanel, @IdUsuarioRegistro);
        SET @IdCita = SCOPE_IDENTITY();
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ActualizarCita
    @IdCita             INT,
    @IdPaciente         INT,
    @IdOdontologo       INT,
    @IdTratamiento      INT,
    @PiezaDental        VARCHAR(10)   = NULL,
    @Fecha              DATE,
    @Hora               TIME(0),
    @IdEstadoCita       TINYINT,
    @Observaciones      NVARCHAR(500) = NULL,
    @RecordarDiaAntes   BIT,
    @MostrarEnPanel     BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
        EXEC sp_getapplock @Resource = 'DentoTacna_Agenda', @LockMode = 'Exclusive', @LockOwner = 'Transaction';

        IF NOT EXISTS (SELECT 1 FROM dbo.Cita WHERE IdCita = @IdCita)
            THROW 50003, N'La cita ya no existe.', 1;

        IF EXISTS (SELECT 1 FROM dbo.Cita
                   WHERE IdCita = @IdCita AND IdEstadoCita = 5
                     AND (Fecha <> @Fecha OR Hora <> @Hora))
            THROW 50002, N'Una cita atendida no se puede reprogramar.', 1;

        IF EXISTS (SELECT 1 FROM dbo.Cita
                   WHERE IdCita = @IdCita AND IdEstadoCita = 5
                     AND (@IdEstadoCita <> 5 OR IdPaciente <> @IdPaciente
                          OR IdOdontologo <> @IdOdontologo OR IdTratamiento <> @IdTratamiento))
            THROW 50002, N'Una cita atendida no puede cambiar de estado, paciente, odontólogo ni tratamiento.', 1;

        IF @IdEstadoCita = 5 AND EXISTS (SELECT 1 FROM dbo.Cita WHERE IdCita = @IdCita AND IdEstadoCita <> 5)
            THROW 50002, N'Para marcar la cita como Atendida registre la atención.', 1;

        IF EXISTS (SELECT 1 FROM dbo.EstadoCita WHERE IdEstadoCita = @IdEstadoCita AND OcupaHorario = 1)
           AND EXISTS (SELECT 1 FROM dbo.fn_CrucesCita(@IdCita, @IdPaciente, @IdOdontologo, @IdTratamiento, @Fecha, @Hora))
            THROW 50001, N'El horario se cruza con otra cita del odontólogo o del paciente.', 1;

        UPDATE dbo.Cita
        SET    FechaRecordatorio = CASE WHEN Fecha <> @Fecha OR Hora <> @Hora THEN NULL ELSE FechaRecordatorio END,
               IdPaciente = @IdPaciente, IdOdontologo = @IdOdontologo, IdTratamiento = @IdTratamiento,
               PiezaDental = @PiezaDental, Fecha = @Fecha, Hora = @Hora, IdEstadoCita = @IdEstadoCita,
               Observaciones = @Observaciones, RecordarDiaAntes = @RecordarDiaAntes, MostrarEnPanel = @MostrarEnPanel,
               FechaModificacion = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')
        WHERE  IdCita = @IdCita;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_CancelarCita
    @IdCita INT
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Cita
    SET    IdEstadoCita = 6, FechaModificacion = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')
    WHERE  IdCita = @IdCita AND IdEstadoCita NOT IN (5, 6);

    IF @@ROWCOUNT = 0
    BEGIN
        DECLARE @Estado TINYINT = (SELECT IdEstadoCita FROM dbo.Cita WHERE IdCita = @IdCita);
        IF @Estado IS NULL
            THROW 50003, N'La cita ya no existe.', 1;
        IF @Estado = 5
            THROW 50002, N'Una cita atendida no se puede cancelar.', 1;
        THROW 50002, N'La cita ya está cancelada.', 1;
    END
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarTiposDocumento
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdTipoDocumento, Codigo, Nombre, LongitudMax
    FROM   dbo.TipoDocumento
    WHERE  Activo = 1
    ORDER BY IdTipoDocumento;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarProgramas
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdPrograma, Nombre FROM dbo.Programa WHERE Activo = 1 ORDER BY IdPrograma;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_BuscarPacientes
    @Texto       NVARCHAR(100) = NULL,
    @IdPrograma  TINYINT       = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET @Texto = NULLIF(LTRIM(RTRIM(@Texto)), N'');
    DECLARE @Patron NVARCHAR(102) = N'%' + @Texto + N'%';

    SELECT  p.IdPaciente, p.NumeroHistoria, p.Nombres, p.Apellidos, p.NumeroDocumento,
            p.Telefono, p.IdPrograma, pr.Nombre AS Programa
    FROM    dbo.Paciente p
    JOIN    dbo.Programa pr ON pr.IdPrograma = p.IdPrograma
    WHERE   p.Activo = 1
      AND   (@IdPrograma IS NULL OR p.IdPrograma = @IdPrograma)
      AND   (@Texto IS NULL
             OR p.NumeroHistoria  LIKE @Patron
             OR p.NumeroDocumento LIKE @Patron
             OR p.Nombres + N' ' + p.Apellidos LIKE @Patron
             OR p.Apellidos + N' ' + p.Nombres LIKE @Patron
             OR p.Apellidos + N', ' + p.Nombres LIKE @Patron)
    ORDER BY p.Apellidos, p.Nombres;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ObtenerPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  p.IdPaciente, p.NumeroHistoria, p.IdTipoDocumento, p.NumeroDocumento, p.FechaVerificacionReniec,
            p.Nombres, p.Apellidos, p.FechaNacimiento, p.Sexo, p.Telefono, p.Correo, p.Direccion,
            p.MotivoConsulta, p.IdPrograma, pr.Nombre AS Programa, p.NombreResponsable, p.DNIResponsable,
            p.AnamnesisOtros, p.FechaAnamnesis,
            o.Nombres + N' ' + o.Apellidos AS OdontologoAnamnesis
    FROM    dbo.Paciente p
    JOIN    dbo.Programa pr ON pr.IdPrograma = p.IdPrograma
    LEFT JOIN dbo.Odontologo o ON o.IdOdontologo = p.IdOdontologoAnamnesis
    WHERE   p.IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_BuscarDocumentoPaciente
    @IdTipoDocumento  TINYINT,
    @NumeroDocumento  VARCHAR(12),
    @IdPaciente       INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPaciente, NumeroHistoria, Nombres + N' ' + Apellidos AS Paciente, Activo
    FROM    dbo.Paciente
    WHERE   IdTipoDocumento = @IdTipoDocumento
      AND   NumeroDocumento = @NumeroDocumento
      AND   (@IdPaciente IS NULL OR IdPaciente <> @IdPaciente);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarPaciente
    @IdTipoDocumento       TINYINT,
    @NumeroDocumento       VARCHAR(12),
    @Nombres               NVARCHAR(60),
    @Apellidos             NVARCHAR(60),
    @FechaNacimiento       DATE = NULL,
    @Sexo                  CHAR(1) = NULL,
    @Telefono              VARCHAR(20),
    @Correo                NVARCHAR(100) = NULL,
    @Direccion             NVARCHAR(200) = NULL,
    @MotivoConsulta        NVARCHAR(300) = NULL,
    @IdPrograma            TINYINT,
    @NombreResponsable     NVARCHAR(120) = NULL,
    @DNIResponsable        CHAR(8) = NULL,
    @IdUsuarioRegistro     INT = NULL,
    @IdPaciente            INT OUTPUT,
    @NumeroHistoria        VARCHAR(10) OUTPUT,
    @FechaVerificacionReniec DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Paciente (
        IdTipoDocumento, NumeroDocumento,
        Nombres, Apellidos, FechaNacimiento, Sexo,
        Telefono, Correo, Direccion, MotivoConsulta,
        IdPrograma, NombreResponsable, DNIResponsable,
        IdUsuarioRegistro, FechaVerificacionReniec
    )
    VALUES (
        @IdTipoDocumento, @NumeroDocumento,
        @Nombres, @Apellidos, @FechaNacimiento, @Sexo,
        @Telefono, @Correo, @Direccion, @MotivoConsulta,
        @IdPrograma, @NombreResponsable, @DNIResponsable,
        @IdUsuarioRegistro, @FechaVerificacionReniec
    );

    SET @IdPaciente = SCOPE_IDENTITY();

    SELECT @NumeroHistoria = NumeroHistoria
    FROM dbo.Paciente
    WHERE IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ActualizarPaciente
    @IdPaciente            INT,
    @IdTipoDocumento       TINYINT,
    @NumeroDocumento       VARCHAR(12),
    @Nombres               NVARCHAR(60),
    @Apellidos             NVARCHAR(60),
    @FechaNacimiento       DATE = NULL,
    @Sexo                  CHAR(1) = NULL,
    @Telefono              VARCHAR(20),
    @Correo                NVARCHAR(100) = NULL,
    @Direccion             NVARCHAR(200) = NULL,
    @MotivoConsulta        NVARCHAR(300) = NULL,
    @IdPrograma            TINYINT,
    @NombreResponsable     NVARCHAR(120) = NULL,
    @DNIResponsable        CHAR(8) = NULL,
    @FechaVerificacionReniec DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Paciente
    SET
        FechaVerificacionReniec = @FechaVerificacionReniec,
        IdTipoDocumento = @IdTipoDocumento,
        NumeroDocumento = @NumeroDocumento,
        Nombres = @Nombres,
        Apellidos = @Apellidos,
        FechaNacimiento = @FechaNacimiento,
        Sexo = @Sexo,
        Telefono = @Telefono,
        Correo = @Correo,
        Direccion = @Direccion,
        MotivoConsulta = @MotivoConsulta,
        IdPrograma = @IdPrograma,
        NombreResponsable = @NombreResponsable,
        DNIResponsable = @DNIResponsable
    WHERE IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_DesactivarPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Paciente SET Activo = 0 WHERE IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarPreguntasAnamnesis
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdPregunta, Pregunta, TextoAlerta, RequiereDetalle, TextoAyuda
    FROM   dbo.PreguntaAnamnesis
    WHERE  Activo = 1
    ORDER BY Orden;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarAnamnesisPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdPregunta, Respuesta, Detalle FROM dbo.PacienteAnamnesis WHERE IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_GuardarRespuestaAnamnesis
    @IdPaciente  INT,
    @IdPregunta  TINYINT,
    @Respuesta   BIT,
    @Detalle     NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.PacienteAnamnesis
    SET    Respuesta = @Respuesta, Detalle = @Detalle
    WHERE  IdPaciente = @IdPaciente AND IdPregunta = @IdPregunta;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.PacienteAnamnesis (IdPaciente, IdPregunta, Respuesta, Detalle)
        VALUES (@IdPaciente, @IdPregunta, @Respuesta, @Detalle);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ActualizarAnamnesisPaciente
    @IdPaciente    INT,
    @Otros         NVARCHAR(500) = NULL,
    @IdOdontologo  INT           = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Paciente
    SET    AnamnesisOtros = @Otros, FechaAnamnesis = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'), IdOdontologoAnamnesis = @IdOdontologo
    WHERE  IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarAtencionesPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdAtencion, Fecha, Odontologo, PiezaDental, Motivo, Diagnostico, Procedimiento, IdCita
    FROM    dbo.vw_Atenciones
    WHERE   IdPaciente = @IdPaciente
    ORDER BY Fecha DESC, IdAtencion DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ObtenerPlanActivo
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1) IdPlan, FechaCreacion, Observaciones
    FROM   dbo.PlanTratamiento
    WHERE  IdPaciente = @IdPaciente AND Activo = 1
    ORDER BY FechaCreacion DESC, IdPlan DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarPlanPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPlanDetalle, IdPlan, Fecha, Odontologo, Tratamiento, PiezaDental,
            Total, ACuenta, Saldo, FirmaPaciente, Estado
    FROM    dbo.vw_PlanSaldo
    WHERE   IdPaciente = @IdPaciente
    ORDER BY CASE WHEN Fecha IS NULL THEN 1 ELSE 0 END, Fecha, IdPlanDetalle;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_AgregarDetallePlan
    @IdPaciente         INT,
    @IdOdontologo       INT           = NULL,
    @IdTratamiento      INT,
    @Fecha              DATE          = NULL,
    @PiezaDental        VARCHAR(10)   = NULL,
    @Precio             DECIMAL(10,2),
    @FirmaPaciente      BIT           = 0,
    @Observaciones      NVARCHAR(500) = NULL,
    @IdUsuarioRegistro  INT           = NULL,
    @IdPlanDetalle      INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
        DECLARE @IdPlan INT =
            (SELECT TOP (1) IdPlan FROM dbo.PlanTratamiento WITH (UPDLOCK, HOLDLOCK)
             WHERE IdPaciente = @IdPaciente AND Activo = 1
             ORDER BY FechaCreacion DESC, IdPlan DESC);

        IF @IdPlan IS NULL
        BEGIN
            INSERT INTO dbo.PlanTratamiento (IdPaciente, IdOdontologo, Observaciones, IdUsuarioRegistro)
            VALUES (@IdPaciente, @IdOdontologo, @Observaciones, @IdUsuarioRegistro);
            SET @IdPlan = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE dbo.PlanTratamiento SET Observaciones = @Observaciones WHERE IdPlan = @IdPlan;

        INSERT INTO dbo.PlanTratamientoDetalle (IdPlan, IdTratamiento, IdOdontologo, Fecha, PiezaDental,
                                                Precio, FirmaPaciente, IdUsuarioRegistro)
        VALUES (@IdPlan, @IdTratamiento, @IdOdontologo, @Fecha, @PiezaDental,
                @Precio, @FirmaPaciente, @IdUsuarioRegistro);
        SET @IdPlanDetalle = SCOPE_IDENTITY();
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarCitasPorAtender
    @IdPaciente INT,
    @Hasta      DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  v.IdCita, v.Fecha, v.Hora, v.IdOdontologo, v.Odontologo, v.IdTratamiento,
            v.Tratamiento, c.PiezaDental, v.Estado
    FROM    dbo.vw_Citas v
    JOIN    dbo.Cita c ON c.IdCita = v.IdCita
    WHERE   v.IdPaciente = @IdPaciente
      AND   v.IdEstadoCita NOT IN (5, 6)
      AND   v.Fecha <= @Hasta
      AND   NOT EXISTS (SELECT 1 FROM dbo.Atencion a WHERE a.IdCita = v.IdCita)
    ORDER BY v.Fecha DESC, v.Hora DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarAtencion
    @IdPaciente         INT,
    @IdOdontologo       INT,
    @IdCita             INT            = NULL,
    @Fecha              DATE,
    @PiezaDental        VARCHAR(10)    = NULL,
    @Motivo             NVARCHAR(200),
    @Diagnostico        NVARCHAR(300),
    @Procedimiento      NVARCHAR(1000) = NULL,
    @IdUsuarioRegistro  INT            = NULL,
    @IdAtencion         INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;
        IF @IdCita IS NOT NULL
        BEGIN
            DECLARE @PacienteCita INT, @EstadoCita TINYINT, @FechaCita DATE;
            SELECT @PacienteCita = IdPaciente, @EstadoCita = IdEstadoCita, @FechaCita = Fecha
            FROM   dbo.Cita WITH (UPDLOCK, HOLDLOCK)
            WHERE  IdCita = @IdCita;

            IF @PacienteCita IS NULL
                THROW 50003, N'La cita ya no existe.', 1;
            IF @PacienteCita <> @IdPaciente
                THROW 50002, N'La cita pertenece a otro paciente.', 1;
            IF @EstadoCita = 6
                THROW 50002, N'La cita está cancelada; no se puede atender.', 1;
            IF @EstadoCita = 5 OR EXISTS (SELECT 1 FROM dbo.Atencion WHERE IdCita = @IdCita)
                THROW 50002, N'Esa cita ya tiene una atención registrada.', 1;
            IF @FechaCita > @Fecha
                THROW 50002, N'La cita es de una fecha posterior a la atención.', 1;
        END

        INSERT INTO dbo.Atencion (IdPaciente, IdOdontologo, IdCita, Fecha, PiezaDental,
                                  Motivo, Diagnostico, Procedimiento, IdUsuarioRegistro)
        VALUES (@IdPaciente, @IdOdontologo, @IdCita, @Fecha, @PiezaDental,
                @Motivo, @Diagnostico, @Procedimiento, @IdUsuarioRegistro);
        SET @IdAtencion = SCOPE_IDENTITY();

        IF @IdCita IS NOT NULL
            UPDATE dbo.Cita
            SET    IdEstadoCita = 5, FechaModificacion = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')
            WHERE  IdCita = @IdCita;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_PanelIndicadores
    @Hoy DATE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Manana DATE = DATEADD(DAY, 1, @Hoy);
    SELECT
        (SELECT COUNT(*) FROM dbo.Cita WHERE Fecha = @Hoy AND IdEstadoCita <> 6)         AS CitasHoy,
        (SELECT COUNT(*) FROM dbo.Cita WHERE Fecha = @Hoy AND IdEstadoCita = 5)          AS Atendidas,
        (SELECT COUNT(*) FROM dbo.Cita WHERE Fecha = @Hoy AND IdEstadoCita = 2)          AS SinConfirmar,
        (SELECT COUNT(*) FROM dbo.Cita WHERE Fecha = @Manana AND IdEstadoCita <> 6)      AS CitasManana,
        (SELECT COUNT(*) FROM dbo.Cita WHERE Fecha = @Manana AND IdEstadoCita <> 6
                                         AND RecordarDiaAntes = 1 AND FechaRecordatorio IS NULL) AS RecordatoriosPendientes,
        (SELECT ISNULL(SUM(Importe), 0) FROM dbo.vw_Pagos WHERE Fecha = @Hoy)            AS CobradoHoy,
        (SELECT ISNULL(SUM(Saldo), 0) FROM dbo.vw_SaldoPaciente)                         AS SaldosPendientes;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ResumenPacientePanel
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        (SELECT Alertas FROM dbo.vw_AlertasPaciente WHERE IdPaciente = @IdPaciente)          AS Alertas,
        ISNULL((SELECT Saldo FROM dbo.vw_SaldoPaciente WHERE IdPaciente = @IdPaciente), 0)  AS Saldo,
        (SELECT TOP (1) Firmado FROM dbo.Consentimiento
         WHERE IdPaciente = @IdPaciente ORDER BY Fecha DESC, IdConsentimiento DESC)         AS ConsentimientoFirmado;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_MarcarRecordatorioEnviado
    @IdCita INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Cita
    SET    FechaRecordatorio = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')
    WHERE  IdCita = @IdCita AND FechaRecordatorio IS NULL AND IdEstadoCita <> 6;
    SELECT @@ROWCOUNT AS Marcadas;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_CitasPorFecha
    @Fecha         DATE,
    @IdEstadoCita  TINYINT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdCita, Hora, IdPaciente, NumeroHistoria, Paciente, Telefono,
            Tratamiento, Odontologo, IdEstadoCita, Estado, Recordatorio
    FROM    dbo.vw_Citas
    WHERE   Fecha = @Fecha
      AND   (@IdEstadoCita IS NULL OR IdEstadoCita = @IdEstadoCita)
    ORDER BY Hora, Paciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_BuscarPaciente
    @Texto NVARCHAR(60)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (10)
            IdPaciente, NumeroHistoria, Nombres + N' ' + Apellidos AS Paciente
    FROM    dbo.Paciente
    WHERE   Activo = 1
      AND  ((Nombres + N' ' + Apellidos) COLLATE Latin1_General_CI_AI LIKE N'%' + @Texto + N'%'
            OR NumeroHistoria  = @Texto
            OR NumeroDocumento = @Texto)
    ORDER BY Apellidos, Nombres;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_SaldoPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Tratamiento, PiezaDental, Fecha, Total, ACuenta, Saldo
    FROM    dbo.vw_PlanSaldo
    WHERE   IdPaciente = @IdPaciente AND Saldo > 0
    ORDER BY CASE WHEN Fecha IS NULL THEN 1 ELSE 0 END, Fecha;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_PacientesConSaldo
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPaciente, NumeroHistoria, Paciente, Total, TotalPagado, Saldo
    FROM    dbo.vw_SaldoPaciente
    ORDER BY Saldo DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_Cobrado
    @Fecha DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Metodo, COUNT(*) AS Pagos, SUM(Importe) AS Importe
    FROM    dbo.vw_Pagos
    WHERE   Fecha = @Fecha
    GROUP BY Metodo
    ORDER BY SUM(Importe) DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_AlertasPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Alertas
    FROM    dbo.vw_AlertasPaciente
    WHERE   IdPaciente = @IdPaciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_UltimaVisita
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (1)
            Fecha, Odontologo, PiezaDental, Motivo, Diagnostico, Procedimiento
    FROM    dbo.vw_Atenciones
    WHERE   IdPaciente = @IdPaciente
    ORDER BY Fecha DESC, IdAtencion DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_CitasPorRango
    @Desde       DATE,
    @Hasta       DATE,
    @Odontologo  NVARCHAR(60) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Fecha, Hora, NumeroHistoria, Paciente, Tratamiento, Odontologo, Estado
    FROM    dbo.vw_Citas
    WHERE   Fecha BETWEEN @Desde AND @Hasta
      AND  (@Odontologo IS NULL
            OR Odontologo COLLATE Latin1_General_CI_AI LIKE N'%' + @Odontologo + N'%')
    ORDER BY Fecha, Hora, Paciente;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_CobradoPorRango
    @Desde DATE,
    @Hasta DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Metodo, COUNT(*) AS Pagos, SUM(Importe) AS Importe
    FROM    dbo.vw_Pagos
    WHERE   Fecha BETWEEN @Desde AND @Hasta
    GROUP BY Metodo
    ORDER BY SUM(Importe) DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_HistorialAtenciones
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (10)
            Fecha, Odontologo, PiezaDental, Motivo, Diagnostico, Procedimiento
    FROM    dbo.vw_Atenciones
    WHERE   IdPaciente = @IdPaciente
    ORDER BY Fecha DESC, IdAtencion DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_PlanPaciente
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  Tratamiento, PiezaDental, Odontologo, Fecha, Estado,
            Total, ACuenta, Saldo,
            CASE WHEN FirmaPaciente = 1 THEN N'Sí' ELSE N'No' END AS Firmado
    FROM    dbo.vw_PlanSaldo
    WHERE   IdPaciente = @IdPaciente
    ORDER BY CASE WHEN Fecha IS NULL THEN 1 ELSE 0 END, Fecha;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_Estadisticas
    @Desde DATE,
    @Hasta DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Indicador, Detalle, Cantidad, Importe
    FROM (
        SELECT 1 AS Orden, N'Citas por estado' AS Indicador, Estado AS Detalle,
               COUNT(*) AS Cantidad, CAST(NULL AS DECIMAL(12,2)) AS Importe
        FROM   dbo.vw_Citas
        WHERE  Fecha BETWEEN @Desde AND @Hasta
        GROUP BY Estado

        UNION ALL
        SELECT 2, N'Citas por odontólogo', Odontologo, COUNT(*), NULL
        FROM   dbo.vw_Citas
        WHERE  Fecha BETWEEN @Desde AND @Hasta AND IdEstadoCita <> 6
        GROUP BY Odontologo

        UNION ALL
        SELECT 3, N'Tratamientos agendados', t.Nombre, COUNT(*), NULL
        FROM   dbo.vw_Citas c
        JOIN   dbo.Tratamiento t ON t.IdTratamiento = c.IdTratamiento
        WHERE  c.Fecha BETWEEN @Desde AND @Hasta AND c.IdEstadoCita <> 6
        GROUP BY t.Nombre

        UNION ALL
        SELECT 4, N'Cobrado por método', Metodo, COUNT(*), CAST(SUM(Importe) AS DECIMAL(12,2))
        FROM   dbo.vw_Pagos
        WHERE  Fecha BETWEEN @Desde AND @Hasta
        GROUP BY Metodo

        UNION ALL
        SELECT 5, N'Pacientes nuevos', N'Registrados en el período', COUNT(*), NULL
        FROM   dbo.Paciente
        WHERE  CONVERT(DATE, FechaRegistro) BETWEEN @Desde AND @Hasta
    ) x
    ORDER BY Orden, Cantidad DESC, Detalle;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_IA_RegistrarConsulta
    @IdUsuario  INT,
    @Pregunta   NVARCHAR(1000),
    @Respuesta  NVARCHAR(MAX) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.ConsultaAsistente (IdUsuario, Pregunta, Respuesta)
    VALUES (@IdUsuario, @Pregunta, @Respuesta);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarRoles
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdRol, Nombre FROM dbo.Rol ORDER BY IdRol;
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_AccesoBuscar
    @NombreUsuario NVARCHAR(50),
    @IdRol         TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.IdUsuario, u.NombreUsuario, u.NombreCompleto, u.IdRol, r.Nombre AS Rol,
           u.ClaveHash, u.Sal, u.IteracionesClave
    FROM dbo.Usuario AS u
    JOIN dbo.Rol AS r ON r.IdRol = u.IdRol
    LEFT JOIN dbo.Odontologo AS o ON o.IdOdontologo = u.IdOdontologo
    WHERE u.NombreUsuario COLLATE Latin1_General_100_CI_AS = @NombreUsuario
      AND u.IdRol = @IdRol
      AND u.Activo = 1 AND DATALENGTH(u.Sal) = 16 AND DATALENGTH(u.ClaveHash) = 32
      AND u.IteracionesClave BETWEEN 600000 AND 2000000
      AND (u.IdRol IN (1, 2) OR (u.IdRol = 3 AND o.Activo = 1))
      AND 1 = (SELECT COUNT(*) FROM dbo.Usuario AS n
               WHERE n.NombreUsuario COLLATE Latin1_General_100_CI_AS = @NombreUsuario);
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_AccesoRegistrar
    @IdUsuario INT, @ClaveHash VARBINARY(32), @IdRol TINYINT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE u SET UltimoAcceso = CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')
    FROM dbo.Usuario AS u
    LEFT JOIN dbo.Odontologo AS o ON o.IdOdontologo = u.IdOdontologo
    WHERE u.IdUsuario = @IdUsuario AND u.ClaveHash = @ClaveHash AND u.IdRol = @IdRol
      AND u.Activo = 1 AND u.IteracionesClave BETWEEN 600000 AND 2000000
      AND (u.IdRol IN (1, 2) OR (u.IdRol = 3 AND o.Activo = 1));
    SELECT CONVERT(BIT, @@ROWCOUNT) AS Registrado;
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_UsuariosParaAdministrar
    @IdActor INT
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WHERE IdUsuario = @IdActor AND IdRol = 1 AND Activo = 1)
        THROW 51001, N'La cuenta no tiene permiso para esta operación.', 1;

    SELECT u.IdUsuario, u.IdRol, u.IdOdontologo, u.NombreUsuario AS Usuario, u.NombreCompleto AS Nombre,
           r.Nombre AS Rol, u.UltimoAcceso AS [Último acceso], u.Activo
    FROM dbo.Usuario AS u
    JOIN dbo.Rol AS r ON r.IdRol = u.IdRol
    ORDER BY u.NombreUsuario;
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_CambiarEstadoAdministrativo
    @IdActor INT, @Entidad TINYINT, @IdRegistro INT, @Activo BIT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK)
                   WHERE IdUsuario = @IdActor AND IdRol = 1 AND Activo = 1)
        THROW 51001, N'La cuenta no tiene permiso para esta operación.', 1;

    IF @Entidad = 1
    BEGIN
        IF @Activo = 0 AND @IdRegistro = @IdActor
            THROW 51002, N'No puedes desactivar la cuenta con la que iniciaste sesión.', 1;
        IF @Activo = 1 AND EXISTS (
            SELECT 1 FROM dbo.Usuario AS u
            LEFT JOIN dbo.Odontologo AS o ON o.IdOdontologo = u.IdOdontologo
            WHERE u.IdUsuario = @IdRegistro
              AND (u.IteracionesClave IS NULL OR (u.IdRol = 3 AND ISNULL(o.Activo, 0) = 0)))
            THROW 51003, N'La cuenta necesita una clave nueva o un odontólogo activo vinculado.', 1;
        UPDATE dbo.Usuario SET Activo = @Activo WHERE IdUsuario = @IdRegistro;
        IF @@ROWCOUNT = 0 THROW 51004, N'El usuario seleccionado ya no existe.', 1;
    END
    ELSE IF @Entidad = 2
    BEGIN
        UPDATE dbo.Odontologo SET Activo = @Activo WHERE IdOdontologo = @IdRegistro;
        IF @@ROWCOUNT = 0 THROW 51004, N'El odontólogo seleccionado ya no existe.', 1;
    END
    ELSE IF @Entidad = 3
    BEGIN
        UPDATE dbo.Tratamiento SET Activo = @Activo WHERE IdTratamiento = @IdRegistro;
        IF @@ROWCOUNT = 0 THROW 51004, N'El tratamiento seleccionado ya no existe.', 1;
    END
    ELSE
        THROW 51005, N'Tipo de registro inválido.', 1;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_GuardarUsuario
    @IdActor INT, @IdUsuario INT, @NombreUsuario NVARCHAR(50), @NombreCompleto NVARCHAR(120),
    @IdRol TINYINT, @IdOdontologo INT, @Sal VARBINARY(16), @ClaveHash VARBINARY(32), @Iteraciones INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    IF NOT EXISTS (SELECT 1 FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK)
                   WHERE IdUsuario = @IdActor AND IdRol = 1 AND Activo = 1)
        THROW 51001, N'La cuenta no tiene permiso para esta operación.', 1;
    IF @IdActor = @IdUsuario AND @IdRol <> 1
        THROW 51011, N'Conserva el rol de administrador en tu propia cuenta.', 1;
    IF @IdRol = 3 AND NOT EXISTS (SELECT 1 FROM dbo.Odontologo WHERE IdOdontologo = @IdOdontologo AND Activo = 1)
        THROW 51011, N'Selecciona un odontólogo activo.', 1;
    IF @IdRol <> 3 SET @IdOdontologo = NULL;

    IF EXISTS (SELECT 1 FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK)
               WHERE NombreUsuario COLLATE Latin1_General_100_CI_AS = @NombreUsuario
                 AND (@IdUsuario IS NULL OR IdUsuario <> @IdUsuario))
        THROW 51011, N'Ese nombre de usuario ya está registrado.', 1;

    IF @IdUsuario IS NULL
    BEGIN
        IF @ClaveHash IS NULL THROW 51011, N'Escribe una contraseña para la cuenta nueva.', 1;
        INSERT dbo.Usuario (NombreUsuario, NombreCompleto, IdRol, IdOdontologo, Sal, ClaveHash, IteracionesClave)
        VALUES (@NombreUsuario, @NombreCompleto, @IdRol, @IdOdontologo, @Sal, @ClaveHash, @Iteraciones);
    END
    ELSE
    BEGIN
        UPDATE dbo.Usuario
        SET NombreUsuario = @NombreUsuario, NombreCompleto = @NombreCompleto,
            IdRol = @IdRol, IdOdontologo = @IdOdontologo,
            Sal = COALESCE(@Sal, Sal), ClaveHash = COALESCE(@ClaveHash, ClaveHash),
            IteracionesClave = CASE WHEN @ClaveHash IS NULL THEN IteracionesClave ELSE @Iteraciones END
        WHERE IdUsuario = @IdUsuario;
        IF @@ROWCOUNT = 0 THROW 51011, N'El usuario seleccionado ya no existe.', 1;
    END;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.USP_ListarMetodosPago
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdMetodoPago, Nombre, RequiereOperacion
    FROM    dbo.MetodoPago
    WHERE   Activo = 1
    ORDER BY IdMetodoPago;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_CargosPendientes
    @IdPaciente INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPlanDetalle, Tratamiento, PiezaDental, Fecha, Total, ACuenta, Saldo
    FROM    dbo.vw_PlanSaldo
    WHERE   IdPaciente = @IdPaciente
      AND   Saldo > 0
    ORDER BY CASE WHEN Fecha IS NULL THEN 1 ELSE 0 END, Fecha, IdPlanDetalle;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_PagosDelDia
    @Fecha DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  IdPago, NumeroRecibo, Hora, Paciente, Concepto, Tipo, Metodo,
            NumeroOperacion, Importe
    FROM    dbo.vw_Pagos
    WHERE   Fecha = @Fecha
    ORDER BY FechaHora DESC, IdPago DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarPago
    @IdPaciente         INT,
    @IdMetodoPago       TINYINT,
    @TipoPago           CHAR(1),
    @NumeroOperacion    VARCHAR(30) = NULL,
    @Total              DECIMAL(10,2),
    @MontoRecibido      DECIMAL(10,2),
    @ReferenciaPasarela VARCHAR(64) = NULL,
    @IdUsuarioRegistro  INT = NULL,
    @IdPago             INT OUTPUT,
    @YaExistia          BIT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @YaExistia = 0;

    DECLARE @recurso NVARCHAR(100) = N'DentoTacna_Pago_' + CONVERT(NVARCHAR(10), @IdPaciente);
    EXEC sp_getapplock @Resource = @recurso, @LockMode = 'Exclusive',
                       @LockOwner = 'Transaction', @LockTimeout = 10000;

    IF @ReferenciaPasarela IS NOT NULL
    BEGIN
        SELECT @IdPago = IdPago FROM dbo.Pago WHERE ReferenciaPasarela = @ReferenciaPasarela;
        IF @IdPago IS NOT NULL
        BEGIN
            SET @YaExistia = 1;
            RETURN;
        END
    END

    IF @Total <= 0
        THROW 52001, N'El total del pago debe ser mayor a cero.', 1;

    INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total,
                          MontoRecibido, IdUsuarioRegistro, ReferenciaPasarela)
    VALUES (@IdPaciente, @IdMetodoPago, @TipoPago, NULLIF(LTRIM(RTRIM(@NumeroOperacion)), ''), @Total,
            @MontoRecibido, @IdUsuarioRegistro, @ReferenciaPasarela);

    SET @IdPago = SCOPE_IDENTITY();
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarPagoDetalle
    @IdPago         INT,
    @IdPlanDetalle  INT,
    @Monto          DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @PacientePago INT, @PacienteFila INT, @Saldo DECIMAL(10,2);

    SELECT @PacientePago = IdPaciente FROM dbo.Pago WHERE IdPago = @IdPago;

    SELECT @PacienteFila = IdPaciente, @Saldo = Saldo
    FROM   dbo.vw_PlanSaldo
    WHERE  IdPlanDetalle = @IdPlanDetalle;

    IF @Monto IS NULL OR @Monto <= 0
        THROW 52001, N'Cada cargo debe tener un monto mayor a cero.', 1;
    IF @PacienteFila IS NULL OR @PacienteFila <> @PacientePago
        THROW 52002, N'Uno de los cargos ya no existe o no es de este paciente. Actualice la pantalla.', 1;
    IF @Monto > @Saldo
        THROW 52003, N'El monto supera el saldo de un cargo (quizá ya se cobró). Actualice la pantalla.', 1;

    INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
    VALUES (@IdPago, @IdPlanDetalle, @Monto);
END
GO

INSERT INTO dbo.Rol (IdRol, Nombre, Descripcion) VALUES
    (1, N'Administrador', N'Acceso total, incluido Mantenimiento'),
    (2, N'Recepcionista', N'Citas, pacientes y pagos'),
    (3, N'Odontólogo',    N'Agenda propia, atenciones y planes de tratamiento');

INSERT INTO dbo.Especialidad (IdEspecialidad, Nombre) VALUES
    (1, N'Odontología general'), (2, N'Ortodoncia'), (3, N'Endodoncia'),
    (4, N'Odontopediatría'), (5, N'Periodoncia'), (6, N'Cirugía oral'),
    (7, N'Implantología');

INSERT INTO dbo.EstadoCita (IdEstadoCita, Nombre, Orden, OcupaHorario) VALUES
    (1, N'Programada',    1, 1),
    (2, N'Sin confirmar', 2, 1),
    (3, N'Confirmada',    3, 1),
    (4, N'En consulta',   4, 1),
    (5, N'Atendida',      5, 1),
    (6, N'Cancelada',     6, 0);

INSERT INTO dbo.EstadoPlan (IdEstadoPlan, Nombre, Orden) VALUES
    (1, N'Pendiente', 1), (2, N'En curso', 2), (3, N'Terminado', 3), (4, N'Cancelado', 4);

INSERT INTO dbo.MetodoPago (IdMetodoPago, Nombre, RequiereOperacion) VALUES
    (1, N'Efectivo', 0), (2, N'Tarjeta', 1), (3, N'Yape', 1), (4, N'Plin', 1), (5, N'Transferencia', 1),
    (6, N'Mercado Pago', 1);

INSERT INTO dbo.TipoDocumento (IdTipoDocumento, Codigo, Nombre, LongitudMax) VALUES
    (1, 'DNI', N'DNI',                   8),
    (2, 'RUT', N'RUT (Chile)',          12),
    (3, 'CE',  N'Carnet de extranjería', 12),
    (4, 'PAS', N'Pasaporte',            12);

INSERT INTO dbo.Programa (IdPrograma, Nombre) VALUES
    (1, N'General'), (2, N'Ortodoncia'), (3, N'Implantes');

INSERT INTO dbo.PreguntaAnamnesis (IdPregunta, Orden, Pregunta, TextoAlerta, RequiereDetalle, TextoAyuda) VALUES
    ( 1,  1, N'Hipertensión arterial',                         N'hipertensión arterial',    0, NULL),
    ( 2,  2, N'Antecedentes hemorrágicos',                     N'antecedentes hemorrágicos', 0, NULL),
    ( 3,  3, N'Embarazo',                                      N'embarazo',                 0, NULL),
    ( 4,  4, N'Antecedentes de síncope o desmayo',             N'síncope o desmayos',       0, NULL),
    ( 5,  5, N'Diabetes',                                      N'diabetes',                 0, NULL),
    ( 6,  6, N'Enfermedades hepáticas',                        N'enfermedad hepática',      0, NULL),
    ( 7,  7, N'Enfermedad renal',                              N'enfermedad renal',         0, NULL),
    ( 8,  8, N'Antecedentes cardiacos',                        N'antecedentes cardiacos',   0, NULL),
    ( 9,  9, N'Angina de pecho',                               N'angina de pecho',          0, NULL),
    (10, 10, N'Antecedentes de fiebre reumática',              N'fiebre reumática',         0, NULL),
    (11, 11, N'¿Alergia a algún medicamento?',                 N'alergia a medicamento',    1, N'¿A qué medicamento?'),
    (12, 12, N'¿Actualmente está tomando algún medicamento?',  N'toma medicamento',         1, N'¿Qué medicamento y dosis?');

INSERT INTO dbo.EstadoPieza (IdEstadoPieza, Codigo, Nombre, Orden) VALUES
    (1, 'sano',       N'Sano',                1),
    (2, 'caries',     N'Caries',              2),
    (3, 'restaurado', N'Restaurado',          3),
    (4, 'endodoncia', N'Endodoncia',          4),
    (5, 'corona',     N'Corona',              5),
    (6, 'implante',   N'Implante',            6),
    (7, 'brackets',   N'Bracket',             7),
    (8, 'extraccion', N'Extracción indicada', 8),
    (9, 'ausente',    N'Ausente',             9);

INSERT INTO dbo.TipoArchivo (IdTipoArchivo, Nombre) VALUES
    (1, N'Radiografía'), (2, N'Foto'), (3, N'Documento');

INSERT INTO dbo.Tratamiento (Nombre, Descripcion, Precio, DuracionMin) VALUES
    (N'Limpieza y profilaxis',   N'Limpieza dental profesional',               120.00,  30),
    (N'Resina compuesta',        N'Restauración estética de una pieza dental',  180.00,  45),
    (N'Radiografía periapical',  N'Radiografía de una pieza dental',             35.00,  15),
    (N'Endodoncia molar',        N'Tratamiento de conducto en molar',           450.00,  90),
    (N'Extracción simple',       N'Extracción de pieza dental',                 150.00,  30),
    (N'Corona de porcelana',     N'Corona estética de porcelana',               950.00,  60),
    (N'Control de ortodoncia',   N'Control y ajuste mensual de brackets',       250.00,  30),
    (N'Instalación de brackets', N'Colocación de brackets superiores e inferiores', 1800.00, 90),
    (N'Implante dental',         N'Colocación de implante de titanio',         3500.00, 120),
    (N'Blanqueamiento',          N'Blanqueamiento dental en consultorio',       380.00,  60),

    (N'Primera consulta',        N'Evaluación inicial del paciente',             50.00,  30),
    (N'Sellantes',               N'Sellado de fosas y fisuras',                 160.00,  30),
    (N'Control de implante',     N'Control posterior a la colocación del implante', 100.00, 30);
GO

DECLARE @IdOdontologoGustavo INT;
INSERT INTO dbo.Odontologo (Nombres, Apellidos, NumeroCOP, IdEspecialidad, Activo)
VALUES (N'Gustavo', N'Vargas', 'SIN-COP-G',
        (SELECT TOP (1) IdEspecialidad FROM dbo.Especialidad ORDER BY IdEspecialidad), 1);
SET @IdOdontologoGustavo = CONVERT(INT, SCOPE_IDENTITY());

INSERT INTO dbo.Usuario (NombreUsuario, NombreCompleto, IdRol, IdOdontologo, Sal, ClaveHash, IteracionesClave) VALUES
    (N'Jesus',   N'Jesús',   1, NULL,                 0x251A9C341D24D5365A29607D272D1E66, 0x4AF141139E03F4DEBFCB7D25845CF024403BE96162368A4A011FDE0F96483009, 600000),
    (N'Yadhira', N'Yadhira', 2, NULL,                 0xEC878D2B4F5341E273D9B356E2ECE19D, 0xCC6F11EDF8F389E080E2F8ED8D49D54CAB84AECE4BDEC7EF193C67995CC2AA9A, 600000),
    (N'Gustavo', N'Gustavo', 3, @IdOdontologoGustavo, 0x15ABA06339F38471D43DE6F28E7DB647, 0x4BA085D61C54AEBAE0346589234C9C5D445704B88B82DD116BF000C85EE60986, 600000);
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Paciente WHERE NumeroDocumento = '45872136')
BEGIN
    PRINT 'Los datos de prueba ya estaban cargados. No se hizo nada.';
    RETURN;
END

BEGIN TRANSACTION;

DECLARE @Hoy    DATE = CONVERT(DATE, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time'));
DECLARE @Manana DATE = DATEADD(DAY, 1, @Hoy);
DECLARE @Hace7  DATE = DATEADD(DAY, -7, @Hoy);
DECLARE @IdUsuario INT = (SELECT TOP (1) IdUsuario FROM dbo.Usuario ORDER BY IdUsuario);

INSERT INTO dbo.Odontologo (Nombres, Apellidos, NumeroCOP, Telefono, IdEspecialidad, Activo)
VALUES (N'Martín', N'Quispe Rojas', '24518', '952 114 220', 1, 1),
       (N'Lucía',  N'Paredes Gil',  '19876', '952 301 774', 2, 1);

DECLARE @Quispe  INT = (SELECT IdOdontologo FROM dbo.Odontologo WHERE NumeroCOP = '24518');
DECLARE @Paredes INT = (SELECT IdOdontologo FROM dbo.Odontologo WHERE NumeroCOP = '19876');

DECLARE @Limpieza   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Limpieza y profilaxis');
DECLARE @Resina     INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Resina compuesta');
DECLARE @Radiografia INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Radiografía periapical');
DECLARE @Endodoncia INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Endodoncia molar');
DECLARE @ControlOrto INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Control de ortodoncia');
DECLARE @Implante   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Implante dental');
DECLARE @Consulta   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Primera consulta');

INSERT INTO dbo.Paciente (IdTipoDocumento, NumeroDocumento, Nombres, Apellidos, FechaNacimiento, Sexo,
                          Telefono, Correo, Direccion, MotivoConsulta, IdPrograma, IdUsuarioRegistro)
VALUES (1, '45872136', N'María Elena', N'Castillo Ugarte', '1988-03-14', 'F', '952 448 120',
        N'maria.castillo@correo.pe', N'Av. Bolognesi 455, Tacna', N'Dolor en molar inferior', 1, @IdUsuario),
       (1, '70123456', N'Joaquín', N'Mamani Flores', '1975-09-02', 'M', '963 220 871',
        NULL, N'Calle Zela 120, Tacna', N'Evaluación para implante', 3, @IdUsuario),
       (1, '72654321', N'Luis', N'Fernández Soto', '2004-06-21', 'M', '951 774 302',
        NULL, N'Urb. Bacigalupo Mz. B Lt. 4', N'Control de brackets', 2, @IdUsuario),
       (1, '46998812', N'Carmen', N'Rojas Valdivia', '1992-12-01', 'F', '944 610 553',
        N'carmen.rv@correo.pe', NULL, N'Limpieza', 1, @IdUsuario);

DECLARE @Maria   INT = (SELECT IdPaciente FROM dbo.Paciente WHERE NumeroDocumento = '45872136');
DECLARE @Joaquin INT = (SELECT IdPaciente FROM dbo.Paciente WHERE NumeroDocumento = '70123456');
DECLARE @Luis    INT = (SELECT IdPaciente FROM dbo.Paciente WHERE NumeroDocumento = '72654321');
DECLARE @Carmen  INT = (SELECT IdPaciente FROM dbo.Paciente WHERE NumeroDocumento = '46998812');

INSERT INTO dbo.Cita (IdPaciente, IdOdontologo, IdTratamiento, PiezaDental, Fecha, Hora, IdEstadoCita,
                      Observaciones, RecordarDiaAntes, IdUsuarioRegistro)
VALUES

    (@Maria,   @Quispe,  @Radiografia, '36', @Hace7,  '09:00', 5, NULL, 0, @IdUsuario),

    (@Luis,    @Paredes, @ControlOrto, NULL, @Hoy,    '08:30', 5, NULL, 0, @IdUsuario),
    (@Carmen,  @Quispe,  @Limpieza,    NULL, @Hoy,    '09:00', 3, NULL, 1, @IdUsuario),
    (@Maria,   @Quispe,  @Endodoncia,  '36', @Hoy,    '10:00', 2, N'Traer radiografía', 1, @IdUsuario),
    (@Joaquin, @Paredes, @Consulta,    NULL, @Hoy,    '16:00', 1, NULL, 1, @IdUsuario),

    (@Joaquin, @Quispe,  @Implante,    '46', @Manana, '09:00', 1, NULL, 1, @IdUsuario),
    (@Carmen,  @Paredes, @Resina,      '21', @Manana, '11:00', 2, NULL, 1, @IdUsuario),
    (@Luis,    @Paredes, @ControlOrto, NULL, @Manana, '15:30', 1, NULL, 1, @IdUsuario);

INSERT INTO dbo.Atencion (IdPaciente, IdOdontologo, IdCita, Fecha, PiezaDental, Motivo, Diagnostico, Procedimiento, IdUsuarioRegistro)
SELECT @Maria, @Quispe, IdCita, @Hace7, '36', N'Dolor en molar inferior',
       N'Caries profunda con compromiso pulpar', N'Radiografía periapical. Se indica endodoncia.', @IdUsuario
FROM dbo.Cita WHERE IdPaciente = @Maria AND Fecha = @Hace7;

INSERT INTO dbo.Atencion (IdPaciente, IdOdontologo, IdCita, Fecha, PiezaDental, Motivo, Diagnostico, Procedimiento, IdUsuarioRegistro)
SELECT @Luis, @Paredes, IdCita, @Hoy, NULL, N'Control mensual de ortodoncia',
       N'Evolución favorable', N'Cambio de ligas y ajuste de arco superior.', @IdUsuario
FROM dbo.Cita WHERE IdPaciente = @Luis AND Fecha = @Hoy;

INSERT INTO dbo.PlanTratamiento (IdPaciente, IdOdontologo, Observaciones, IdUsuarioRegistro)
VALUES (@Maria,   @Quispe,  N'Endodoncia y restauración de la pieza 36', @IdUsuario),
       (@Joaquin, @Quispe,  N'Implante en pieza 46', @IdUsuario),
       (@Luis,    @Paredes, N'Tratamiento de ortodoncia', @IdUsuario);

DECLARE @PlanMaria   INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Maria);
DECLARE @PlanJoaquin INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Joaquin);
DECLARE @PlanLuis    INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Luis);

INSERT INTO dbo.PlanTratamientoDetalle (IdPlan, IdTratamiento, IdOdontologo, Fecha, PiezaDental, Precio, FirmaPaciente, IdEstadoPlan, IdUsuarioRegistro)
VALUES (@PlanMaria,   @Radiografia, @Quispe,  @Hace7,  '36',   35.00, 1, 3, @IdUsuario),
       (@PlanMaria,   @Endodoncia,  @Quispe,  @Hoy,    '36',  450.00, 1, 2, @IdUsuario),
       (@PlanMaria,   @Resina,      @Quispe,  NULL,    '36',  180.00, 0, 1, @IdUsuario),
       (@PlanJoaquin, @Implante,    @Quispe,  @Manana, '46', 3500.00, 1, 1, @IdUsuario),
       (@PlanLuis,    @ControlOrto, @Paredes, @Hoy,    NULL,  250.00, 1, 3, @IdUsuario);

DECLARE @IdPago INT;
INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Luis, 1, 'T', NULL, 250.00, 300.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 250.00 FROM dbo.PlanTratamientoDetalle WHERE IdPlan = @PlanLuis;

INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Maria, 3, 'T', '08841523', 35.00, 35.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 35.00 FROM dbo.PlanTratamientoDetalle
WHERE IdPlan = @PlanMaria AND IdTratamiento = @Radiografia;

INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, FechaHora, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Joaquin, 5, 'C', 'TRF-55120', DATEADD(DAY, -7, CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')), 1500.00, 1500.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 1500.00 FROM dbo.PlanTratamientoDetalle WHERE IdPlan = @PlanJoaquin;

COMMIT TRANSACTION;

PRINT 'Datos de prueba cargados:';
PRINT '  4 pacientes, 2 odontólogos, 8 citas (4 hoy, 3 mañana), 2 atenciones,';
PRINT '  3 planes con saldo pendiente (S/ 2 630.00) y 3 pagos (S/ 285.00 cobrado hoy).';
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF OBJECT_ID('dbo.CobroPendiente', 'U') IS NULL
CREATE TABLE dbo.CobroPendiente (
    Referencia        VARCHAR(64)   NOT NULL CONSTRAINT PK_CobroPendiente PRIMARY KEY,
    IdPaciente        INT           NOT NULL CONSTRAINT FK_CobroPendiente_Paciente REFERENCES dbo.Paciente (IdPaciente),
    Monto             DECIMAL(10,2) NOT NULL CONSTRAINT CK_CobroPendiente_Monto CHECK (Monto > 0),
    TipoPago          CHAR(1)       NOT NULL CONSTRAINT CK_CobroPendiente_Tipo CHECK (TipoPago IN ('T', 'C')),
    IdUsuarioRegistro INT           NULL,
    FechaCreacion     DATETIME2(0)  NOT NULL CONSTRAINT DF_CobroPendiente_Fecha DEFAULT (CONVERT(datetime2(0), SYSDATETIMEOFFSET() AT TIME ZONE 'SA Pacific Standard Time')),
    Estado            VARCHAR(20)   NOT NULL CONSTRAINT DF_CobroPendiente_Estado DEFAULT ('Pendiente')
                                    CONSTRAINT CK_CobroPendiente_Estado CHECK (Estado IN ('Pendiente', 'Pagado', 'Revisar')),
    IdPago            INT           NULL CONSTRAINT FK_CobroPendiente_Pago REFERENCES dbo.Pago (IdPago),
    Observacion       NVARCHAR(300) NULL
);
GO

IF OBJECT_ID('dbo.CobroPendienteDetalle', 'U') IS NULL
CREATE TABLE dbo.CobroPendienteDetalle (
    Referencia    VARCHAR(64)   NOT NULL CONSTRAINT FK_CobroPendienteDetalle_Cobro REFERENCES dbo.CobroPendiente (Referencia),
    IdPlanDetalle INT           NOT NULL CONSTRAINT FK_CobroPendienteDetalle_Plan REFERENCES dbo.PlanTratamientoDetalle (IdPlanDetalle),
    Monto         DECIMAL(10,2) NOT NULL CONSTRAINT CK_CobroPendienteDetalle_Monto CHECK (Monto > 0),
    CONSTRAINT PK_CobroPendienteDetalle PRIMARY KEY (Referencia, IdPlanDetalle)
);
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarCobroPendiente
    @Referencia        VARCHAR(64),
    @IdPaciente        INT,
    @Monto             DECIMAL(10,2),
    @TipoPago          CHAR(1),
    @IdUsuarioRegistro INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.CobroPendiente (Referencia, IdPaciente, Monto, TipoPago, IdUsuarioRegistro)
    VALUES (@Referencia, @IdPaciente, @Monto, @TipoPago, @IdUsuarioRegistro);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarCobroPendienteDetalle
    @Referencia    VARCHAR(64),
    @IdPlanDetalle INT,
    @Monto         DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.CobroPendienteDetalle (Referencia, IdPlanDetalle, Monto)
    VALUES (@Referencia, @IdPlanDetalle, @Monto);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_RegistrarPagoWebhook
    @Referencia    VARCHAR(64),
    @IdPagoExterno VARCHAR(30),
    @MontoPagado   DECIMAL(10,2),
    @Moneda        CHAR(3),
    @IdPago        INT OUTPUT,
    @Resultado     VARCHAR(20) OUTPUT,
    @Mensaje       NVARCHAR(300) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @IdPago = NULL;
    SET @Resultado = NULL;
    SET @Mensaje = NULL;

    DECLARE @IdPaciente INT, @Monto DECIMAL(10,2), @TipoPago CHAR(1), @IdUsuario INT;

    SELECT @IdPaciente = IdPaciente, @Monto = Monto, @TipoPago = TipoPago, @IdUsuario = IdUsuarioRegistro
    FROM   dbo.CobroPendiente
    WHERE  Referencia = @Referencia;

    IF @IdPaciente IS NULL
    BEGIN
        SET @Resultado = 'NoEncontrado';
        SET @Mensaje = N'La referencia no corresponde a ningún cobro de DentoTacna.';
        RETURN;
    END

    BEGIN TRANSACTION;

    DECLARE @recurso NVARCHAR(100) = N'DentoTacna_Pago_' + CONVERT(NVARCHAR(10), @IdPaciente);
    EXEC sp_getapplock @Resource = @recurso, @LockMode = 'Exclusive',
                       @LockOwner = 'Transaction', @LockTimeout = 10000;

    SELECT @IdPago = IdPago FROM dbo.Pago WHERE ReferenciaPasarela = @Referencia;
    IF @IdPago IS NOT NULL
    BEGIN
        UPDATE dbo.CobroPendiente SET Estado = 'Pagado', IdPago = @IdPago, Observacion = NULL
        WHERE  Referencia = @Referencia;
        COMMIT TRANSACTION;
        SET @Resultado = 'YaRegistrado';
        SET @Mensaje = N'El pago ya estaba registrado.';
        RETURN;
    END

    IF ISNULL(@Moneda, '') <> 'PEN' OR @MontoPagado < @Monto
        SET @Mensaje = N'El pago no coincide con el cobro (' + ISNULL(@Moneda, N'?') + N' '
                     + CONVERT(NVARCHAR(20), @MontoPagado) + N' de ' + CONVERT(NVARCHAR(20), @Monto) + N').';
    ELSE IF EXISTS (SELECT 1
                    FROM   dbo.CobroPendienteDetalle d
                    LEFT JOIN dbo.vw_PlanSaldo s ON s.IdPlanDetalle = d.IdPlanDetalle
                    WHERE  d.Referencia = @Referencia
                      AND  (s.IdPlanDetalle IS NULL OR s.IdPaciente <> @IdPaciente OR d.Monto > s.Saldo))
        SET @Mensaje = N'Algún cargo ya no tiene saldo suficiente (quizá se cobró por otro medio).';

    IF @Mensaje IS NOT NULL
    BEGIN
        UPDATE dbo.CobroPendiente
        SET    Estado = 'Revisar',
               Observacion = LEFT(@Mensaje + N' Operación Mercado Pago N.° ' + ISNULL(@IdPagoExterno, N'?'), 300)
        WHERE  Referencia = @Referencia;
        COMMIT TRANSACTION;
        SET @Resultado = 'Revisar';
        RETURN;
    END

    INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total,
                          MontoRecibido, IdUsuarioRegistro, ReferenciaPasarela)
    VALUES (@IdPaciente, 6, @TipoPago, @IdPagoExterno, @Monto,
            @Monto, @IdUsuario, @Referencia);

    SET @IdPago = SCOPE_IDENTITY();

    INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
    SELECT @IdPago, IdPlanDetalle, Monto
    FROM   dbo.CobroPendienteDetalle
    WHERE  Referencia = @Referencia;

    UPDATE dbo.CobroPendiente SET Estado = 'Pagado', IdPago = @IdPago, Observacion = NULL
    WHERE  Referencia = @Referencia;

    COMMIT TRANSACTION;

    SET @Resultado = 'Registrado';
    SET @Mensaje = N'Pago registrado con recibo R-' + RIGHT('000000' + CONVERT(VARCHAR(10), @IdPago), 6);
END
GO

CREATE OR ALTER PROCEDURE dbo.USP_CobrosPorRevisar
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  c.Referencia, c.FechaCreacion, p.Nombres + N' ' + p.Apellidos AS Paciente,
            c.Monto, c.Observacion
    FROM    dbo.CobroPendiente c
    JOIN    dbo.Paciente p ON p.IdPaciente = c.IdPaciente
    WHERE   c.Estado = 'Revisar'
    ORDER BY c.FechaCreacion DESC;
END
GO

SET NOCOUNT ON;
SELECT  DB_NAME()                                                        AS BaseDeDatos,
        (SELECT COUNT(*) FROM sys.tables)                                AS Tablas,
        (SELECT COUNT(*) FROM sys.views)                                 AS Vistas,
        (SELECT COUNT(*) FROM sys.procedures)                            AS Procedimientos,
        (SELECT COUNT(*) FROM dbo.Usuario)                               AS Usuarios,
        (SELECT COUNT(*) FROM dbo.MetodoPago)                            AS MetodosPago,
        (SELECT COUNT(*) FROM dbo.Paciente)                              AS Pacientes,
        (SELECT COUNT(*) FROM dbo.Cita)                                  AS Citas,
        (SELECT COUNT(*) FROM dbo.Pago)                                  AS Pagos;
PRINT 'Base ' + DB_NAME() + ' lista. Ingrese con Jesus / jesus123 (Administrador).';
GO
