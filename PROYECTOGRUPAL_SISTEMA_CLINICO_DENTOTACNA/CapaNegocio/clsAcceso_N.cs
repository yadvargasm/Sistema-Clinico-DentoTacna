using System;
using System.Collections.Generic;
using System.Data;
using System.Security.Cryptography;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    public enum RegistroAdministrativo : byte
    {
        Usuario = 1,
        Odontologo = 2,
        Tratamiento = 3
    }

    public sealed class clsAcceso_N
    {
        private const int Iteraciones = 600000;
        /// <summary>Largo mínimo de una contraseña nueva o cambiada (las cuentas existentes siguen entrando).</summary>
        public const int ClaveMinima = 8;
        private readonly clsAcceso_D datos = new clsAcceso_D();

        /// <summary>
        /// Doble validación del login: 1) la cuenta debe tener el <paramref name="rol"/> elegido en el combo
        /// (lo filtra USP_AccesoBuscar) y 2) la clave debe coincidir con su hash PBKDF2.
        /// Devuelve null si falla cualquiera de las dos, sin decir cuál (así no se revela qué usuarios existen).
        /// </summary>
        public SesionUsuario Validar(string usuario, string clave, RolUsuario rol)
        {
            if (string.IsNullOrWhiteSpace(usuario) || usuario.Length > 50 ||
                string.IsNullOrEmpty(clave) || clave.Length > 256 ||
                !Enum.IsDefined(typeof(RolUsuario), rol))
                return null;

            DataRow credencial = datos.BuscarCredencial(usuario, (byte)rol);
            byte[] sal = credencial == null ? new byte[16] : (byte[])credencial["Sal"];
            int iteraciones = credencial == null ? Iteraciones : (int)credencial["IteracionesClave"];
            byte[] hash = CalcularHash(clave, sal, iteraciones);

            if (credencial == null || !Iguales(hash, (byte[])credencial["ClaveHash"]))
                return null;

            int id = (int)credencial["IdUsuario"];
            byte rolCuenta = (byte)credencial["IdRol"];
            if (rolCuenta != (byte)rol || !datos.RegistrarIngreso(id, hash, rolCuenta))
                return null;

            return new SesionUsuario(id, (string)credencial["NombreUsuario"],
                (string)credencial["NombreCompleto"], (RolUsuario)rolCuenta, (string)credencial["Rol"]);
        }

        /// <summary>Roles de la BD (IdRol → nombre) para el combo del login.</summary>
        public List<KeyValuePair<RolUsuario, string>> ListarRoles()
        {
            var lista = new List<KeyValuePair<RolUsuario, string>>();
            foreach (DataRow f in datos.ListarRoles().Rows)
                lista.Add(new KeyValuePair<RolUsuario, string>((RolUsuario)Convert.ToByte(f["IdRol"]), Convert.ToString(f["Nombre"])));
            return lista;
        }

        public DataTable ListarUsuarios(SesionUsuario sesion)
        {
            ExigirRol(sesion, RolUsuario.Administrador);
            return datos.ListarUsuarios(sesion.IdUsuario);
        }

        public void CambiarEstado(SesionUsuario sesion, RegistroAdministrativo entidad, int id, bool activo)
        {
            ExigirRol(sesion, RolUsuario.Administrador);
            datos.CambiarEstado(sesion.IdUsuario, (byte)entidad, id, activo);
        }

        public void GuardarUsuario(SesionUsuario sesion, int? idUsuario, string usuario, string nombre,
            RolUsuario rol, int? idOdontologo, string clave)
        {
            ExigirRol(sesion, RolUsuario.Administrador);
            clave = clave ?? "";
            if (string.IsNullOrWhiteSpace(usuario) || usuario.Length > 50 ||
                string.IsNullOrWhiteSpace(nombre) || nombre.Length > 120)
                throw new ArgumentException("Completa el nombre y el usuario.");
            if ((!idUsuario.HasValue && string.IsNullOrEmpty(clave)) || clave.Length > 256)
                throw new ArgumentException("Escribe una contraseña válida.");
            // Clave vacía al editar = se conserva la actual. Si se escribe una, mínimo ClaveMinima caracteres.
            if (clave.Length > 0 && clave.Length < ClaveMinima)
                throw new ArgumentException("La contraseña debe tener al menos " + ClaveMinima + " caracteres.");

            byte[] sal = null, hash = null;
            if (clave.Length > 0)
            {
                sal = new byte[16];
                using (var generador = RandomNumberGenerator.Create())
                    generador.GetBytes(sal);
                hash = CalcularHash(clave, sal, Iteraciones);
            }
            datos.GuardarUsuario(sesion.IdUsuario, idUsuario, usuario, nombre, (byte)rol,
                idOdontologo, sal, hash, Iteraciones);
        }

        private static byte[] CalcularHash(string clave, byte[] sal, int iteraciones)
        {
            using (var derivador = new Rfc2898DeriveBytes(clave, sal, iteraciones, HashAlgorithmName.SHA256))
                return derivador.GetBytes(32);
        }

        private static void ExigirRol(SesionUsuario sesion, RolUsuario rol)
        {
            if (sesion == null || sesion.Rol != rol)
                throw new UnauthorizedAccessException("La cuenta no tiene permiso para esta operación.");
        }

        private static bool Iguales(byte[] calculado, byte[] esperado)
        {
            if (calculado.Length != esperado.Length)
                return false;
            int diferencia = 0;
            for (int i = 0; i < calculado.Length; i++)
                diferencia |= calculado[i] ^ esperado[i];
            return diferencia == 0;
        }
    }
}
