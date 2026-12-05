/* =====================================================================
   DentoTacna — DATOS DE PRUEBA (falsos, solo para desarrollo)
   ---------------------------------------------------------------------
   Llena la base para ver el sistema funcionando: pacientes, citas de HOY
   y de MAÑANA, plan de tratamiento con saldos, una atención y un pago.

   Las fechas se calculan con la fecha del día en que se ejecuta,
   así el Panel principal siempre muestra "citas de hoy".

   Ejecutar DESPUÉS de DentoTacnaDB.sql (y de Pagos_Pasarela.sql).
   SSMS: elegir la base DentoTacnaDB y F5.
   Si ya se ejecutó antes, no duplica nada (sale con un mensaje).
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Paciente WHERE NumeroDocumento = '45872136')
BEGIN
    PRINT 'Los datos de prueba ya estaban cargados. No se hizo nada.';
    RETURN;
END

BEGIN TRANSACTION;

DECLARE @Hoy    DATE = CONVERT(DATE, GETDATE());
DECLARE @Manana DATE = DATEADD(DAY, 1, @Hoy);
DECLARE @Hace7  DATE = DATEADD(DAY, -7, @Hoy);
DECLARE @IdUsuario INT = (SELECT TOP (1) IdUsuario FROM dbo.Usuario ORDER BY IdUsuario);

/* ---------- Odontólogos ---------- */
INSERT INTO dbo.Odontologo (Nombres, Apellidos, NumeroCOP, Telefono, IdEspecialidad, Activo)
VALUES (N'Martín', N'Quispe Rojas', '24518', '952 114 220', 1, 1),
       (N'Lucía',  N'Paredes Gil',  '19876', '952 301 774', 2, 1);

DECLARE @Quispe  INT = (SELECT IdOdontologo FROM dbo.Odontologo WHERE NumeroCOP = '24518');
DECLARE @Paredes INT = (SELECT IdOdontologo FROM dbo.Odontologo WHERE NumeroCOP = '19876');

/* ---------- Tratamientos (se buscan por nombre) ---------- */
DECLARE @Limpieza   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Limpieza y profilaxis');
DECLARE @Resina     INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Resina compuesta');
DECLARE @Radiografia INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Radiografía periapical');
DECLARE @Endodoncia INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Endodoncia molar');
DECLARE @ControlOrto INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Control de ortodoncia');
DECLARE @Implante   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Implante dental');
DECLARE @Consulta   INT = (SELECT IdTratamiento FROM dbo.Tratamiento WHERE Nombre = N'Primera consulta');

/* ---------- Pacientes ---------- */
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

/* ---------- Citas ----------
   Estados: 1 Programada, 2 Sin confirmar, 3 Confirmada, 5 Atendida, 6 Cancelada.
   Horarios sin cruces (se respeta la duración de cada tratamiento). */
INSERT INTO dbo.Cita (IdPaciente, IdOdontologo, IdTratamiento, PiezaDental, Fecha, Hora, IdEstadoCita,
                      Observaciones, RecordarDiaAntes, IdUsuarioRegistro)
VALUES
    -- Hace una semana (atendida: tiene atención en la historia clínica)
    (@Maria,   @Quispe,  @Radiografia, '36', @Hace7,  '09:00', 5, NULL, 0, @IdUsuario),
    -- HOY
    (@Luis,    @Paredes, @ControlOrto, NULL, @Hoy,    '08:30', 5, NULL, 0, @IdUsuario),
    (@Carmen,  @Quispe,  @Limpieza,    NULL, @Hoy,    '09:00', 3, NULL, 1, @IdUsuario),
    (@Maria,   @Quispe,  @Endodoncia,  '36', @Hoy,    '10:00', 2, N'Traer radiografía', 1, @IdUsuario),
    (@Joaquin, @Paredes, @Consulta,    NULL, @Hoy,    '16:00', 1, NULL, 1, @IdUsuario),
    -- MAÑANA (con recordatorio pendiente)
    (@Joaquin, @Quispe,  @Implante,    '46', @Manana, '09:00', 1, NULL, 1, @IdUsuario),
    (@Carmen,  @Paredes, @Resina,      '21', @Manana, '11:00', 2, NULL, 1, @IdUsuario),
    (@Luis,    @Paredes, @ControlOrto, NULL, @Manana, '15:30', 1, NULL, 1, @IdUsuario);

/* ---------- Atenciones (historia clínica) ---------- */
INSERT INTO dbo.Atencion (IdPaciente, IdOdontologo, IdCita, Fecha, PiezaDental, Motivo, Diagnostico, Procedimiento, IdUsuarioRegistro)
SELECT @Maria, @Quispe, IdCita, @Hace7, '36', N'Dolor en molar inferior',
       N'Caries profunda con compromiso pulpar', N'Radiografía periapical. Se indica endodoncia.', @IdUsuario
FROM dbo.Cita WHERE IdPaciente = @Maria AND Fecha = @Hace7;

INSERT INTO dbo.Atencion (IdPaciente, IdOdontologo, IdCita, Fecha, PiezaDental, Motivo, Diagnostico, Procedimiento, IdUsuarioRegistro)
SELECT @Luis, @Paredes, IdCita, @Hoy, NULL, N'Control mensual de ortodoncia',
       N'Evolución favorable', N'Cambio de ligas y ajuste de arco superior.', @IdUsuario
FROM dbo.Cita WHERE IdPaciente = @Luis AND Fecha = @Hoy;

/* ---------- Planes de tratamiento (generan los saldos) ---------- */
INSERT INTO dbo.PlanTratamiento (IdPaciente, IdOdontologo, Observaciones, IdUsuarioRegistro)
VALUES (@Maria,   @Quispe,  N'Endodoncia y restauración de la pieza 36', @IdUsuario),
       (@Joaquin, @Quispe,  N'Implante en pieza 46', @IdUsuario),
       (@Luis,    @Paredes, N'Tratamiento de ortodoncia', @IdUsuario);

DECLARE @PlanMaria   INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Maria);
DECLARE @PlanJoaquin INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Joaquin);
DECLARE @PlanLuis    INT = (SELECT IdPlan FROM dbo.PlanTratamiento WHERE IdPaciente = @Luis);

-- Estados del plan: 1 Pendiente, 2 En curso, 3 Terminado.
INSERT INTO dbo.PlanTratamientoDetalle (IdPlan, IdTratamiento, IdOdontologo, Fecha, PiezaDental, Precio, FirmaPaciente, IdEstadoPlan, IdUsuarioRegistro)
VALUES (@PlanMaria,   @Radiografia, @Quispe,  @Hace7,  '36',   35.00, 1, 3, @IdUsuario),
       (@PlanMaria,   @Endodoncia,  @Quispe,  @Hoy,    '36',  450.00, 1, 2, @IdUsuario),
       (@PlanMaria,   @Resina,      @Quispe,  NULL,    '36',  180.00, 0, 1, @IdUsuario),
       (@PlanJoaquin, @Implante,    @Quispe,  @Manana, '46', 3500.00, 1, 1, @IdUsuario),
       (@PlanLuis,    @ControlOrto, @Paredes, @Hoy,    NULL,  250.00, 1, 3, @IdUsuario);

/* ---------- Pagos ---------- */
-- Hoy: Luis pagó su control de ortodoncia en efectivo (entregó S/ 300, vuelto S/ 50).
DECLARE @IdPago INT;
INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Luis, 1, 'T', NULL, 250.00, 300.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 250.00 FROM dbo.PlanTratamientoDetalle WHERE IdPlan = @PlanLuis;

-- Hoy: María pagó la radiografía con Yape.
INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Maria, 3, 'T', '08841523', 35.00, 35.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 35.00 FROM dbo.PlanTratamientoDetalle
WHERE IdPlan = @PlanMaria AND IdTratamiento = @Radiografia;

-- Hace una semana: Joaquín dejó S/ 1 500 a cuenta del implante (por transferencia).
INSERT INTO dbo.Pago (IdPaciente, IdMetodoPago, TipoPago, NumeroOperacion, FechaHora, Total, MontoRecibido, IdUsuarioRegistro)
VALUES (@Joaquin, 5, 'C', 'TRF-55120', DATEADD(DAY, -7, SYSDATETIME()), 1500.00, 1500.00, @IdUsuario);
SET @IdPago = SCOPE_IDENTITY();
INSERT INTO dbo.PagoDetalle (IdPago, IdPlanDetalle, Monto)
SELECT @IdPago, IdPlanDetalle, 1500.00 FROM dbo.PlanTratamientoDetalle WHERE IdPlan = @PlanJoaquin;

COMMIT TRANSACTION;

PRINT 'Datos de prueba cargados:';
PRINT '  4 pacientes, 2 odontólogos, 8 citas (4 hoy, 3 mañana), 2 atenciones,';
PRINT '  3 planes con saldo pendiente (S/ 2 630.00) y 3 pagos (S/ 285.00 cobrado hoy).';
GO
