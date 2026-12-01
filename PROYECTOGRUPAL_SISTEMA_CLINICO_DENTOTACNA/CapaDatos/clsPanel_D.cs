using System;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    /// <summary>Consultas del panel principal. Solo ejecuta procedimientos almacenados.</summary>
    public class clsPanel_D
    {
        private readonly clsConexion conexion = new clsConexion();

        public DataTable mtdIndicadores(DateTime hoy)
        {
            SqlCommand cmd = CrearComando("USP_PanelIndicadores");
            cmd.Parameters.Add("@Hoy", SqlDbType.Date).Value = hoy.Date;
            return Consultar(cmd);
        }

        public DataTable mtdResumenPaciente(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_ResumenPacientePanel");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        /// <summary>Guarda la fecha de envío del recordatorio; true si estaba pendiente.</summary>
        public bool mtdMarcarRecordatorioEnviado(int idCita)
        {
            SqlCommand cmd = CrearComando("USP_MarcarRecordatorioEnviado");
            cmd.Parameters.Add("@IdCita", SqlDbType.Int).Value = idCita;
            DataTable t = Consultar(cmd);
            return t.Rows.Count > 0 && Convert.ToInt32(t.Rows[0]["Marcadas"]) > 0;
        }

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
