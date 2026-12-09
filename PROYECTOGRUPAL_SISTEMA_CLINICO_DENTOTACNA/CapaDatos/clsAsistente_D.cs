using System;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    // capa de datos del asistente IA: solo consulta (procedimientos USP_IA_*)
    public class clsAsistente_D
    {
        // conexión a la base de datos DentoTacnaDB
        private readonly clsConexion conexion = new clsConexion();

        public DataTable mtdCitasPorFecha(DateTime fecha, int? idEstadoCita)
        {
            // obtiene las citas de un día, opcionalmente de un solo estado
            SqlCommand cmd = CrearComando("USP_IA_CitasPorFecha");
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.Date;
            cmd.Parameters.Add("@IdEstadoCita", SqlDbType.TinyInt).Value = idEstadoCita.HasValue ? (object)idEstadoCita.Value : DBNull.Value;
            return Consultar(cmd);
        }

        public DataTable mtdBuscarPaciente(string texto)
        {
            // busca pacientes por nombre, historia o documento
            SqlCommand cmd = CrearComando("USP_IA_BuscarPaciente");
            cmd.Parameters.Add("@Texto", SqlDbType.NVarChar, 60).Value = texto;
            return Consultar(cmd);
        }

        public DataTable mtdSaldoPaciente(int idPaciente)
        {
            // obtiene lo que debe un paciente por cada tratamiento
            SqlCommand cmd = CrearComando("USP_IA_SaldoPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdPacientesConSaldo()
        {
            // obtiene los pacientes que tienen deuda pendiente
            return Consultar(CrearComando("USP_IA_PacientesConSaldo"));
        }

        public DataTable mtdCobrado(DateTime fecha)
        {
            // obtiene lo cobrado en un día, agrupado por método de pago
            SqlCommand cmd = CrearComando("USP_IA_Cobrado");
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.Date;
            return Consultar(cmd);
        }

        public DataTable mtdAlertasPaciente(int idPaciente)
        {
            // obtiene las alertas médicas del paciente (alergias, enfermedades)
            SqlCommand cmd = CrearComando("USP_IA_AlertasPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdUltimaVisita(int idPaciente)
        {
            // obtiene la última atención del paciente
            SqlCommand cmd = CrearComando("USP_IA_UltimaVisita");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdCitasPorRango(DateTime desde, DateTime hasta, string odontologo)
        {
            // obtiene las citas entre dos fechas, opcionalmente de un odontólogo
            SqlCommand cmd = CrearComando("USP_IA_CitasPorRango");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            cmd.Parameters.Add("@Odontologo", SqlDbType.NVarChar, 60).Value =
                string.IsNullOrWhiteSpace(odontologo) ? (object)DBNull.Value : odontologo.Trim();
            return Consultar(cmd);
        }

        public DataTable mtdCobradoPorRango(DateTime desde, DateTime hasta)
        {
            // obtiene lo cobrado entre dos fechas
            SqlCommand cmd = CrearComando("USP_IA_CobradoPorRango");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            return Consultar(cmd);
        }

        public DataTable mtdHistorialAtenciones(int idPaciente)
        {
            // obtiene las últimas 10 atenciones del paciente
            SqlCommand cmd = CrearComando("USP_IA_HistorialAtenciones");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdPlanPaciente(int idPaciente)
        {
            // obtiene el plan de tratamiento del paciente
            SqlCommand cmd = CrearComando("USP_IA_PlanPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdEstadisticas(DateTime desde, DateTime hasta)
        {
            // obtiene un resumen del período: citas, tratamientos, cobros y pacientes nuevos
            SqlCommand cmd = CrearComando("USP_IA_Estadisticas");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            return Consultar(cmd);
        }

        public void mtdRegistrarConsulta(int idUsuario, string pregunta, string respuesta)
        {
            // guarda la pregunta y la respuesta en el historial del chat
            using (SqlCommand cmd = CrearComando("USP_IA_RegistrarConsulta"))
            {
                try
                {
                    cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = idUsuario;
                    cmd.Parameters.Add("@Pregunta", SqlDbType.NVarChar, 1000).Value = pregunta;
                    cmd.Parameters.Add("@Respuesta", SqlDbType.NVarChar, -1).Value =
                        respuesta == null ? (object)DBNull.Value : respuesta;
                    cmd.Connection = conexion.mtdAbrirConexion();
                    cmd.ExecuteNonQuery();
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        private static SqlCommand CrearComando(string procedimiento)
        {
            // crea el comando para ejecutar un procedimiento almacenado
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private DataTable Consultar(SqlCommand cmd)
        {
            // ejecuta una consulta y devuelve el resultado en una tabla
            using (cmd)
            {
                DataTable tabla = new DataTable();
                try
                {
                    cmd.Connection = conexion.mtdAbrirConexion();
                    using (SqlDataReader leer = cmd.ExecuteReader())
                    {
                        tabla.Load(leer);
                    }
                    return tabla;
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }
    }
}
