 using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    /// <summary>
    /// Abre y cierra la conexión a SQL Server.
    /// La cadena se lee de App.config (connectionStrings, nombre "DentoTacnaDB"),
    /// así cada integrante del grupo puede apuntar a su propio servidor sin tocar el código.
    /// </summary>
    public class clsConexion
    {
        public SqlConnection conexion = new SqlConnection("server=DESKTOP-BKJ5KNS; database=DentoTacnaDB; integrated security=true");

        public SqlConnection mtdAbrirConexion()
        {
            if (conexion.State == ConnectionState.Closed)
                conexion.Open();
            return conexion;
        }

        public SqlConnection mtdCerrarConexion()
        {
            if (conexion.State == ConnectionState.Open)
                conexion.Close();
            return conexion;
        }
    }
}

