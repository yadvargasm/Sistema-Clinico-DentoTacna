using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    // capa de negocio del panel principal: indicadores, citas del día y recordatorios
    public class clsPanel_N
    {
        // id del estado "En consulta"
        public const int EnConsulta = 4;
        // dígitos mínimos de un celular para enviar WhatsApp
        public const int DigitosTelefono = 9;

        private readonly clsPanel_D objPanel = new clsPanel_D();
        private readonly clsCita_N negocioCita = new clsCita_N();

        public clsIndicadoresPanel mtdIndicadores(DateTime hoy)
        {
            // obtiene los indicadores del día: citas, atendidas, cobrado y saldos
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

        public List<clsCita> mtdCitasDelDia(DateTime fecha)
        {
            // citas de hoy que se muestran en el panel (sin las canceladas), ordenadas por hora
            return negocioCita.mtdListarCitas(fecha.Date, null, null)
                              .Where(c => c.idEstadoCita != clsEstadoCita.Cancelada && c.mostrarEnPanel)
                              .OrderBy(c => c.hora).ToList();
        }

        public List<clsCita> mtdRecordatorios(DateTime hoy)
        {
            // citas de mañana que tienen marcado "recordar un día antes"
            return negocioCita.mtdListarCitas(hoy.Date.AddDays(1), null, null)
                              .Where(c => c.idEstadoCita != clsEstadoCita.Cancelada && c.recordarDiaAntes)
                              .OrderBy(c => c.hora).ToList();
        }

        public static clsCita mtdProximaCita(IEnumerable<clsCita> citasDelDia, DateTime ahora)
        {
            // elige al próximo paciente
            List<clsCita> pendientes = citasDelDia
                .Where(c => c.idEstadoCita != clsEstadoCita.Atendida && c.idEstadoCita != clsEstadoCita.Cancelada)
                .OrderBy(c => c.hora).ToList();
            // si alguien está "En consulta" es el próximo
            clsCita enConsulta = pendientes.FirstOrDefault(c => c.idEstadoCita == EnConsulta);
            if (enConsulta != null) return enConsulta;
            // c.Inicio => si no, la primera cita que aún no termina (hora + duración del tratamiento)
            return pendientes.FirstOrDefault(c => c.Inicio.AddMinutes(Math.Max(c.duracionMin, 1)) > ahora);
        }

        public clsResumenPaciente mtdResumenPaciente(int idPaciente)
        {
            // obtiene alertas médicas, saldo y consentimiento del paciente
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

        public static string mtdNumeroWhatsApp(string telefono)
        {
            // deja solo los dígitos del teléfono y agrega el 51 de Perú (null si es muy corto)
            telefono = (telefono ?? "").Trim();
            string digitos = new string(telefono.Where(char.IsDigit).ToArray());
            if (digitos.Length < DigitosTelefono) return null;
            return telefono.StartsWith("+") ? digitos : "51" + digitos;
        }

        public static string mtdMensajeRecordatorio(clsCita c)
        {
            // arma el mensaje de recordatorio que se envía por WhatsApp
            return "Hola, " + c.paciente + ". Le recordamos su cita en DentoTacna mañana " + c.fecha.ToString("dd/MM") +
                   " a las " + c.hora.ToString(@"hh\:mm") + " (" + c.tratamiento + " con " + c.odontologo + "). " +
                   "Responda SÍ para confirmar.";
        }

        public bool mtdMarcarRecordatorioEnviado(int idCita, out string mensaje)
        {
            // guarda en la BD que el recordatorio ya se envió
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
