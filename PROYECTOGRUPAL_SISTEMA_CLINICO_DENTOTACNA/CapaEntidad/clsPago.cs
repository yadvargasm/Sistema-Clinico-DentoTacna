using System;
using System.Collections.Generic;

namespace CapaEntidad
{
    /// <summary>Un recibo de pago (tabla dbo.Pago). Puede cubrir varias filas del plan (ver Detalle).</summary>
    public class clsPago
    {
        public int idPago { get; set; }
        /// <summary>R-000001... lo calcula la BD. Solo lectura.</summary>
        public string numeroRecibo { get; set; }
        public int idPaciente { get; set; }
        public int idMetodoPago { get; set; }
        /// <summary>"T" = pago total, "C" = a cuenta (parcial).</summary>
        public string tipoPago { get; set; }
        /// <summary>Yape/Plin/transferencia/voucher; en Mercado Pago, el Id del pago allá.</summary>
        public string numeroOperacion { get; set; }
        /// <summary>Lo que se aplica al plan (suma del detalle). Lo calcula la Capa de Negocio.</summary>
        public decimal total { get; set; }
        /// <summary>Lo que entregó el paciente. Solo en efectivo puede ser mayor (vuelto).</summary>
        public decimal montoRecibido { get; set; }
        /// <summary>Código con el que se pidió el cobro a la pasarela (null si fue a mano).</summary>
        public string referenciaPasarela { get; set; }
        public int? idUsuarioRegistro { get; set; }

        public List<clsPagoDetalle> Detalle { get; set; } = new List<clsPagoDetalle>();

        // Solo lectura (vienen de vw_Pagos al listar).
        public TimeSpan hora { get; set; }
        public string paciente { get; set; }
        public string concepto { get; set; }
        /// <summary>"Total" o "A cuenta".</summary>
        public string tipo { get; set; }
        public string metodo { get; set; }
    }

    /// <summary>Cuánto de un pago se aplica a una fila del plan (tabla dbo.PagoDetalle).</summary>
    public class clsPagoDetalle
    {
        public int idPlanDetalle { get; set; }
        public decimal monto { get; set; }
    }

    /// <summary>Una fila del plan de tratamiento que todavía tiene saldo (de vw_PlanSaldo).</summary>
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

    /// <summary>Un método de pago (tabla dbo.MetodoPago).</summary>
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
