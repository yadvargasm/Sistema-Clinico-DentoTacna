using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    // capa de negocio de atenciones (historia clínica)
    public class clsAtencion_N
    {
        // objeto de la capa de datos para llamar a los procedimientos
        private readonly clsAtencion_D objAtencion = new clsAtencion_D();

        public List<clsCita> mtdListarCitasPorAtender(int idPaciente)
        {
            // obtiene las citas de hoy o anteriores del paciente que aún no se atienden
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

        public bool mtdRegistrarAtencion(clsAtencion a, out string mensaje)
        {
            // valida y registra la atención; la cita elegida queda como "Atendida"
            a.motivo = Limpio(a.motivo);
            a.diagnostico = Limpio(a.diagnostico);
            a.procedimiento = Limpio(a.procedimiento);
            a.piezaDental = Limpio(a.piezaDental);

            // validaciones: paciente, odontólogo, motivo, diagnóstico, pieza FDI y fecha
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
                // la BD guarda la atención y cambia la cita a Atendida en una sola transacción
                a.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;
                a.idAtencion = objAtencion.mtdRegistrarAtencion(a);
            }
            // la BD vuelve a validar la cita (por ejemplo, si otro usuario ya la atendió)
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                mensaje = ex.Message;
                return false;
            }
            mensaje = "";
            return true;
        }

        private static string Limpio(string s)
        {
            // quita espacios al inicio y al final (null pasa a "")
            return (s ?? "").Trim();
        }
    }
}
