using System;
using System.Data;
using System.Data.SqlClient;
using CapaEntidad;

namespace CapaDatos
{
    public class clsPago_D
    {
        private readonly clsConexion conexion = new clsConexion();

        public DataTable mtdListarMetodosPago()
        {
            return Consultar(CrearComando("USP_ListarMetodosPago"));
        }

        public DataTable mtdCargosPendientes(int idPaciente)
        {
            SqlCommand cmd = CrearComando("USP_CargosPendientes");
            cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = idPaciente;
            return Consultar(cmd);
        }

        public DataTable mtdPagosDelDia(DateTime fecha)
        {
            SqlCommand cmd = CrearComando("USP_PagosDelDia");
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = fecha.Date;
            return Consultar(cmd);
        }

        public int mtdRegistrarPago(clsPago p)
        {
            SqlConnection cn = conexion.mtdAbrirConexion();
            SqlTransaction transaccion = cn.BeginTransaction();
            try
            {
                // ---- 1. Cabecera ----
                SqlCommand cmd = new SqlCommand("USP_RegistrarPago", cn, transaccion);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = p.idPaciente;
                cmd.Parameters.Add("@IdMetodoPago", SqlDbType.TinyInt).Value = p.idMetodoPago;
                cmd.Parameters.Add("@TipoPago", SqlDbType.Char, 1).Value = p.tipoPago;
                cmd.Parameters.Add("@NumeroOperacion", SqlDbType.VarChar, 30).Value = Nulo(p.numeroOperacion);
                cmd.Parameters.Add("@Total", SqlDbType.Decimal).Value = p.total;
                cmd.Parameters.Add("@MontoRecibido", SqlDbType.Decimal).Value = p.montoRecibido;
                cmd.Parameters.Add("@ReferenciaPasarela", SqlDbType.VarChar, 64).Value = Nulo(p.referenciaPasarela);
                if (p.idUsuarioRegistro.HasValue)
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = p.idUsuarioRegistro.Value;
                else
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = DBNull.Value;

                SqlParameter paramIdPago = cmd.Parameters.Add("@IdPago", SqlDbType.Int);
                paramIdPago.Direction = ParameterDirection.Output;
                SqlParameter paramYaExistia = cmd.Parameters.Add("@YaExistia", SqlDbType.Bit);
                paramYaExistia.Direction = ParameterDirection.Output;

                cmd.ExecuteNonQuery();
                int idPago = Convert.ToInt32(paramIdPago.Value);
                bool yaExistia = Convert.ToBoolean(paramYaExistia.Value);

                if (!yaExistia)
                {
                    foreach (clsPagoDetalle d in p.Detalle)
                    {
                        SqlCommand cmdDetalle = new SqlCommand("USP_RegistrarPagoDetalle", cn, transaccion);
                        cmdDetalle.CommandType = CommandType.StoredProcedure;
                        cmdDetalle.Parameters.Add("@IdPago", SqlDbType.Int).Value = idPago;
                        cmdDetalle.Parameters.Add("@IdPlanDetalle", SqlDbType.Int).Value = d.idPlanDetalle;
                        cmdDetalle.Parameters.Add("@Monto", SqlDbType.Decimal).Value = d.monto;
                        cmdDetalle.ExecuteNonQuery();
                    }
                }

                transaccion.Commit();   
                return idPago;
            }
            catch
            {
                try
                {
                    transaccion.Rollback(); 
                }
                catch (InvalidOperationException)
                {
                   
                }
                throw; 
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }

        public void mtdRegistrarCobroPendiente(clsCobroQR cobro, int? idUsuario)
        {
            SqlConnection cn = conexion.mtdAbrirConexion();
            SqlTransaction transaccion = cn.BeginTransaction();
            try
            {
                SqlCommand cmd = new SqlCommand("USP_RegistrarCobroPendiente", cn, transaccion);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add("@Referencia", SqlDbType.VarChar, 64).Value = cobro.referencia;
                cmd.Parameters.Add("@IdPaciente", SqlDbType.Int).Value = cobro.idPaciente;
                cmd.Parameters.Add("@Monto", SqlDbType.Decimal).Value = cobro.monto;
                cmd.Parameters.Add("@TipoPago", SqlDbType.Char, 1).Value = cobro.tipoPago;
                if (idUsuario.HasValue)
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = idUsuario.Value;
                else
                    cmd.Parameters.Add("@IdUsuarioRegistro", SqlDbType.Int).Value = DBNull.Value;
                cmd.ExecuteNonQuery();

                foreach (clsPagoDetalle d in cobro.Detalle)
                {
                    SqlCommand cmdDetalle = new SqlCommand("USP_RegistrarCobroPendienteDetalle", cn, transaccion);
                    cmdDetalle.CommandType = CommandType.StoredProcedure;
                    cmdDetalle.Parameters.Add("@Referencia", SqlDbType.VarChar, 64).Value = cobro.referencia;
                    cmdDetalle.Parameters.Add("@IdPlanDetalle", SqlDbType.Int).Value = d.idPlanDetalle;
                    cmdDetalle.Parameters.Add("@Monto", SqlDbType.Decimal).Value = d.monto;
                    cmdDetalle.ExecuteNonQuery();
                }

                transaccion.Commit();
            }
            catch
            {
                try
                {
                    transaccion.Rollback();
                }
                catch (InvalidOperationException)
                {
                }
                throw;
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }

        private static object Nulo(string texto)
        {
            return string.IsNullOrWhiteSpace(texto) ? (object)DBNull.Value : texto.Trim();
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
