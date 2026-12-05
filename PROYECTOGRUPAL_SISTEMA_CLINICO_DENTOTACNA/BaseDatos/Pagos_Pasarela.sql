/* =====================================================================
   DentoTacna — Módulo de Pagos + Pasarela (Mercado Pago, cobro con QR)
   ---------------------------------------------------------------------
   Se ejecuta SOBRE la base que ya tienen (no hace falta recrearla).
   Se puede ejecutar varias veces sin error.

   SSMS: abrir este archivo, elegir la base DentoTacnaDB y F5.
   sqlcmd: sqlcmd -S "(localdb)\MSSQLLocalDB" -d DentoTacnaDB -I -f 65001 -i Pagos_Pasarela.sql

   Qué agrega:
     1. Columna Pago.ReferenciaPasarela  -> el código con el que se le pidió
        el cobro a Mercado Pago. Es ÚNICA: un mismo pago en línea nunca se
        puede registrar dos veces en la base.
     2. Método de pago 6 = "Mercado Pago".
     3. Procedimientos:
          USP_ListarMetodosPago   -> combo "Método de pago"
          USP_CargosPendientes    -> tabla "Saldos del plan" de un paciente
          USP_PagosDelDia         -> tabla "Pagos de hoy"
          USP_RegistrarPago        -> guarda el recibo (cabecera)
          USP_RegistrarPagoDetalle -> guarda una fila del detalle (se llama una vez por cargo)
   ===================================================================== */

SET QUOTED_IDENTIFIER ON;   -- necesario para el índice filtrado
SET ANSI_NULLS ON;
GO

/* ---------- 1. Columna para el código de la pasarela ---------- */
IF COL_LENGTH('dbo.Pago', 'ReferenciaPasarela') IS NULL
    ALTER TABLE dbo.Pago ADD ReferenciaPasarela VARCHAR(64) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_Pago_ReferenciaPasarela')
    CREATE UNIQUE INDEX UQ_Pago_ReferenciaPasarela
        ON dbo.Pago (ReferenciaPasarela)
        WHERE ReferenciaPasarela IS NOT NULL;   -- los pagos a mano la dejan en NULL
GO

/* ---------- 2. Nuevo método de pago ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.MetodoPago WHERE IdMetodoPago = 6)
    INSERT INTO dbo.MetodoPago (IdMetodoPago, Nombre, RequiereOperacion)
    VALUES (6, N'Mercado Pago', 1);   -- N.° de operación = Id del pago en Mercado Pago
GO

/* ---------- 3. Procedimientos ---------- */

-- Métodos activos para el combo.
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

-- Filas del plan de tratamiento del paciente que todavía tienen saldo.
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

-- Pagos de un día (lo más nuevo primero).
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

/*  ----- Registrar un pago: dos procedimientos -----
    La Capa de Datos (clsPago_D.mtdRegistrarPago) abre UNA transacción y llama:
      1. USP_RegistrarPago          -> una vez, guarda el recibo (cabecera) y devuelve @IdPago.
      2. USP_RegistrarPagoDetalle   -> una vez por cada cargo pagado.
    Si cualquiera falla, la Capa de Datos hace ROLLBACK y no queda nada a medias. */

-- 1. Cabecera del pago (el recibo).
--    Si @ReferenciaPasarela ya está registrada (el QR se verificó dos veces), NO se duplica:
--    devuelve ese mismo pago con @YaExistia = 1.
CREATE OR ALTER PROCEDURE dbo.USP_RegistrarPago
    @IdPaciente         INT,
    @IdMetodoPago       TINYINT,
    @TipoPago           CHAR(1),          -- 'T' total, 'C' a cuenta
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

    -- Candado por paciente (dura hasta que la Capa de Datos haga COMMIT o ROLLBACK):
    -- si dos recepcionistas cobran al mismo paciente a la vez, la segunda espera.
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

-- 2. Detalle: cuánto del pago se aplica a UNA fila del plan de tratamiento.
--    Revisa otra vez que la fila sea del paciente y que tenga saldo suficiente
--    (por si otra persona la cobró hace un instante).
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
