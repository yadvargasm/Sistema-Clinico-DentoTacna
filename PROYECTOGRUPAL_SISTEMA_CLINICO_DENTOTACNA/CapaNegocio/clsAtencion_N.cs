using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>
    /// Reglas de las atenciones (historia clínica). Registrar una atención de una cita
    /// deja esa cita como Atendida en la misma transacción.
    /// </summary>
    public class clsAtencion_N
    {
        private readonly clsAtencion_D objAtencion = new clsAtencion_D();

        /// <summary>Citas de hoy o anteriores del paciente que aún se pueden atender (la más reciente primero).</summary>
        public List<clsCita> mtdListarCitasPorAtender(int idPaciente)
        {
            List<clsCita> lista = new List<clsCita>();
            foreach (DataRow f in objAtencion.mtdListarCitasPorAtender(idPaciente, DateTime.Today).Rows)
            {
                lista.Add(new clsCita
                {
                    idCita = Convert.ToInt32(f["IdCita"]),
                    idPaciente = idPaciente,
                    fecha = Convert.ToDateTime(f["Fecha"]),
                    hora = (TimeSpan)f["Hora"],
                    idOdontologo = Convert.ToInt32(f["IdOdontologo"]),
                    odontologo = Convert.ToString(f["Odontologo"]),
                    idTratamiento = Convert.ToInt32(f["IdTratamiento"]),
                    tratamiento = Convert.ToString(f["Tratamiento"]),
                    piezaDental = Convert.ToString(f["PiezaDental"]),
                    estado = Convert.ToString(f["Estado"]),
                });
            }
            return lista;
        }

        /// <summary>
        /// Valida y registra la atención. Si <c>idCita</c> tiene valor, la cita queda como Atendida
        /// y la atención toma la fecha de la cita. Devuelve false con el motivo en <paramref name="mensaje"/>.
        /// </summary>
        public bool mtdRegistrarAtencion(clsAtencion a, out string mensaje)
        {
            a.motivo = Limpio(a.motivo);
            a.diagnostico = Limpio(a.diagnostico);
            a.procedimiento = Limpio(a.procedimiento);
            a.piezaDental = Limpio(a.piezaDental);

            if (a.idPaciente <= 0) mensaje = "Seleccione un paciente.";
            else if (a.idOdontologo <= 0) mensaje = "Seleccione el odontólogo que atendió.";
            else if (a.motivo == "") mensaje = "Ingrese el motivo de la atención.";
            else if (a.diagnostico == "") mensaje = "Ingrese el diagnóstico.";
            else if (a.motivo.Length > 200) mensaje = "El motivo admite como máximo 200 caracteres.";
            else if (a.diagnostico.Length > 300) mensaje = "El diagnóstico admite como máximo 300 caracteres.";
            else if (a.procedimiento.Length > 1000) mensaje = "El procedimiento admite como máximo 1000 caracteres.";
            else if (a.piezaDental != "" && !clsPaciente_N.EsPiezaFdi(a.piezaDental))
                mensaje = "La pieza dental debe ser un número FDI válido (11–48 permanentes, 51–85 temporales).";
            else if (a.fecha.Date > DateTime.Today) mensaje = "No se puede registrar una atención con fecha futura.";
            else mensaje = null;
            if (mensaje != null) return false;

            try
            {
                a.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
                a.idAtencion = objAtencion.mtdRegistrarAtencion(a);
            }
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                // La BD vuelve a validar la cita (ej. otro usuario ya la atendió o la canceló hace un instante).
                mensaje = ex.Message;
                return false;
            }
            mensaje = "";
            return true;
        }

        private static string Limpio(string s)
        {
            return (s ?? "").Trim();
        }
    }
}
