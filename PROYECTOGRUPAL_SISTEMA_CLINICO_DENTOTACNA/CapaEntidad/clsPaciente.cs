using System;

namespace CapaEntidad
{
    /// <summary>Un paciente (tabla dbo.Paciente).</summary>
    public class clsPaciente
    {
        public int idPaciente { get; set; }
        /// <summary>Quién lo registró (dbo.Usuario); lo llena la Capa de Negocio con SesionUsuario.Actual.</summary>
        public int? idUsuarioRegistro { get; set; }
        /// <summary>HC-00001... lo calcula la BD. Solo lectura.</summary>
        public string numeroHistoria { get; set; }
        public int idTipoDocumento { get; set; }
        public string numeroDocumento { get; set; }
        /// <summary>Fecha en que se verificó con RENIEC (null = sin verificar). Solo lectura.</summary>
        public DateTime? fechaVerificacionReniec { get; set; }
        public string nombres { get; set; }
        public string apellidos { get; set; }
        public DateTime? fechaNacimiento { get; set; }
        /// <summary>"F", "M" o null.</summary>
        public string sexo { get; set; }
        public string telefono { get; set; }
        public string correo { get; set; }
        public string direccion { get; set; }
        public string motivoConsulta { get; set; }
        public int idPrograma { get; set; }
        /// <summary>Nombre del programa (viene del JOIN). Solo lectura.</summary>
        public string programa { get; set; }
        /// <summary>Responsable legal: solo para menores de edad.</summary>
        public string nombreResponsable { get; set; }
        public string dniResponsable { get; set; }

        // Anamnesis (cabecera)
        public string anamnesisOtros { get; set; }
        public DateTime? fechaAnamnesis { get; set; }
        public string odontologoAnamnesis { get; set; }

        public string NombreCompleto
        {
            get { return ((nombres ?? "") + " " + (apellidos ?? "")).Trim(); }
        }

        /// <summary>"Castillo Ugarte, María Elena" (como en la lista de pacientes).</summary>
        public string ApellidosNombres
        {
            get { return (apellidos ?? "") + ", " + (nombres ?? ""); }
        }

        /// <summary>Edad en años cumplidos a <paramref name="hoy"/> (null si no hay fecha de nacimiento).</summary>
        public int? Edad(DateTime hoy)
        {
            if (fechaNacimiento == null) return null;
            DateTime nac = fechaNacimiento.Value.Date;
            int edad = hoy.Year - nac.Year;
            if (hoy.Date < nac.AddYears(edad)) edad--;
            return edad;
        }

        /// <summary>Texto para los combos: "María Elena Castillo Ugarte — HC-00482".</summary>
        public override string ToString()
        {
            return NombreCompleto + " — " + numeroHistoria;
        }
    }

    /// <summary>DNI, RUT (Chile), Carnet de extranjería, Pasaporte (tabla dbo.TipoDocumento).</summary>
    public class clsTipoDocumento
    {
        public const int DNI = 1;

        public int idTipoDocumento { get; set; }
        public string codigo { get; set; }
        public string nombre { get; set; }
        public int longitudMax { get; set; }

        public override string ToString() { return nombre; }
    }

    /// <summary>General, Ortodoncia, Implantes (tabla dbo.Programa).</summary>
    public class clsPrograma
    {
        public int idPrograma { get; set; }
        public string nombre { get; set; }

        public override string ToString() { return nombre; }
    }
}
