using System;

namespace CapaEntidad
{
    // datos del paciente, tal como se guardan en la tabla Paciente
    public class clsPaciente
    {
        public int idPaciente { get; set; }
        public int? idUsuarioRegistro { get; set; }
        public string numeroHistoria { get; set; }
        public int idTipoDocumento { get; set; }
        public string numeroDocumento { get; set; }
        public DateTime? fechaVerificacionReniec { get; set; }
        public string nombres { get; set; }
        public string apellidos { get; set; }
        public DateTime? fechaNacimiento { get; set; }
        public string sexo { get; set; }
        public string telefono { get; set; }
        public string correo { get; set; }
        public string direccion { get; set; }
        public string motivoConsulta { get; set; }
        public int idPrograma { get; set; }
        public string programa { get; set; }
        public string nombreResponsable { get; set; }
        public string dniResponsable { get; set; }

        // datos de la anamnesis (antecedentes) que se muestran en la ficha
        public string anamnesisOtros { get; set; }
        public DateTime? fechaAnamnesis { get; set; }
        public string odontologoAnamnesis { get; set; }

        // nombre completo para mostrar: "Nombres Apellidos"
        public string NombreCompleto
        {
            get { return ((nombres ?? "") + " " + (apellidos ?? "")).Trim(); }
        }

        // nombre para listas ordenadas por apellido: "Apellidos, Nombres"
        public string ApellidosNombres
        {
            get { return (apellidos ?? "") + ", " + (nombres ?? ""); }
        }

        public int? Edad(DateTime hoy)
        {
            // calcula la edad a partir de la fecha de nacimiento
            if (fechaNacimiento == null) return null;
            DateTime nac = fechaNacimiento.Value.Date;
            int edad = hoy.Year - nac.Year;
            // si aún no cumple años este año, se resta uno
            if (hoy.Date < nac.AddYears(edad)) edad--;
            return edad;
        }

        public override string ToString()
        {
            // texto que se ve en los combos: nombre y número de historia
            return NombreCompleto + " — " + numeroHistoria;
        }
    }

    // tipos de documento (DNI, carnet de extranjería, pasaporte...)
    public class clsTipoDocumento
    {
        // id del DNI, que solo acepta números
        public const int DNI = 1;

        public int idTipoDocumento { get; set; }
        public string codigo { get; set; }
        public string nombre { get; set; }
        public int longitudMax { get; set; }

        public override string ToString() { return nombre; }
    }

    // programa de atención del paciente
    public class clsPrograma
    {
        public int idPrograma { get; set; }
        public string nombre { get; set; }

        public override string ToString() { return nombre; }
    }
}
