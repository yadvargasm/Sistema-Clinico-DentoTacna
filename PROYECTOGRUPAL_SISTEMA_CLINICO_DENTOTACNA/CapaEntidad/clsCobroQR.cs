using System;
using System.Collections.Generic;

namespace CapaEntidad
{
    /// <summary>
    /// Un cobro en línea que se pidió a Mercado Pago y todavía no se guarda en la BD.
    /// Se guarda en dbo.Pago recién cuando Mercado Pago dice que el pago está aprobado.
    /// </summary>
    public class clsCobroQR
    {
        public int idPaciente { get; set; }
        public string paciente { get; set; }
        /// <summary>Código propio que viaja a Mercado Pago (external_reference). Con él se busca el pago.</summary>
        public string referencia { get; set; }
        /// <summary>Link de pago (init_point). Es lo que se convierte en QR.</summary>
        public string link { get; set; }
        public decimal monto { get; set; }
        /// <summary>"T" si cubre todo el saldo de los cargos elegidos, "C" si es a cuenta.</summary>
        public string tipoPago { get; set; }
        public DateTime venceEn { get; set; }
        /// <summary>A qué filas del plan se aplicará el pago cuando se apruebe.</summary>
        public List<clsPagoDetalle> Detalle { get; set; } = new List<clsPagoDetalle>();
    }

    /// <summary>Cómo está el pago en Mercado Pago (respuesta de cada consulta).</summary>
    public class clsEstadoCobro
    {
        public const string Aprobado = "approved";
        public const string Pendiente = "pending";
        public const string EnProceso = "in_process";
        public const string Rechazado = "rejected";
        /// <summary>Todavía nadie escaneó/pagó: Mercado Pago no tiene ningún pago con esa referencia.</summary>
        public const string SinPago = "sin_pago";

        public string estado { get; set; } = SinPago;
        /// <summary>Id del pago en Mercado Pago (se guarda como N.° de operación).</summary>
        public string idPagoExterno { get; set; }
        public decimal montoPagado { get; set; }
        public string moneda { get; set; }
        /// <summary>Ej. "yape", "visa", "master".</summary>
        public string medio { get; set; }

        /// <summary>Lo llena la Capa de Negocio cuando ya guardó el pago en la BD (R-000123).</summary>
        public string numeroRecibo { get; set; }
        /// <summary>Texto para mostrar en la ventana del QR (ej. "El pago fue rechazado").</summary>
        public string mensaje { get; set; }

        public bool EstaAprobado { get { return estado == Aprobado; } }
    }
}
