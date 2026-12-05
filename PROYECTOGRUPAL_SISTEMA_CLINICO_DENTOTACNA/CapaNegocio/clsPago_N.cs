using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>
    /// Reglas de negocio de los pagos. El formulario solo habla con esta clase.
    ///   - Cobro a mano (efectivo, Yape con N.° de operación...): mtdRegistrarPago.
    ///   - Cobro con QR de Mercado Pago: mtdIniciarCobroQR + mtdVerificarCobroQR.
    /// </summary>
    public class clsPago_N
    {
        /// <summary>Tiempo que el QR sirve para pagar.</summary>
        public const int MinutosQR = 15;

        private readonly clsPago_D objPago = new clsPago_D();
        private readonly clsMercadoPago mercadoPago = new clsMercadoPago();

        // ===================== Consultas =====================

        /// <summary>Métodos para el cobro a mano (sin "Mercado Pago": ese solo lo usa el botón del QR).</summary>
        public List<clsMetodoPago> mtdListarMetodosManuales()
        {
            List<clsMetodoPago> lista = new List<clsMetodoPago>();
            foreach (DataRow f in objPago.mtdListarMetodosPago().Rows)
            {
                clsMetodoPago m = new clsMetodoPago();
                m.idMetodoPago = Convert.ToInt32(f["IdMetodoPago"]);
                m.nombre = Convert.ToString(f["Nombre"]);
                m.requiereOperacion = Convert.ToBoolean(f["RequiereOperacion"]);

                if (m.idMetodoPago != clsMetodoPago.MercadoPago)
                {
                    lista.Add(m);
                }
            }
            return lista;
        }

        public List<clsCargoPendiente> mtdCargosPendientes(int idPaciente)
        {
            List<clsCargoPendiente> lista = new List<clsCargoPendiente>();
            foreach (DataRow f in objPago.mtdCargosPendientes(idPaciente).Rows)
            {
                clsCargoPendiente c = new clsCargoPendiente();
                c.idPlanDetalle = Convert.ToInt32(f["IdPlanDetalle"]);
                c.tratamiento = Convert.ToString(f["Tratamiento"]);
                c.piezaDental = Convert.ToString(f["PiezaDental"]);
                if (f["Fecha"] != DBNull.Value)
                {
                    c.fecha = Convert.ToDateTime(f["Fecha"]);
                }
                c.total = Convert.ToDecimal(f["Total"]);
                c.aCuenta = Convert.ToDecimal(f["ACuenta"]);
                c.saldo = Convert.ToDecimal(f["Saldo"]);
                lista.Add(c);
            }
            return lista;
        }

        public List<clsPago> mtdPagosDelDia(DateTime fecha)
        {
            List<clsPago> lista = new List<clsPago>();
            foreach (DataRow f in objPago.mtdPagosDelDia(fecha).Rows)
            {
                clsPago p = new clsPago();
                p.idPago = Convert.ToInt32(f["IdPago"]);
                p.numeroRecibo = Convert.ToString(f["NumeroRecibo"]);
                p.hora = (TimeSpan)f["Hora"];
                p.paciente = Convert.ToString(f["Paciente"]);
                p.concepto = Convert.ToString(f["Concepto"]);
                p.tipo = Convert.ToString(f["Tipo"]);
                p.metodo = Convert.ToString(f["Metodo"]);
                p.numeroOperacion = Convert.ToString(f["NumeroOperacion"]);
                p.total = Convert.ToDecimal(f["Importe"]);
                lista.Add(p);
            }
            return lista;
        }

        // ===================== Cobro a mano =====================

        /// <summary>
        /// Valida y guarda un pago hecho en la clínica.
        /// <paramref name="p"/> trae paciente, método, N.° de operación y monto recibido; aquí se calculan
        /// total, tipo y detalle repartiendo el monto entre los cargos elegidos (en el orden de la tabla).
        /// Devuelve false con el motivo en <paramref name="mensaje"/>; si sale bien, el mensaje trae el N.° de recibo.
        /// </summary>
        public bool mtdRegistrarPago(clsPago p, List<clsCargoPendiente> cargos, bool pagoTotal, out string mensaje)
        {
            decimal seleccionado = SumarSaldos(cargos);
            p.numeroOperacion = (p.numeroOperacion ?? "").Trim();
            bool efectivo = p.idMetodoPago == clsMetodoPago.Efectivo;

            if (p.idPaciente <= 0) { mensaje = "Elija un paciente."; return false; }
            if (seleccionado <= 0) { mensaje = "Marque al menos un cargo para cobrar."; return false; }
            if (p.idMetodoPago <= 0) { mensaje = "Elija el método de pago."; return false; }
            if (p.montoRecibido <= 0) { mensaje = "Ingrese el monto recibido."; return false; }
            if (decimal.Round(p.montoRecibido, 2) != p.montoRecibido) { mensaje = "El monto solo puede tener 2 decimales."; return false; }

            if (!efectivo && !Regex.IsMatch(p.numeroOperacion, @"^[A-Za-z0-9\-]{4,30}$"))
            {
                mensaje = "Ingrese el N.° de operación (4 a 30 letras o números) para poder verificar el pago.";
                return false;
            }

            if (pagoTotal)
            {
                if (p.montoRecibido < seleccionado)
                {
                    mensaje = "El monto recibido es menor al total. Use \"A cuenta\" para un pago parcial.";
                    return false;
                }
                if (!efectivo && p.montoRecibido != seleccionado)
                {
                    mensaje = "Solo el efectivo da vuelto: con " + NombreMetodo(p) + " el monto debe ser exactamente " + seleccionado.ToString("0.00") + ".";
                    return false;
                }
                p.total = seleccionado;
                p.tipoPago = "T";
            }
            else
            {
                if (p.montoRecibido >= seleccionado)
                {
                    mensaje = "El monto cubre todo el saldo elegido: use \"Pago total\".";
                    return false;
                }
                p.total = p.montoRecibido;   // a cuenta: no hay vuelto
                p.tipoPago = "C";
            }

            if (efectivo) p.numeroOperacion = null;
            p.referenciaPasarela = null;
            p.Detalle = Repartir(cargos, p.total);
            p.idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario;

            return Guardar(p, out mensaje);
        }

        // ===================== Cobro con QR (Mercado Pago) =====================

        public static bool PasarelaDisponible { get { return clsMercadoPago.HayToken; } }

        /// <summary>
        /// Paso 1 del QR: valida, pide el link a Mercado Pago y devuelve el cobro (todavía NO se guarda en la BD).
        /// <paramref name="monto"/>: lo que se cobrará. Si es menor que el saldo elegido, el pago queda "a cuenta".
        /// </summary>
        public async Task<clsCobroQR> mtdIniciarCobroQR(int idPaciente, string paciente, List<clsCargoPendiente> cargos, decimal monto)
        {
            decimal seleccionado = SumarSaldos(cargos);

            if (idPaciente <= 0) throw new ArgumentException("Elija un paciente.");
            if (seleccionado <= 0) throw new ArgumentException("Marque al menos un cargo para cobrar.");
            if (monto <= 0) throw new ArgumentException("El monto a cobrar debe ser mayor a cero.");
            if (decimal.Round(monto, 2) != monto) throw new ArgumentException("El monto solo puede tener 2 decimales.");
            if (monto > seleccionado) throw new ArgumentException("Con QR no hay vuelto: el monto no puede ser mayor al saldo elegido (" + seleccionado.ToString("0.00") + ").");
            if (!PasarelaDisponible) throw new ArgumentException("La pasarela no está configurada: falta la variable " + clsMercadoPago.VariableToken + ".");

            clsCobroQR cobro = new clsCobroQR
            {
                idPaciente = idPaciente,
                paciente = paciente,
                monto = monto,
                tipoPago = monto == seleccionado ? "T" : "C",
                // Solo letras, números y guiones (lo exige Mercado Pago). Única gracias a la hora con milisegundos.
                referencia = "DT-" + idPaciente + "-" + DateTime.Now.ToString("yyyyMMddHHmmssfff"),
                venceEn = DateTime.Now.AddMinutes(MinutosQR),
                Detalle = Repartir(cargos, monto),
            };

            List<string> nombres = new List<string>();
            foreach (clsCargoPendiente c in cargos)
            {
                nombres.Add(c.tratamiento);
            }
            string conceptos = string.Join(", ", nombres);
            string titulo = "Clínica DentoTacna - " + (conceptos.Length > 100 ? conceptos.Substring(0, 100) + "…" : conceptos);

            cobro.link = await mercadoPago.CrearLinkAsync(titulo, monto, cobro.referencia, cobro.venceEn);
            return cobro;
        }

        /// <summary>
        /// Paso 2 del QR (el formulario lo llama cada 3 segundos): pregunta a Mercado Pago cómo va el pago.
        /// Si ya está aprobado y el monto coincide, lo guarda en dbo.Pago y llena numeroRecibo.
        /// </summary>
        public async Task<clsEstadoCobro> mtdVerificarCobroQR(clsCobroQR cobro)
        {
            clsEstadoCobro estado = await mercadoPago.ConsultarAsync(cobro.referencia);

            switch (estado.estado)
            {
                case clsEstadoCobro.SinPago: estado.mensaje = "Esperando que el paciente escanee y pague…"; return estado;
                case clsEstadoCobro.Pendiente:
                case clsEstadoCobro.EnProceso: estado.mensaje = "El pago se está procesando…"; return estado;
                case clsEstadoCobro.Rechazado: estado.mensaje = "El pago fue rechazado. El paciente puede intentar de nuevo con el mismo QR."; return estado;
                case clsEstadoCobro.Aprobado: break;
                default: estado.mensaje = "Estado del pago: " + estado.estado; return estado;
            }

            // Aprobado: antes de guardar, comprobar que pagaron lo que se pidió y en soles.
            if (estado.moneda != "PEN" || estado.montoPagado < cobro.monto)
            {
                estado.estado = "monto_distinto";
                estado.mensaje = "Mercado Pago aprobó un pago que no coincide (" + estado.moneda + " " + estado.montoPagado.ToString("0.00") +
                                 "). No se registró: revíselo en su cuenta de Mercado Pago.";
                return estado;
            }

            clsPago p = new clsPago
            {
                idPaciente = cobro.idPaciente,
                idMetodoPago = clsMetodoPago.MercadoPago,
                tipoPago = cobro.tipoPago,
                numeroOperacion = estado.idPagoExterno,
                total = cobro.monto,
                montoRecibido = cobro.monto,
                referenciaPasarela = cobro.referencia,   // si se verifica dos veces, la BD no lo duplica
                Detalle = cobro.Detalle,
                idUsuarioRegistro = SesionUsuario.Actual?.IdUsuario,
            };

            if (Guardar(p, out string mensaje))
            {
                estado.numeroRecibo = p.numeroRecibo;
                estado.mensaje = "¡Pago recibido! Recibo " + p.numeroRecibo;
            }
            else
            {
                // Mercado Pago ya cobró pero la BD no lo aceptó: hay que avisar para que se revise a mano.
                estado.estado = "error_bd";
                estado.mensaje = "El pago se aprobó en Mercado Pago (operación " + estado.idPagoExterno +
                                 ") pero no se pudo guardar: " + mensaje;
            }
            return estado;
        }

        // ===================== Auxiliares =====================

        /// <summary>Reparte el monto entre los cargos, en orden: primero se completa el primero, luego el segundo...</summary>
        private static List<clsPagoDetalle> Repartir(List<clsCargoPendiente> cargos, decimal monto)
        {
            List<clsPagoDetalle> detalle = new List<clsPagoDetalle>();
            decimal porRepartir = monto;
            foreach (clsCargoPendiente c in cargos)
            {
                if (porRepartir <= 0) break;
                decimal abono = Math.Min(c.saldo, porRepartir);
                if (abono <= 0) continue;
                detalle.Add(new clsPagoDetalle { idPlanDetalle = c.idPlanDetalle, monto = abono });
                porRepartir -= abono;
            }
            return detalle;
        }

        private static decimal SumarSaldos(List<clsCargoPendiente> cargos)
        {
            decimal total = 0;
            if (cargos == null) return 0;
            foreach (clsCargoPendiente c in cargos)
            {
                total = total + c.saldo;
            }
            return total;
        }

        private bool Guardar(clsPago p, out string mensaje)
        {
            try
            {
                p.idPago = objPago.mtdRegistrarPago(p);   // cabecera + detalle en una transacción
                p.numeroRecibo = "R-" + p.idPago.ToString("000000");   // igual que la columna calculada
                mensaje = "Pago registrado con recibo " + p.numeroRecibo;
                return true;
            }
            catch (SqlException ex) when (ex.Number >= 50000)
            {
                mensaje = ex.Message;   // reglas que la BD vuelve a revisar (saldo ya cobrado, etc.)
                return false;
            }
        }

        private static string NombreMetodo(clsPago p)
        {
            switch (p.idMetodoPago)
            {
                case 2: return "tarjeta";
                case 3: return "Yape";
                case 4: return "Plin";
                case 5: return "transferencia";
                default: return "este método";
            }
        }
    }
}
