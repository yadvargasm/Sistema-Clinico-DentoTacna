using System;

namespace CapaEntidad
{
    // datos de una cita, tal como se guardan en la tabla Cita
    public class clsCita
    {
        public int idCita { get; set; }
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

        // datos que vienen de la vista vw_Citas para mostrar en la grilla
        public string numeroHistoria { get; set; }
        public string paciente { get; set; }
        public string telefono { get; set; }
        public string tratamiento { get; set; }
        public int duracionMin { get; set; }
        public string odontologo { get; set; }
        public string estado { get; set; }
        public string recordatorio { get; set; }

        // fecha y hora juntas de la cita
        public DateTime Inicio
        {
            get { return fecha.Date + hora; }
        }
    }

    // estados de una cita (Programada, Confirmada, Atendida, Cancelada...)
    public class clsEstadoCita
    {
        // ids fijos de los estados que se usan en las reglas
        public const int Programada = 1;
        public const int Atendida = 5;
        public const int Cancelada = 6;

        public int idEstadoCita { get; set; }
        public string nombre { get; set; }
        public bool ocupaHorario { get; set; }

        public override string ToString() { return nombre; }
    }
}
