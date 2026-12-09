using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    public class clsConexion
    {
        // declara el nombre de la cadena de conexion dentro de app config
        private const string NombreCadena = "DentoTacnaDB";
        private const string VariableConexion = "DENTOTACNA_CONEXION";
        private readonly SqlConnection conexion = new SqlConnection(ObtenerCadena());

        private static string ObtenerCadena()
        {
            // Si existe y contiene información, utiliza esa cadena de conexión.
            string cadenaVariable = Environment.GetEnvironmentVariable(VariableConexion);

            if (cadenaVariable != null && cadenaVariable.Trim() != "")
            {
                return cadenaVariable.Trim();
            }

            // Buscar la cadena de conexión en App.config
            ConnectionStringSettings cadena = ConfigurationManager.ConnectionStrings[NombreCadena];

            if (cadena == null)
            {
                throw new InvalidOperationException(
                    "Falta la cadena de conexión en App.config.");
            }

            if (cadena.ConnectionString.Trim() == "")
            {
                throw new InvalidOperationException(
                    "La cadena de conexión está vacía.");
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
