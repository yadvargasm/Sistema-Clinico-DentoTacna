using System;
using System.Collections.Generic;

namespace CapaEntidad
{
    public class clsPago
    {
        public int idPago { get; set; }

        public string numeroRecibo { get; set; }

        public int idPaciente { get; set; }

        public int idMetodoPago { get; set; }

        public string tipoPago { get; set; }

        public string numeroOperacion { get; set; }

        public decimal total { get; set; }

        public decimal montoRecibido { get; set; }

        public string referenciaPasarela { get; set; }
        public int? idUsuarioRegistro { get; set; }

        public List<clsPagoDetalle> Detalle { get; set; } = new List<clsPagoDetalle>();

        public TimeSpan hora { get; set; }

        public string paciente { get; set; }

        public string concepto { get; set; }

        public string tipo { get; set; }

        public string metodo { get; set; }
    }

    public class clsPagoDetalle
    {
        public int idPlanDetalle { get; set; }
        public decimal monto { get; set; }
    }

    public class clsCargoPendiente
    {
        public int idPlanDetalle { get; set; }
        public string tratamiento { get; set; }
        public string piezaDental { get; set; }
        public DateTime? fecha { get; set; }
        public decimal total { get; set; }
        public decimal aCuenta { get; set; }
        public decimal saldo { get; set; }
    }

    public class clsMetodoPago
    {
        public const int Efectivo = 1;
        public const int MercadoPago = 6;

        public int idMetodoPago { get; set; }
        public string nombre { get; set; }
        public bool requiereOperacion { get; set; }

        public override string ToString() { return nombre; }
    }
}
