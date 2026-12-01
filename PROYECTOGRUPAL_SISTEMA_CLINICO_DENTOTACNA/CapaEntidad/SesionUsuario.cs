namespace CapaEntidad
{
    /// <summary>Roles de dbo.Rol (los Id coinciden con la tabla).</summary>
    public enum RolUsuario : byte
    {
        Administrador = 1,
        Recepcionista = 2,
        Odontologo = 3
    }

    /// <summary>Usuario que inició sesión (lo crea CapaNegocio.clsAcceso_N al validar la clave).</summary>
    public sealed class SesionUsuario
    {
        public int IdUsuario { get; }
        public string Usuario { get; }
        public string Nombre { get; }
        public RolUsuario Rol { get; }
        public string NombreRol { get; }

        /// <summary>
        /// Sesión abierta en esta ejecución de la app (null = nadie ingresó).
        /// La fija frmLogin al ingresar y la limpia al cerrar sesión; la Capa de Negocio
        /// la usa para guardar IdUsuarioRegistro (quién registró cada cita, paciente, atención…).
        /// </summary>
        public static SesionUsuario Actual { get; set; }

        public SesionUsuario(int idUsuario, string usuario, string nombre, RolUsuario rol, string nombreRol)
        {
            IdUsuario = idUsuario;
            Usuario = usuario;
            Nombre = nombre;
            Rol = rol;
            NombreRol = nombreRol;
        }
    }
}
