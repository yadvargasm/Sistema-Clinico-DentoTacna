using System;

namespace CapaEntidad
{
    /// <summary>
    /// Una fila del plan de tratamiento (tabla dbo.PlanTratamientoDetalle).
    /// "A cuenta" y "Saldo" no se guardan: salen de los pagos (vista vw_PlanSaldo).
    /// </summary>
    public class clsPlanDetalle
    {
        public int idPlanDetalle { get; set; }
        /// <summary>Quién la registró (dbo.Usuario); lo llena la Capa de Negocio con SesionUsuario.Actual.</summary>
        public int? idUsuarioRegistro { get; set; }
        public int idPlan { get; set; }
        public int idPaciente { get; set; }
        public int? idOdontologo { get; set; }
        public int idTratamiento { get; set; }
        /// <summary>null = aún sin fecha ("—").</summary>
        public DateTime? fecha { get; set; }
        public string piezaDental { get; set; }
        /// <summary>"Total": precio al momento de agregarlo.</summary>
        public decimal precio { get; set; }
        public bool firmaPaciente { get; set; }

        // Solo lectura (vienen de vw_PlanSaldo).
        public string odontologo { get; set; }
        public string tratamiento { get; set; }
        public decimal aCuenta { get; set; }
        public decimal saldo { get; set; }
        public string estado { get; set; }
    }
}
