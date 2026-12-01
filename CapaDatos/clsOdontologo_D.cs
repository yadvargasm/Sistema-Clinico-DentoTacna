using CapaEntidad;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaDatos
{
    public class clsOdontologo_D
    {
        clsConexion conexion = new clsConexion();
        public DataTable mtdListarOdontologos()
        {
            SqlCommand cmd = new SqlCommand();
            DataTable tabla = new DataTable();
            SqlDataReader leer = null;
            try
            {
                cmd.Connection = conexion.mtdAbrirConexion();
                cmd.CommandText = "USP_ListarOdontologos";
                cmd.CommandType = CommandType.StoredProcedure;
                leer = cmd.ExecuteReader();
                tabla.Load(leer);
                return tabla;
            }
            finally
            {
                if (leer != null)
                {
                    leer.Close();
                }
                cmd.Dispose();
                conexion.mtdCerrarConexion();
            }
        }
        
        public void mtdRegistrarOdontologo(clsOdontologo odontologo)
        {
            SqlCommand cmd = new SqlCommand();
            try
            {
                cmd.Connection = conexion.mtdAbrirConexion();
                cmd.CommandText = "USP_RegistrarOdontologo";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@nombres", odontologo.nombres);
                cmd.Parameters.AddWithValue("@apellidos", odontologo.apellidos);
                cmd.Parameters.AddWithValue("@NumeroCOP", odontologo.numeroCOP);
                cmd.Parameters.AddWithValue("@telefono", (object)odontologo.telefono ?? DBNull.Value);
                cmd.Parameters.Add("@IdEspecialidad", SqlDbType.TinyInt).Value = odontologo.idEspecialidad;
                cmd.Parameters.Add("@IdOdontologo", SqlDbType.Int).Direction = ParameterDirection.Output;
                cmd.ExecuteNonQuery();
            }
            finally
            {
                cmd.Dispose();
                conexion.mtdCerrarConexion();
            }
        }
        public void mtdActualizarOdontologo(clsOdontologo odontologo)
        {
            SqlCommand cmd = new SqlCommand();
            try
            {
                cmd.Connection = conexion.mtdAbrirConexion();
                cmd.CommandText = "USP_ActualizarOdontologo";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@idOdontologo", odontologo.idOdontologo);
                cmd.Parameters.AddWithValue("@nombres", odontologo.nombres);
                cmd.Parameters.AddWithValue("@apellidos", odontologo.apellidos);
                cmd.Parameters.AddWithValue("@NumeroCOP", odontologo.numeroCOP);
                cmd.Parameters.AddWithValue("@telefono", (object)odontologo.telefono ?? DBNull.Value);
                cmd.Parameters.Add("@IdEspecialidad", SqlDbType.TinyInt).Value = odontologo.idEspecialidad;
                cmd.Parameters.Add("@MantenerCorreo", SqlDbType.Bit).Value = true;
                cmd.ExecuteNonQuery();
            }
            finally
            {
                cmd.Dispose();
                conexion.mtdCerrarConexion();
            }
        }
        public void mtdEliminarOdontologo(int idOdontologo)
        {
            SqlCommand cmd = new SqlCommand();
            try
            {
                cmd.Connection = conexion.mtdAbrirConexion();
                cmd.CommandText = "USP_DesactivarOdontologo";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@idOdontologo", idOdontologo);
                cmd.ExecuteNonQuery();

            }
            finally
            {
                cmd.Dispose();
                conexion.mtdCerrarConexion();
            }
        }
    }
}
