namespace CapaEntidad
{
    public enum RolUsuario : byte
    {
        Administrador = 1,
        Recepcionista = 2,
        Odontologo = 3
    }

    public sealed class SesionUsuario
    {
        public int IdUsuario { get; }
        public string Usuario { get; }
        public string Nombre { get; }
        public RolUsuario Rol { get; }
        public string NombreRol { get; }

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
