using System.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace WebhookMercadoPago
{
    /// <summary>
    /// WEBHOOK de Mercado Pago para DentoTacna.
    ///
    /// Mercado Pago llama a esta función (POST) cada vez que se crea o cambia un pago.
    /// La función:
    ///   1. Lee el aviso (qué tipo es y el Id del pago).
    ///   2. Comprueba la FIRMA para saber que el aviso viene de verdad de Mercado Pago.
    ///   3. Pregunta a la API de Mercado Pago por ese pago (no se cree lo que dice el aviso).
    ///   4. Si está aprobado, llama a dbo.USP_RegistrarPagoWebhook y el pago queda en la base,
    ///      aunque la app de escritorio esté cerrada.
    ///
    /// Configuración (en Azure: Function App → Configuración → Variables de entorno):
    ///   MERCADOPAGO_ACCESS_TOKEN    → el mismo Access Token que usa la app de escritorio.
    ///   MERCADOPAGO_WEBHOOK_SECRET  → la "clave secreta" que da Mercado Pago al configurar el webhook.
    ///   DENTOTACNA_CONEXION         → la cadena de conexión de Azure SQL.
    /// </summary>
    public class FuncionWebhook
    {
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        private readonly ILogger log;

        public FuncionWebhook(ILogger<FuncionWebhook> log)
        {
            this.log = log;
        }

        [Function("WebhookMercadoPago")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req)
        {
            // ---------- 1. Leer el aviso ----------
            // Mercado Pago manda el tipo y el Id en la URL (?type=payment&data.id=123)
            // y también en el cuerpo JSON ({"type":"payment","data":{"id":"123"}}).
            string cuerpo = await new StreamReader(req.Body).ReadToEndAsync();
            string tipo = req.Query["type"] ?? req.Query["topic"];
            string idDeLaUrl = req.Query["data.id"] ?? req.Query["id"];
            string idPago = idDeLaUrl;

            if (string.IsNullOrEmpty(tipo) || string.IsNullOrEmpty(idPago))
            {
                LeerCuerpo(cuerpo, ref tipo, ref idPago);
            }

            if (tipo != "payment" || string.IsNullOrEmpty(idPago))
            {
                return await Responder(req, HttpStatusCode.OK, "Aviso ignorado: no es de un pago.");
            }

            // ---------- 2. Comprobar la firma ----------
            if (!FirmaValida(req, req.Query["data.id"]))
            {
                log.LogWarning("Aviso rechazado: la firma x-signature no es válida (pago {IdPago}).", idPago);
                return await Responder(req, HttpStatusCode.Unauthorized, "Firma inválida.");
            }

            try
            {
                // ---------- 3. Preguntar a Mercado Pago por el pago ----------
                PagoMercadoPago pago = await ConsultarPago(idPago);

                if (pago == null)
                {
                    // Por ejemplo, el aviso de prueba del panel usa un Id que no existe.
                    return await Responder(req, HttpStatusCode.OK, "El pago " + idPago + " no existe en esta cuenta.");
                }

                log.LogInformation("Pago {Id}: estado {Estado}, {Moneda} {Monto}, referencia {Ref}.",
                    pago.id, pago.estado, pago.moneda, pago.monto, pago.referencia);

                if (pago.estado != "approved")
                {
                    // Pendiente (por ejemplo un CIP todavía sin pagar) o rechazado: no se guarda nada.
                    // Cuando se apruebe, Mercado Pago volverá a avisar.
                    return await Responder(req, HttpStatusCode.OK, "Pago no aprobado (" + pago.estado + "): no se registra.");
                }

                if (string.IsNullOrEmpty(pago.referencia) || !pago.referencia.StartsWith("DT-"))
                {
                    return await Responder(req, HttpStatusCode.OK, "El pago no es de un cobro de DentoTacna.");
                }

                // ---------- 4. Registrarlo en la base de datos ----------
                string resultado = RegistrarEnBaseDeDatos(pago);
                return await Responder(req, HttpStatusCode.OK, resultado);
            }
            catch (Exception ex)
            {
                // Error temporal (sin internet, base de datos pausada, etc.).
                // Responder 500 hace que Mercado Pago vuelva a intentar más tarde.
                log.LogError(ex, "No se pudo procesar el pago {IdPago}.", idPago);
                return await Responder(req, HttpStatusCode.InternalServerError, "Error temporal, reintentar.");
            }
        }

        // ================================================================ Firma

        /// <summary>
        /// Comprueba el encabezado x-signature (formato "ts=...,v1=...").
        /// Se arma el texto "id:[data.id];request-id:[x-request-id];ts:[ts];",
        /// se calcula su HMAC-SHA256 con la clave secreta y se compara con v1.
        /// </summary>
        private bool FirmaValida(HttpRequestData req, string idDeLaUrl)
        {
            string secreto = Environment.GetEnvironmentVariable("MERCADOPAGO_WEBHOOK_SECRET");
            if (string.IsNullOrWhiteSpace(secreto))
            {
                // Sin clave configurada no se puede comprobar. Igual es seguro porque
                // el paso 3 vuelve a consultar el pago a Mercado Pago con nuestro token.
                log.LogWarning("Falta MERCADOPAGO_WEBHOOK_SECRET: no se comprueba la firma.");
                return true;
            }

            string firma = Encabezado(req, "x-signature");
            string idSolicitud = Encabezado(req, "x-request-id");
            if (string.IsNullOrEmpty(firma))
            {
                return false;
            }

            string ts = null;
            string v1 = null;
            foreach (string parte in firma.Split(','))
            {
                string[] claveValor = parte.Split('=', 2);
                if (claveValor.Length != 2) continue;
                string clave = claveValor[0].Trim();
                string valor = claveValor[1].Trim();
                if (clave == "ts") ts = valor;
                if (clave == "v1") v1 = valor;
            }
            if (string.IsNullOrEmpty(ts) || string.IsNullOrEmpty(v1))
            {
                return false;
            }

            // Si un dato no vino en el aviso, se quita del texto (así lo indica Mercado Pago).
            string texto = "";
            if (!string.IsNullOrEmpty(idDeLaUrl)) texto += "id:" + idDeLaUrl.ToLowerInvariant() + ";";
            if (!string.IsNullOrEmpty(idSolicitud)) texto += "request-id:" + idSolicitud + ";";
            texto += "ts:" + ts + ";";

            using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secreto.Trim())))
            {
                byte[] calculado = hmac.ComputeHash(Encoding.UTF8.GetBytes(texto));
                string calculadoHex = Convert.ToHexString(calculado).ToLowerInvariant();
                return CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(calculadoHex),
                    Encoding.ASCII.GetBytes(v1.ToLowerInvariant()));
            }
        }

        private static string Encabezado(HttpRequestData req, string nombre)
        {
            return req.Headers.TryGetValues(nombre, out IEnumerable<string> valores) ? valores.FirstOrDefault() : null;
        }

        private static void LeerCuerpo(string cuerpo, ref string tipo, ref string idPago)
        {
            if (string.IsNullOrWhiteSpace(cuerpo)) return;
            try
            {
                using (JsonDocument json = JsonDocument.Parse(cuerpo))
                {
                    JsonElement raiz = json.RootElement;
                    if (string.IsNullOrEmpty(tipo) && raiz.TryGetProperty("type", out JsonElement t))
                        tipo = t.GetString();
                    if (string.IsNullOrEmpty(idPago) && raiz.TryGetProperty("data", out JsonElement data)
                        && data.TryGetProperty("id", out JsonElement id))
                        idPago = id.ToString();
                }
            }
            catch (JsonException)
            {
                // Cuerpo que no es JSON: se ignora.
            }
        }

        // ================================================================ API de Mercado Pago

        private class PagoMercadoPago
        {
            public string id;
            public string estado;
            public decimal monto;
            public string moneda;
            public string referencia;
        }

        /// <summary>GET https://api.mercadopago.com/v1/payments/{id} con el Access Token.</summary>
        private static async Task<PagoMercadoPago> ConsultarPago(string idPago)
        {
            string token = Environment.GetEnvironmentVariable("MERCADOPAGO_ACCESS_TOKEN");
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("Falta la variable MERCADOPAGO_ACCESS_TOKEN.");

            using (HttpRequestMessage pedido = new HttpRequestMessage(HttpMethod.Get,
                       "https://api.mercadopago.com/v1/payments/" + Uri.EscapeDataString(idPago)))
            {
                pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());

                using (HttpResponseMessage respuesta = await http.SendAsync(pedido))
                {
                    if (respuesta.StatusCode == HttpStatusCode.NotFound)
                        return null;
                    respuesta.EnsureSuccessStatusCode();

                    using (JsonDocument json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()))
                    {
                        JsonElement p = json.RootElement;
                        return new PagoMercadoPago
                        {
                            id = p.GetProperty("id").ToString(),
                            estado = Texto(p, "status"),
                            monto = p.TryGetProperty("transaction_amount", out JsonElement m) && m.ValueKind == JsonValueKind.Number
                                    ? m.GetDecimal() : 0m,
                            moneda = Texto(p, "currency_id"),
                            referencia = Texto(p, "external_reference"),
                        };
                    }
                }
            }
        }

        private static string Texto(JsonElement e, string campo)
        {
            return e.TryGetProperty(campo, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }

        // ================================================================ Base de datos

        /// <summary>Llama a dbo.USP_RegistrarPagoWebhook y devuelve el resultado en texto.</summary>
        private string RegistrarEnBaseDeDatos(PagoMercadoPago pago)
        {
            string cadena = Environment.GetEnvironmentVariable("DENTOTACNA_CONEXION");
            if (string.IsNullOrWhiteSpace(cadena))
                throw new InvalidOperationException("Falta la variable DENTOTACNA_CONEXION.");

            using (SqlConnection cn = new SqlConnection(cadena))
            using (SqlCommand cmd = new SqlCommand("dbo.USP_RegistrarPagoWebhook", cn))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 60;
                cmd.Parameters.Add("@Referencia", SqlDbType.VarChar, 64).Value = pago.referencia;
                cmd.Parameters.Add("@IdPagoExterno", SqlDbType.VarChar, 30).Value = pago.id;
                SqlParameter monto = cmd.Parameters.Add("@MontoPagado", SqlDbType.Decimal);
                monto.Precision = 10;
                monto.Scale = 2;
                monto.Value = pago.monto;
                cmd.Parameters.Add("@Moneda", SqlDbType.Char, 3).Value = (object)pago.moneda ?? DBNull.Value;

                SqlParameter idPago = cmd.Parameters.Add("@IdPago", SqlDbType.Int);
                idPago.Direction = ParameterDirection.Output;
                SqlParameter resultado = cmd.Parameters.Add("@Resultado", SqlDbType.VarChar, 20);
                resultado.Direction = ParameterDirection.Output;
                SqlParameter mensaje = cmd.Parameters.Add("@Mensaje", SqlDbType.NVarChar, 300);
                mensaje.Direction = ParameterDirection.Output;

                cn.Open();
                cmd.ExecuteNonQuery();

                string texto = Convert.ToString(resultado.Value) + ": " + Convert.ToString(mensaje.Value);
                log.LogInformation("Referencia {Ref} → {Resultado}", pago.referencia, texto);
                return texto;
            }
        }

        private static async Task<HttpResponseData> Responder(HttpRequestData req, HttpStatusCode codigo, string texto)
        {
            HttpResponseData respuesta = req.CreateResponse(codigo);
            await respuesta.WriteStringAsync(texto);
            return respuesta;
        }
    }
}
