using System;

namespace CapaEntidad
{
    /// <summary>Una atención de la historia clínica (tabla dbo.Atencion, pestaña "Evolución").</summary>
    public class clsAtencion
    {
        public int idAtencion { get; set; }
        /// <summary>Quién la registró (dbo.Usuario); lo llena la Capa de Negocio con SesionUsuario.Actual.</summary>
        public int? idUsuarioRegistro { get; set; }
        public int idPaciente { get; set; }
        public int idOdontologo { get; set; }
        /// <summary>Cita que se atendió (null si fue una atención sin cita).</summary>
        public int? idCita { get; set; }
        public DateTime fecha { get; set; }
        public string piezaDental { get; set; }
        public string motivo { get; set; }
        public string diagnostico { get; set; }
        public string procedimiento { get; set; }

        /// <summary>Nombre del odontólogo (viene de vw_Atenciones). Solo lectura.</summary>
        public string odontologo { get; set; }
    }
}
