using System;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    /// <summary>
    /// Acceso a datos del Asistente IA. Solo ejecuta los procedimientos USP_IA_*,
    /// que leen las vistas; el único que escribe es mtdRegistrarConsulta (historial del chat).
    /// </summary>
    public class clsAsistente_D
    {
        private readonly clsConexion conexion = new clsConexion();

        /// <summary>Columnas: IdCita, Hora, IdPaciente, NumeroHistoria, Paciente, Telefono, Tratamiento, Odontologo, IdEstadoCita, Estado, Recordatorio.</summary>
        public DataTable mtdCitasPorFecha(DateTime fecha, int? idEstadoCita)
        {
            SqlCommand cmd = CrearComando("USP_IA_CitasPorFecha");
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.Date;
            cmd.Parameters.Add("@IdEstadoCita", SqlDbType.TinyInt).Value = idEstadoCita.HasValue ? (object)idEstadoCita.Value : DBNull.Value;
            return Consultar(cmd);
        }

        /// <summary>Columnas: IdPaciente, NumeroHistoria, Paciente (máx. 10 filas).</summary>
        public DataTable mtdBuscarPaciente(string texto)
        {
            SqlCommand cmd = CrearComando("USP_IA_BuscarPaciente");
            cmd.Parameters.Add("@Texto", SqlDbType.NVarChar, 60).Value = texto;
            return Consultar(cmd);
        }

        /// <summary>Columnas: Tratamiento, PiezaDental, Fecha, Total, ACuenta, Saldo.</summary>
        public DataTable mtdSaldoPaciente(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_IA_SaldoPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        /// <summary>Columnas: IdPaciente, NumeroHistoria, Paciente, Total, TotalPagado, Saldo.</summary>
        public DataTable mtdPacientesConSaldo()
        {
            return Consultar(CrearComando("USP_IA_PacientesConSaldo"));
        }

        /// <summary>Columnas: Metodo, Pagos, Importe.</summary>
        public DataTable mtdCobrado(DateTime fecha)
        {
            SqlCommand cmd = CrearComando("USP_IA_Cobrado");
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.Date;
            return Consultar(cmd);
        }

        /// <summary>Columna: Alertas. Sin filas si el paciente no tiene alertas.</summary>
        public DataTable mtdAlertasPaciente(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_IA_AlertasPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        /// <summary>Columnas: Fecha, Odontologo, PiezaDental, Motivo, Diagnostico, Procedimiento. Sin filas si nunca se atendió.</summary>
        public DataTable mtdUltimaVisita(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_IA_UltimaVisita");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdCitasPorRango(DateTime desde, DateTime hasta, string odontologo)
        {
            SqlCommand cmd = CrearComando("USP_IA_CitasPorRango");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            cmd.Parameters.Add("@Odontologo", SqlDbType.NVarChar, 60).Value =
                string.IsNullOrWhiteSpace(odontologo) ? (object)DBNull.Value : odontologo.Trim();
            return Consultar(cmd);
        }

        public DataTable mtdCobradoPorRango(DateTime desde, DateTime hasta)
        {
            SqlCommand cmd = CrearComando("USP_IA_CobradoPorRango");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            return Consultar(cmd);
        }

        public DataTable mtdHistorialAtenciones(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_IA_HistorialAtenciones");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdPlanPaciente(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_IA_PlanPaciente");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdEstadisticas(DateTime desde, DateTime hasta)
        {
            SqlCommand cmd = CrearComando("USP_IA_Estadisticas");
            cmd.Parameters.Add("@Desde", SqlDbType.Date).Value = desde.Date;
            cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
            return Consultar(cmd);
        }

        /// <summary>Guarda la pregunta y la respuesta en dbo.ConsultaAsistente.</summary>
        public void mtdRegistrarConsulta(int idUsuario, string pregunta, string respuesta)
        {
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

        // ------------------------------------------------------------ Auxiliares

        private static SqlCommand CrearComando(string procedimiento)
        {
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private DataTable Consultar(SqlCommand cmd)
        {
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
