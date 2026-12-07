using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    public class clsConexion
    {
        private const string NombreCadena = "DentoTacnaDB";

        private readonly SqlConnection conexion =
            new SqlConnection(ObtenerCadena());

        private const string VariableConexion = "DENTOTACNA_CONEXION";

        private static string ObtenerCadena()
        {
            string cadenaVariable = Environment.GetEnvironmentVariable(VariableConexion);
            if (!string.IsNullOrWhiteSpace(cadenaVariable))
            {
                return cadenaVariable.Trim();
            }

            ConnectionStringSettings cadena =
                ConfigurationManager.ConnectionStrings[NombreCadena];

            if (cadena == null || string.IsNullOrWhiteSpace(cadena.ConnectionString))
            {
                throw new InvalidOperationException(
                    "Falta la cadena de conexión en App.config.");
            }

            return cadena.ConnectionString;
        }

        public SqlConnection mtdAbrirConexion()
        {
            if (conexion.State != ConnectionState.Open)
            {
                conexion.Open();
            }

            return conexion;
        }

        public SqlConnection mtdCerrarConexion()
        {
            if (conexion.State != ConnectionState.Closed)
            {
                conexion.Close();
            }

            return conexion;
        }
    }
}
