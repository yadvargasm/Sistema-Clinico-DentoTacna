using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>Reglas del panel principal: indicadores, citas del día, próximo paciente y recordatorios.</summary>
    public class clsPanel_N
    {
        /// <summary>Estado "En consulta" (dbo.EstadoCita).</summary>
        public const int EnConsulta = 4;
        /// <summary>Dígitos mínimos de un teléfono para WhatsApp (celular peruano = 9).</summary>
        public const int DigitosTelefono = 9;

        private readonly clsPanel_D objPanel = new clsPanel_D();
        private readonly clsCita_N negocioCita = new clsCita_N();

        public clsIndicadoresPanel mtdIndicadores(DateTime hoy)
        {
            DataRow f = objPanel.mtdIndicadores(hoy).Rows[0];
            return new clsIndicadoresPanel
            {
                citasHoy = Convert.ToInt32(f["CitasHoy"]),
                atendidas = Convert.ToInt32(f["Atendidas"]),
                sinConfirmar = Convert.ToInt32(f["SinConfirmar"]),
                citasManana = Convert.ToInt32(f["CitasManana"]),
                recordatoriosPendientes = Convert.ToInt32(f["RecordatoriosPendientes"]),
                cobradoHoy = Convert.ToDecimal(f["CobradoHoy"]),
                saldosPendientes = Convert.ToDecimal(f["SaldosPendientes"]),
            };
        }

        /// <summary>Citas del día que se muestran en el panel: no canceladas y con "Mostrar en el panel".</summary>
        public List<clsCita> mtdCitasDelDia(DateTime fecha)
        {
            return negocioCita.mtdListarCitas(fecha.Date, null, null)
                              .Where(c => c.idEstadoCita != clsEstadoCita.Cancelada && c.mostrarEnPanel)
                              .OrderBy(c => c.hora).ToList();
        }

        /// <summary>Citas de mañana que llevan recordatorio (no canceladas y con "Recordar un día antes").</summary>
        public List<clsCita> mtdRecordatorios(DateTime hoy)
        {
            return negocioCita.mtdListarCitas(hoy.Date.AddDays(1), null, null)
                              .Where(c => c.idEstadoCita != clsEstadoCita.Cancelada && c.recordarDiaAntes)
                              .OrderBy(c => c.hora).ToList();
        }

        /// <summary>
        /// La cita "En consulta"; si no hay, la primera que no esté atendida ni cancelada y que aún no termina
        /// (hora + duración del tratamiento). null si no queda nadie por atender.
        /// </summary>
        public static clsCita mtdProximaCita(IEnumerable<clsCita> citasDelDia, DateTime ahora)
        {
            List<clsCita> pendientes = citasDelDia
                .Where(c => c.idEstadoCita != clsEstadoCita.Atendida && c.idEstadoCita != clsEstadoCita.Cancelada)
                .OrderBy(c => c.hora).ToList();
            clsCita enConsulta = pendientes.FirstOrDefault(c => c.idEstadoCita == EnConsulta);
            if (enConsulta != null) return enConsulta;
            return pendientes.FirstOrDefault(c => c.Inicio.AddMinutes(Math.Max(c.duracionMin, 1)) > ahora);
        }

        public clsResumenPaciente mtdResumenPaciente(int idPaciente)
        {
            DataTable t = objPanel.mtdResumenPaciente(idPaciente);
            if (t.Rows.Count == 0) return new clsResumenPaciente { alertas = "" };
            DataRow f = t.Rows[0];
            return new clsResumenPaciente
            {
                alertas = Convert.ToString(f["Alertas"]),
                saldo = Convert.ToDecimal(f["Saldo"]),
                consentimientoFirmado = f["ConsentimientoFirmado"] == DBNull.Value ? (bool?)null : Convert.ToBoolean(f["ConsentimientoFirmado"]),
            };
        }

        /// <summary>
        /// Número para wa.me: solo dígitos y, si no empieza con "+", con el 51 de Perú delante.
        /// Devuelve null si el teléfono tiene menos de <see cref="DigitosTelefono"/> dígitos.
        /// </summary>
        public static string mtdNumeroWhatsApp(string telefono)
        {
            telefono = (telefono ?? "").Trim();
            string digitos = new string(telefono.Where(char.IsDigit).ToArray());
            if (digitos.Length < DigitosTelefono) return null;
            return telefono.StartsWith("+") ? digitos : "51" + digitos;
        }

        /// <summary>Mensaje de recordatorio que se envía por WhatsApp.</summary>
        public static string mtdMensajeRecordatorio(clsCita c)
        {
            return "Hola, " + c.paciente + ". Le recordamos su cita en DentoTacna mañana " + c.fecha.ToString("dd/MM") +
                   " a las " + c.hora.ToString(@"hh\:mm") + " (" + c.tratamiento + " con " + c.odontologo + "). " +
                   "Responda SÍ para confirmar.";
        }

        /// <summary>Guarda en la BD que el recordatorio se envió. false con el motivo si ya no estaba pendiente.</summary>
        public bool mtdMarcarRecordatorioEnviado(int idCita, out string mensaje)
        {
            if (!objPanel.mtdMarcarRecordatorioEnviado(idCita))
            {
                mensaje = "El recordatorio ya figuraba como enviado o la cita fue cancelada.";
                return false;
            }
            mensaje = "";
            return true;
        }
    }
}
