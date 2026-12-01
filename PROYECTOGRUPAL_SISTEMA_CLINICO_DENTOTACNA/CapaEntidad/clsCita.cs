using System;

namespace CapaEntidad
{
    /// <summary>Una cita de la agenda (tabla dbo.Cita; al listar trae también los nombres de vw_Citas).</summary>
    public class clsCita
    {
        public int idCita { get; set; }
        /// <summary>Quién la registró (dbo.Usuario); lo llena la Capa de Negocio con SesionUsuario.Actual.</summary>
        public int? idUsuarioRegistro { get; set; }
        public int idPaciente { get; set; }
        public int idOdontologo { get; set; }
        public int idTratamiento { get; set; }
        public string piezaDental { get; set; }
        public DateTime fecha { get; set; }
        public TimeSpan hora { get; set; }
        public int idEstadoCita { get; set; }
        public string observaciones { get; set; }
        public bool recordarDiaAntes { get; set; }
        public bool mostrarEnPanel { get; set; }

        // Solo lectura (vienen del JOIN al listar).
        public string numeroHistoria { get; set; }
        public string paciente { get; set; }
        public string telefono { get; set; }
        public string tratamiento { get; set; }
        public int duracionMin { get; set; }
        public string odontologo { get; set; }
        public string estado { get; set; }
        /// <summary>"Pendiente", "Enviado" o "No aplica".</summary>
        public string recordatorio { get; set; }

        /// <summary>Fecha y hora juntas.</summary>
        public DateTime Inicio
        {
            get { return fecha.Date + hora; }
        }
    }

    /// <summary>Un estado de cita (tabla dbo.EstadoCita).</summary>
    public class clsEstadoCita
    {
        public const int Programada = 1;
        public const int Atendida = 5;
        public const int Cancelada = 6;

        public int idEstadoCita { get; set; }
        public string nombre { get; set; }
        /// <summary>false = la cita libera el horario (Cancelada).</summary>
        public bool ocupaHorario { get; set; }

        public override string ToString() { return nombre; }
    }
}
