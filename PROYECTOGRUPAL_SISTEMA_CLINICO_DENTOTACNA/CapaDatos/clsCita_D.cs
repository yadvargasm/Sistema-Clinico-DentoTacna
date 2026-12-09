using System;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    // capa de datos de citas: solo llama a los procedimientos almacenados
    public class clsCita_D
    {
        // conexión a la base de datos DentoTacnaDB
        private readonly clsConexion conexion = new clsConexion();

        public DataTable mtdListarCitas(DateTime? fecha, int? idOdontologo, int? idEstadoCita)
        {
            // obtiene las citas filtrando por fecha, odontólogo y estado (null = sin filtro)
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
            // obtiene la lista de estados de cita para los combos
            using (SqlCommand cmd = CrearComando("USP_ListarEstadosCita"))
            {
                return Consultar(cmd);
            }
        }

        public DataTable mtdBuscarCruce(clsCita c)
        {
            // busca si la cita se cruza con otra del mismo odontólogo o paciente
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

        public int mtdRegistrarCita(clsCita c)
        {
            // registra una cita nueva y devuelve el número generado
            using (SqlCommand cmd = CrearComando("USP_RegistrarCita"))
            {
                try
                {
                    AgregarParametros(cmd, c);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = c.idUsuarioRegistro.HasValue ? (object)c.idUsuarioRegistro.Value : DBNull.Value;
                    // parámetro de salida donde la BD devuelve el id de la cita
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
            // guarda los cambios de una cita existente
            using (SqlCommand cmd = CrearComando("USP_ActualizarCita"))
            {
                cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = c.idCita;
                AgregarParametros(cmd, c);
                Ejecutar(cmd);
            }
        }

        public void mtdCancelarCita(int idCita)
        {
            // cancela la cita (no se borra, queda en el historial)
            using (SqlCommand cmd = CrearComando("USP_CancelarCita"))
            {
                cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = idCita;
                Ejecutar(cmd);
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
            // ejecuta un procedimiento que no devuelve filas (actualizar, cancelar)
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
            // envía los datos de la cita como parámetros del procedimiento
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
            // si el texto está vacío se guarda NULL en la BD
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor;
        }
    }
}
