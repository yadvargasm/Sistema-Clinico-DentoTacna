using System;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    /// <summary>Acceso a dbo.Atencion. Solo ejecuta procedimientos almacenados; las reglas van en CapaNegocio.</summary>
    public class clsAtencion_D
    {
        private readonly clsConexion conexion = new clsConexion();

        /// <summary>Citas del paciente hasta <paramref name="hasta"/> que aún no se atendieron ni se cancelaron.</summary>
        public DataTable mtdListarCitasPorAtender(int idPaciente, DateTime hasta)
        {
            using (SqlCommand cmd = CrearComando("USP_ListarCitasPorAtender"))
            {
                try
                {
                    cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
                    cmd.Parameters.Add("@Hasta", SqlDbType.Date).Value = hasta.Date;
                    cmd.Connection = conexion.mtdAbrirConexion();
                    DataTable tabla = new DataTable();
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

        /// <summary>Inserta la atención (y deja la cita como Atendida si tiene una) y devuelve su Id.</summary>
        public int mtdRegistrarAtencion(clsAtencion a)
        {
            using (SqlCommand cmd = CrearComando("USP_RegistrarAtencion"))
            {
                try
                {
                    cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = a.idPaciente;
                    cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Value = a.idOdontologo;
                    cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = a.idCita.HasValue ? (object)a.idCita.Value : DBNull.Value;
                    cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = a.fecha.Date;
                    cmd.Parameters.Add("@PiezaDental", SqlDbType.VarChar, 10).Value = Nulo(a.piezaDental);
                    cmd.Parameters.Add("@Motivo", SqlDbType.NVarChar, 200).Value = a.motivo;
                    cmd.Parameters.Add("@Diagnostico", SqlDbType.NVarChar, 300).Value = a.diagnostico;
                    cmd.Parameters.Add("@Procedimiento", SqlDbType.NVarChar, 1000).Value = Nulo(a.procedimiento);
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = a.idUsuarioRegistro.HasValue ? (object)a.idUsuarioRegistro.Value : DBNull.Value;
                    SqlParameter id = cmd.Parameters.Add("@IdAtencion", SqlDbType.Int);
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

        private static SqlCommand CrearComando(string procedimiento)
        {
            return new SqlCommand(procedimiento) { CommandType = CommandType.StoredProcedure };
        }

        private static object Nulo(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
        }
    }
}
