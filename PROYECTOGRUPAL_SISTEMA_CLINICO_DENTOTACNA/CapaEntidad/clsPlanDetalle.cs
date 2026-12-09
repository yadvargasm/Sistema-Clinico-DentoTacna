using System;

namespace CapaEntidad
{
    // un tratamiento dentro del plan de tratamiento del paciente
    public class clsPlanDetalle
    {
        public int idPlanDetalle { get; set; }
        public int? idUsuarioRegistro { get; set; }
        public int idPlan { get; set; }
        public int idPaciente { get; set; }
        public int? idOdontologo { get; set; }
        public int idTratamiento { get; set; }
        public DateTime? fecha { get; set; }
        public string piezaDental { get; set; }
        public decimal precio { get; set; }
        public bool firmaPaciente { get; set; }

        // datos calculados que vienen de la vista: nombres, pagos y saldo
        public string odontologo { get; set; }
        public string tratamiento { get; set; }
        public decimal aCuenta { get; set; }
        public decimal saldo { get; set; }
        public string estado { get; set; }
    }
}
