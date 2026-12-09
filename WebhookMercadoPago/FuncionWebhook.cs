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

            if (!FirmaValida(req, req.Query["data.id"]))
            {
                log.LogWarning("Aviso rechazado: la firma x-signature no es válida (pago {IdPago}).", idPago);
                return await Responder(req, HttpStatusCode.Unauthorized, "Firma inválida.");
            }

            try
            {
                PagoMercadoPago pago = await ConsultarPago(idPago);

                if (pago == null)
                {
                    return await Responder(req, HttpStatusCode.OK, "El pago " + idPago + " no existe en esta cuenta.");
                }

                log.LogInformation("Pago {Id}: estado {Estado}, {Moneda} {Monto}, referencia {Ref}.",
                    pago.id, pago.estado, pago.moneda, pago.monto, pago.referencia);

                if (pago.estado != "approved")
                {
                    return await Responder(req, HttpStatusCode.OK, "Pago no aprobado (" + pago.estado + "): no se registra.");
                }

                if (string.IsNullOrEmpty(pago.referencia) || !pago.referencia.StartsWith("DT-"))
                {
                    return await Responder(req, HttpStatusCode.OK, "El pago no es de un cobro de DentoTacna.");
                }

                string resultado = RegistrarEnBaseDeDatos(pago);
                return await Responder(req, HttpStatusCode.OK, resultado);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "No se pudo procesar el pago {IdPago}.", idPago);
                return await Responder(req, HttpStatusCode.InternalServerError, "Error temporal, reintentar.");
            }
        }

        private bool FirmaValida(HttpRequestData req, string idDeLaUrl)
        {
            string secreto = Environment.GetEnvironmentVariable("MERCADOPAGO_WEBHOOK_SECRET");
            if (string.IsNullOrWhiteSpace(secreto))
            {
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
            }
        }

        private class PagoMercadoPago
        {
            public string id;
            public string estado;
            public decimal monto;
            public string moneda;
            public string referencia;
        }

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
