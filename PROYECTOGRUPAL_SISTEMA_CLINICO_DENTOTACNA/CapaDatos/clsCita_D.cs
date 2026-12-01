using System;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    /// <summary>Acceso a dbo.Cita. Solo ejecuta procedimientos almacenados; las reglas van en CapaNegocio.</summary>
    public class clsCita_D
    {
        private readonly clsConexion conexion = new clsConexion();

        /// <summary>Filtros opcionales: null = sin filtrar.</summary>
        public DataTable mtdListarCitas(DateTime? fecha, int? idOdontologo, int? idEstadoCita)
        {
            using (SqlCommand cmd = CrearComando("USP_ListarCitas"))
            {
                cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.HasValue ? (object)fecha.Value.Date : DBNull.Value;
                cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = idOdontologo.HasValue ? (object)idOdontologo.Value : DBNull.Value;
                cmd.Parameters.Add("@IdEstadoCita", SqlDbType.TinyInt).Value = idEstadoCita.HasValue ? (object)idEstadoCita.Value : DBNull.Value;
                return Consultar(cmd);
            }
        }

        public DataTable mtdListarEstadosCita()
        {
            using (SqlCommand cmd = CrearComando("USP_ListarEstadosCita"))
            {
                return Consultar(cmd);
            }
        }

        /// <summary>Primera cita que se cruza con el horario de <paramref name="c"/>; tabla vacía si está libre.</summary>
        public DataTable mtdBuscarCruce(clsCita c)
        {
            using (SqlCommand cmd = CrearComando("USP_BuscarCruceCita"))
            {
                cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = c.idCita > 0 ? (object)c.idCita : DBNull.Value;
                cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = c.idPaciente;
                cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = c.idOdontologo;
                cmd.Parameters.Add("@IdTratamiento", SqlDbType.Int).Value = c.idTratamiento;
                cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = c.fecha.Date;
                cmd.Parameters.Add("@Hora", SqlDbType.Time).Value = c.hora;
                return Consultar(cmd);
            }
        }

        /// <summary>Inserta la cita y devuelve el N.° generado.</summary>
        public int mtdRegistrarCita(clsCita c)
        {
            using (SqlCommand cmd = CrearComando("USP_RegistrarCita"))
            {
                try
                {
                    AgregarParametros(cmd, c);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = c.idUsuarioRegistro.HasValue ? (object)c.idUsuarioRegistro.Value : DBNull.Value;
                    SqlParameter id = cmd.Parameters.Add("@IdCita", SqlDbType.Int);
                    id.Direction = ParameterDirection.Output;
                    cmd.Connection = conexion.mtdAbrirConexion();
                    cmd.ExecuteNonQuery();
                    return Convert.ToInt32(id.Value);
                }
                finally
                {
                    conexion.mtdCerrarConexion();
                }
            }
        }

        public void mtdActualizarCita(clsCita c)
        {
            using (SqlCommand cmd = CrearComando("USP_ActualizarCita"))
            {
                cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = c.idCita;
                AgregarParametros(cmd, c);
                Ejecutar(cmd);
            }
        }

        public void mtdCancelarCita(int idCita)
        {
            using (SqlCommand cmd = CrearComando("USP_CancelarCita"))
            {
                cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = idCita;
                Ejecutar(cmd);
            }
        }

        // ------------------------------------------------------------ Auxiliares

        private static SqlCommand CrearComando(string procedimiento)
        {
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private DataTable Consultar(SqlCommand cmd)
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

        private void Ejecutar(SqlCommand cmd)
        {
            try
            {
                cmd.Connection = conexion.mtdAbrirConexion();
                cmd.ExecuteNonQuery();
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }

        private static void AgregarParametros(SqlCommand cmd, clsCita c)
        {
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = c.idPaciente;
            cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = c.idOdontologo;
            cmd.Parameters.Add("@IdTratamiento", SqlDbType.Int).Value = c.idTratamiento;
            cmd.Parameters.Add("@PiezaDental", SqlDbType.VarChar, 10).Value = Nulo(c.piezaDental);
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = c.fecha.Date;
            cmd.Parameters.Add("@Hora", SqlDbType.Time).Value = c.hora;
            cmd.Parameters.Add("@IdEstadoCita", SqlDbType.TinyInt).Value = c.idEstadoCita;
            cmd.Parameters.Add("@Observaciones", SqlDbType.NVarChar, 500).Value = Nulo(c.observaciones);
            cmd.Parameters.Add("@RecordarDiaAntes", SqlDbType.Bit).Value = c.recordarDiaAntes;
            cmd.Parameters.Add("@MostrarEnPanel", SqlDbType.Bit).Value = c.mostrarEnPanel;
        }

        private static object Nulo(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor;
        }
    }
}
