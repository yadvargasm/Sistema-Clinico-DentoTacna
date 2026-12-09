using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    // capa de negocio de citas: reglas de agenda antes de guardar en la BD
    public class clsCita_N
    {
        // objeto de la capa de datos para llamar a los procedimientos
        private readonly clsCita_D objCita = new clsCita_D();

        public List<clsCita> mtdListarCitas(DateTime? fecha, int? idOdontologo, int? idEstadoCita)
        {
            // obtiene las citas filtradas y convierte cada fila en un objeto clsCita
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
            // obtiene los estados de cita para el combo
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

        public bool mtdGuardarCita(clsCita c, clsCita original, out string mensaje)
        {
            // registra o actualiza una cita; devuelve false con el motivo si no se puede
            c.piezaDental = (c.piezaDental ?? "").Trim();
            c.observaciones = (c.observaciones ?? "").Trim();
            c.hora = new TimeSpan(c.hora.Hours, c.hora.Minutes, 0);

            // validar los datos y las reglas de la cita
            mensaje = Validar(c, original);
            if (mensaje != null) return false;

            // validar que el odontólogo o el paciente no tengan otra cita a esa hora
            if (c.idEstadoCita != clsEstadoCita.Cancelada)
            {
                mensaje = MensajeCruce(c);
                if (mensaje != null) return false;
            }

            try
            {
                // si es nueva se registra con el usuario de la sesión; si no, se actualiza
                if (c.idCita == 0)
                {
                    c.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
                    c.idCita = objCita.mtdRegistrarCita(c);
                }
                else
                    objCita.mtdActualizarCita(c);
            }
            // errores de negocio que devuelve la BD (por ejemplo, otro usuario tomó el horario)
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                mensaje = ex.Message;
                return false;
            }

            mensaje = "";
            return true;
        }

        public bool mtdCancelarCita(clsCita c, out string mensaje)
        {
            // cancela la cita: no se borra, queda en el historial y libera el horario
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

        public static bool EsReprogramacion(clsCita c, clsCita original)
        {
            // true si a una cita existente se le cambió la fecha o la hora
            return original != null && original.Inicio != c.fecha.Date + new TimeSpan(c.hora.Hours, c.hora.Minutes, 0);
        }

        private static string Validar(clsCita c, clsCita original)
        {
            // revisa los datos y devuelve el primer error encontrado (null = todo bien)
            if (c.idPaciente <= 0) return "Seleccione el paciente.";
            if (c.idOdontologo <= 0) return "Seleccione el odontólogo.";
            if (c.idTratamiento <= 0) return "Seleccione el tratamiento.";
            if (c.idEstadoCita <= 0) return "Seleccione el estado de la cita.";
            if (c.piezaDental.Length > 10) return "La pieza dental admite como máximo 10 caracteres.";
            if (c.observaciones.Length > 500) return "Las observaciones admiten como máximo 500 caracteres.";

            // reglas según el estado: una atendida no se cambia y una nueva no nace atendida ni cancelada
            bool nueva = c.idCita == 0;
            if (nueva && (c.idEstadoCita == clsEstadoCita.Atendida || c.idEstadoCita == clsEstadoCita.Cancelada))
                return "Una cita nueva no puede registrarse como Atendida ni Cancelada.";
            if (!nueva && c.idEstadoCita == clsEstadoCita.Atendida && original != null && original.idEstadoCita != clsEstadoCita.Atendida)
                return "Para marcar la cita como Atendida registre la atención en Pacientes › Evolución " +
                       "(o use \"Marcar atendida\" en el panel principal).";
            if (!nueva && original != null && original.idEstadoCita == clsEstadoCita.Atendida)
            {
                if (c.idEstadoCita != clsEstadoCita.Atendida)
                    return "Una cita atendida no puede cambiar de estado ni cancelarse.";
                if (c.idPaciente != original.idPaciente || c.idOdontologo != original.idOdontologo ||
                    c.idTratamiento != original.idTratamiento)
                    return "Una cita atendida no puede cambiar de paciente, odontólogo ni tratamiento.";
            }

            // no se puede agendar ni reprogramar en una fecha u hora pasada
            bool reprograma = EsReprogramacion(c, original);
            if (reprograma && original.idEstadoCita == clsEstadoCita.Atendida)
                return "Una cita atendida no se puede reprogramar.";
            if ((nueva || reprograma) && c.fecha.Date + c.hora < DateTime.Now)
                return "No se puede agendar una cita en una fecha u hora que ya pasó.";
            return null;
        }

        private string MensajeCruce(clsCita c)
        {
            // si hay cruce de horario arma el mensaje con la cita que choca (null = horario libre)
            DataTable cruce = objCita.mtdBuscarCruce(c);
            if (cruce.Rows.Count == 0) return null;

            DataRow f = cruce.Rows[0];
            string horario = Hora(f["Hora"]) + " a " + Hora(f["HoraFin"]);
            string numero = " (cita N.° " + f["IdCita"] + ")";
            // "O" = el cruce es del odontólogo; si no, es del paciente
            if (Convert.ToString(f["Tipo"]) == "O")
                return Convert.ToString(f["Odontologo"]) + " ya tiene una cita de " + horario + " con " +
                       Convert.ToString(f["Paciente"]) + numero + ". Elija otra hora u otro odontólogo.";
            return Convert.ToString(f["Paciente"]) + " ya tiene una cita de " + horario + " con " +
                   Convert.ToString(f["Odontologo"]) + numero + ". Elija otra hora.";
        }

        private static string Hora(object valor)
        {
            // da formato hh:mm a una hora
            return ((TimeSpan)valor).ToString(@"hh\:mm");
        }
    }
}
