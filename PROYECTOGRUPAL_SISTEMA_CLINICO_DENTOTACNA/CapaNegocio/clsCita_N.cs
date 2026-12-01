using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>Reglas de negocio de las citas. El formulario solo habla con esta clase.</summary>
    public class clsCita_N
    {
        private readonly clsCita_D objCita = new clsCita_D();

        public List<clsCita> mtdListarCitas(DateTime? fecha, int? idOdontologo, int? idEstadoCita)
        {
            List<clsCita> lista = new List<clsCita>();
            foreach (DataRow f in objCita.mtdListarCitas(fecha, idOdontologo, idEstadoCita).Rows)
            {
                lista.Add(new clsCita
                {
                    idCita = Convert.ToInt32(f["IdCita"]),
                    fecha = Convert.ToDateTime(f["Fecha"]),
                    hora = (TimeSpan)f["Hora"],
                    idPaciente = Convert.ToInt32(f["IdPaciente"]),
                    numeroHistoria = Convert.ToString(f["NumeroHistoria"]),
                    paciente = Convert.ToString(f["Paciente"]),
                    telefono = Convert.ToString(f["Telefono"]),
                    idTratamiento = Convert.ToInt32(f["IdTratamiento"]),
                    tratamiento = Convert.ToString(f["Tratamiento"]),
                    piezaDental = Convert.ToString(f["PiezaDental"]),
                    duracionMin = Convert.ToInt32(f["DuracionMin"]),
                    idOdontologo = Convert.ToInt32(f["IdOdontologo"]),
                    odontologo = Convert.ToString(f["Odontologo"]),
                    idEstadoCita = Convert.ToInt32(f["IdEstadoCita"]),
                    estado = Convert.ToString(f["Estado"]),
                    observaciones = Convert.ToString(f["Observaciones"]),
                    recordarDiaAntes = Convert.ToBoolean(f["RecordarDiaAntes"]),
                    mostrarEnPanel = Convert.ToBoolean(f["MostrarEnPanel"]),
                    recordatorio = Convert.ToString(f["Recordatorio"]),
                });
            }
            return lista;
        }

        public List<clsEstadoCita> mtdListarEstadosCita()
        {
            List<clsEstadoCita> lista = new List<clsEstadoCita>();
            foreach (DataRow f in objCita.mtdListarEstadosCita().Rows)
            {
                lista.Add(new clsEstadoCita
                {
                    idEstadoCita = Convert.ToInt32(f["IdEstadoCita"]),
                    nombre = Convert.ToString(f["Nombre"]),
                    ocupaHorario = Convert.ToBoolean(f["OcupaHorario"]),
                });
            }
            return lista;
        }

        /// <summary>
        /// Valida y guarda (registra si idCita = 0, si no actualiza; si cambia fecha u hora es una reprogramación).
        /// Rechaza el horario si el odontólogo o el paciente ya tienen otra cita que se superpone.
        /// Devuelve false con el motivo en <paramref name="mensaje"/>.
        /// </summary>
        /// <param name="original">La cita tal como estaba antes de editarla (null si es nueva).</param>
        public bool mtdGuardarCita(clsCita c, clsCita original, out string mensaje)
        {
            c.piezaDental = (c.piezaDental ?? "").Trim();
            c.observaciones = (c.observaciones ?? "").Trim();
            c.hora = new TimeSpan(c.hora.Hours, c.hora.Minutes, 0);

            mensaje = Validar(c, original);
            if (mensaje != null) return false;

            if (c.idEstadoCita != clsEstadoCita.Cancelada)
            {
                mensaje = MensajeCruce(c);
                if (mensaje != null) return false;
            }

            try
            {
                if (c.idCita == 0)
                {
                    c.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
                    c.idCita = objCita.mtdRegistrarCita(c);
                }
                else
                    objCita.mtdActualizarCita(c);
            }
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                // La BD lo vuelve a validar (ej. otra recepcionista reservó ese horario hace un instante).
                mensaje = ex.Message;
                return false;
            }

            mensaje = "";
            return true;
        }

        /// <summary>Cancela la cita (no la borra): queda en el historial y libera el horario.</summary>
        public bool mtdCancelarCita(clsCita c, out string mensaje)
        {
            if (c.idEstadoCita == clsEstadoCita.Atendida)
            {
                mensaje = "Una cita atendida no se puede cancelar.";
                return false;
            }
            if (c.idEstadoCita == clsEstadoCita.Cancelada)
            {
                mensaje = "La cita ya está cancelada.";
                return false;
            }
            try
            {
                objCita.mtdCancelarCita(c.idCita);
            }
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                mensaje = ex.Message;
                return false;
            }
            mensaje = "";
            return true;
        }

        /// <summary>True si la fecha u hora cambian respecto de la cita guardada.</summary>
        public static bool EsReprogramacion(clsCita c, clsCita original)
        {
            return original != null && original.Inicio != c.fecha.Date + new TimeSpan(c.hora.Hours, c.hora.Minutes, 0);
        }

        private static string Validar(clsCita c, clsCita original)
        {
            if (c.idPaciente <= 0) return "Seleccione el paciente.";
            if (c.idOdontologo <= 0) return "Seleccione el odontólogo.";
            if (c.idTratamiento <= 0) return "Seleccione el tratamiento.";
            if (c.idEstadoCita <= 0) return "Seleccione el estado de la cita.";
            if (c.piezaDental.Length > 10) return "La pieza dental admite como máximo 10 caracteres.";
            if (c.observaciones.Length > 500) return "Las observaciones admiten como máximo 500 caracteres.";

            bool nueva = c.idCita == 0;
            if (nueva && (c.idEstadoCita == clsEstadoCita.Atendida || c.idEstadoCita == clsEstadoCita.Cancelada))
                return "Una cita nueva no puede registrarse como Atendida ni Cancelada.";
            // "Atendida" solo se pone al registrar la atención (Pacientes › Evolución), así la cita
            // nunca queda atendida sin su atención en la historia clínica.
            if (!nueva && c.idEstadoCita == clsEstadoCita.Atendida && original != null && original.idEstadoCita != clsEstadoCita.Atendida)
                return "Para marcar la cita como Atendida registre la atención en Pacientes › Evolución " +
                       "(o use \"Marcar atendida\" en el panel principal).";
            // Una cita atendida ya tiene su atención en la historia clínica: no cambia de estado
            // (ni se cancela) ni de paciente, odontólogo o tratamiento. Solo se editan observaciones y avisos.
            if (!nueva && original != null && original.idEstadoCita == clsEstadoCita.Atendida)
            {
                if (c.idEstadoCita != clsEstadoCita.Atendida)
                    return "Una cita atendida no puede cambiar de estado ni cancelarse.";
                if (c.idPaciente != original.idPaciente || c.idOdontologo != original.idOdontologo ||
                    c.idTratamiento != original.idTratamiento)
                    return "Una cita atendida no puede cambiar de paciente, odontólogo ni tratamiento.";
            }

            bool reprograma = EsReprogramacion(c, original);
            if (reprograma && original.idEstadoCita == clsEstadoCita.Atendida)
                return "Una cita atendida no se puede reprogramar.";
            if ((nueva || reprograma) && c.fecha.Date + c.hora < DateTime.Now)
                return "No se puede agendar una cita en una fecha u hora que ya pasó.";
            return null;
        }

        private string MensajeCruce(clsCita c)
        {
            DataTable cruce = objCita.mtdBuscarCruce(c);
            if (cruce.Rows.Count == 0) return null;

            DataRow f = cruce.Rows[0];
            string horario = Hora(f["Hora"]) + " a " + Hora(f["HoraFin"]);
            string numero = " (cita N.° " + f["IdCita"] + ")";
            if (Convert.ToString(f["Tipo"]) == "O")
                return Convert.ToString(f["Odontologo"]) + " ya tiene una cita de " + horario + " con " +
                       Convert.ToString(f["Paciente"]) + numero + ". Elija otra hora u otro odontólogo.";
            return Convert.ToString(f["Paciente"]) + " ya tiene una cita de " + horario + " con " +
                   Convert.ToString(f["Odontologo"]) + numero + ". Elija otra hora.";
        }

        private static string Hora(object valor)
        {
            return ((TimeSpan)valor).ToString(@"hh\:mm");
        }
    }
}
