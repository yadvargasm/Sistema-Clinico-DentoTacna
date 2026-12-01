using System;
using System.Data;
using System.Data.SqlClient;

namespace CapaDatos
{
    public sealed class clsAcceso_D
    {
        /// <summary>Cuenta activa con ese usuario Y ese rol (null si no hay): la BD hace la validación del rol.</summary>
        public DataRow BuscarCredencial(string usuario, byte rol)
        {
            DataTable tabla = Consultar("dbo.USP_AccesoBuscar",
                new SqlParameter("@NombreUsuario", SqlDbType.NVarChar, 50) { Value = usuario },
                new SqlParameter("@IdRol", SqlDbType.TinyInt) { Value = rol });
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0];
        }

        /// <summary>Roles de dbo.Rol (IdRol, Nombre) para los combos.</summary>
        public DataTable ListarRoles()
        {
            return Consultar("dbo.USP_ListarRoles");
        }

        public bool RegistrarIngreso(int idUsuario, byte[] hash, byte rol)
        {
            DataTable tabla = Consultar("dbo.USP_AccesoRegistrar",
                new SqlParameter("@IdUsuario", SqlDbType.Int) { Value = idUsuario },
                new SqlParameter("@ClaveHash", SqlDbType.VarBinary, 32) { Value = hash },
                new SqlParameter("@IdRol", SqlDbType.TinyInt) { Value = rol });
            return (bool)tabla.Rows[0][0];
        }

        public DataTable ListarUsuarios(int actor)
        {
            return Consultar("dbo.USP_UsuariosParaAdministrar",
                new SqlParameter("@IdActor", SqlDbType.Int) { Value = actor });
        }

        public void CambiarEstado(int actor, byte entidad, int id, bool activo)
        {
            Consultar("dbo.USP_CambiarEstadoAdministrativo",
                new SqlParameter("@IdActor", SqlDbType.Int) { Value = actor },
                new SqlParameter("@Entidad", SqlDbType.TinyInt) { Value = entidad },
                new SqlParameter("@IdRegistro", SqlDbType.Int) { Value = id },
                new SqlParameter("@Activo", SqlDbType.Bit) { Value = activo });
        }

        public void GuardarUsuario(int actor, int? idUsuario, string usuario, string nombre, byte rol,
            int? idOdontologo, byte[] sal, byte[] hash, int iteraciones)
        {
            Consultar("dbo.USP_GuardarUsuario",
                new SqlParameter("@IdActor", SqlDbType.Int) { Value = actor },
                new SqlParameter("@IdUsuario", SqlDbType.Int) { Value = (object)idUsuario ?? DBNull.Value },
                new SqlParameter("@NombreUsuario", SqlDbType.NVarChar, 50) { Value = usuario },
                new SqlParameter("@NombreCompleto", SqlDbType.NVarChar, 120) { Value = nombre },
                new SqlParameter("@IdRol", SqlDbType.TinyInt) { Value = rol },
                new SqlParameter("@IdOdontologo", SqlDbType.Int) { Value = (object)idOdontologo ?? DBNull.Value },
                new SqlParameter("@Sal", SqlDbType.VarBinary, 16) { Value = (object)sal ?? DBNull.Value },
                new SqlParameter("@ClaveHash", SqlDbType.VarBinary, 32) { Value = (object)hash ?? DBNull.Value },
                new SqlParameter("@Iteraciones", SqlDbType.Int) { Value = iteraciones });
        }

        private static DataTable Consultar(string procedimiento, params SqlParameter[] parametros)
        {
            var conexion = new clsConexion();
            try
            {
                using (var comando = new SqlCommand(procedimiento, conexion.mtdAbrirConexion()))
                {
                    comando.CommandType = CommandType.StoredProcedure;
                    comando.Parameters.AddRange(parametros);
                    using (var lector = comando.ExecuteReader())
                    {
                        var tabla = new DataTable();
                        if (lector.FieldCount > 0)
                            tabla.Load(lector);
                        return tabla;
                    }
                }
            }
            finally
            {
                conexion.mtdCerrarConexion();
            }
        }
    }
}
