using System;
using System.Collections.Generic;

namespace CapaEntidad
{
    public class clsCobroQR
    {
        public int idPaciente { get; set; }
        public string paciente { get; set; }

        public string referencia { get; set; }

        public string link { get; set; }
        public decimal monto { get; set; }

        public string tipoPago { get; set; }
        public DateTime venceEn { get; set; }

        public List<clsPagoDetalle> Detalle { get; set; } = new List<clsPagoDetalle>();
    }

    public class clsEstadoCobro
    {
        public const string Aprobado = "approved";
        public const string Pendiente = "pending";
        public const string EnProceso = "in_process";
        public const string Rechazado = "rejected";
        public const string SinPago = "sin_pago";

        public string estado { get; set; } = SinPago;

        public string idPagoExterno { get; set; }

        public decimal montoPagado { get; set; }

        public string moneda { get; set; }

        public string medio { get; set; }

        public string numeroRecibo { get; set; }

        public string mensaje { get; set; }

        public bool EstaAprobado { get { return estado == Aprobado; } }
    }
}
