using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>
    /// Habla con la API REST de Mercado Pago. Solo hace dos cosas:
    ///   1. CrearLinkAsync: "quiero cobrar S/ X con esta referencia" -> Mercado Pago devuelve un link de pago.
    ///   2. ConsultarAsync: "¿hay algún pago con esta referencia?"   -> estado (aprobado, pendiente, rechazado...).
    ///
    /// La app NO recibe avisos de Mercado Pago (no tiene dirección pública en internet):
    /// el formulario llama a ConsultarAsync cada pocos segundos hasta que el pago esté aprobado ("polling").
    ///
    /// La clave (Access Token) se lee de la variable de entorno MERCADOPAGO_ACCESS_TOKEN,
    /// nunca se escribe en el código ni se sube a GitHub.
    /// </summary>
    public class clsMercadoPago
    {
        public const string VariableToken = "MERCADOPAGO_ACCESS_TOKEN";
        private const string UrlApi = "https://api.mercadopago.com";

        // Un solo HttpClient para toda la app (crear uno por consulta agota las conexiones).
        private static readonly HttpClient http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

        static clsMercadoPago()
        {
            // Mercado Pago exige TLS 1.2 (igual que la API de Anthropic en ProveedorClaude).
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault)
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }

        private static string Token
        {
            get { return (Environment.GetEnvironmentVariable(VariableToken) ?? "").Trim(); }
        }

        public static bool HayToken
        {
            get { return Token.Length > 0; }
        }

        /// <summary>Las credenciales de prueba antiguas empiezan con "TEST-" y usan el link de sandbox.</summary>
        public static bool EsModoPrueba
        {
            get { return Token.StartsWith("TEST-", StringComparison.OrdinalIgnoreCase); }
        }

        /// <summary>
        /// Crea una "preferencia de pago" (Checkout Pro) y devuelve el link para pagar.
        /// El link vence en <paramref name="vence"/>: después ya no se puede pagar con ese QR.
        /// </summary>
        public async Task<string> CrearLinkAsync(string titulo, decimal monto, string referencia, DateTime vence)
        {
            var cuerpo = new Dictionary<string, object>
            {
                ["items"] = new[]
                {
                    new Dictionary<string, object>
                    {
                        ["title"] = titulo,
                        ["quantity"] = 1,
                        ["currency_id"] = "PEN",            // soles
                        ["unit_price"] = Math.Round(monto, 2),
                    }
                },
                ["external_reference"] = referencia,        // nuestro código: con él buscamos el pago después
                ["statement_descriptor"] = "DENTOTACNA",    // lo que ve el paciente en su estado de cuenta
                ["payment_methods"] = new Dictionary<string, object> { ["installments"] = 1 },   // sin cuotas
                ["expires"] = true,
                ["expiration_date_from"] = FechaIso(DateTime.Now.AddMinutes(-1)),
                ["expiration_date_to"] = FechaIso(vence),
            };

            using (HttpRequestMessage pedido = Pedido(HttpMethod.Post, "/checkout/preferences"))
            {
                pedido.Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");
                using (JsonDocument json = await EnviarAsync(pedido).ConfigureAwait(false))
                {
                    string campo = EsModoPrueba ? "sandbox_init_point" : "init_point";
                    if (!json.RootElement.TryGetProperty(campo, out JsonElement link))
                        throw new InvalidOperationException("Mercado Pago no devolvió el link de pago.");
                    return link.GetString();
                }
            }
        }

        /// <summary>
        /// Busca los pagos hechos con esa referencia. Si alguno está aprobado, devuelve ese;
        /// si no, el más reciente (pendiente, rechazado...). Si nadie pagó todavía: estado "sin_pago".
        /// </summary>
        public async Task<clsEstadoCobro> ConsultarAsync(string referencia)
        {
            string ruta = "/v1/payments/search?sort=date_created&criteria=desc&external_reference="
                          + Uri.EscapeDataString(referencia);

            using (HttpRequestMessage pedido = Pedido(HttpMethod.Get, ruta))
            using (JsonDocument json = await EnviarAsync(pedido).ConfigureAwait(false))
            {
                clsEstadoCobro resultado = new clsEstadoCobro();
                if (!json.RootElement.TryGetProperty("results", out JsonElement pagos))
                    return resultado;

                foreach (JsonElement p in pagos.EnumerateArray())
                {
                    clsEstadoCobro este = Leer(p);
                    if (este.EstaAprobado) return este;           // el que importa
                    if (resultado.estado == clsEstadoCobro.SinPago) resultado = este;   // el más reciente
                }
                return resultado;
            }
        }

        private static clsEstadoCobro Leer(JsonElement p)
        {
            return new clsEstadoCobro
            {
                estado = Texto(p, "status") ?? clsEstadoCobro.Pendiente,
                idPagoExterno = p.TryGetProperty("id", out JsonElement id) ? id.ToString() : null,
                montoPagado = p.TryGetProperty("transaction_amount", out JsonElement m) && m.ValueKind == JsonValueKind.Number
                              ? m.GetDecimal() : 0m,
                moneda = Texto(p, "currency_id"),
                medio = Texto(p, "payment_method_id"),
            };
        }

        private static string Texto(JsonElement e, string campo)
        {
            return e.TryGetProperty(campo, out JsonElement v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        }

        private static HttpRequestMessage Pedido(HttpMethod metodo, string ruta)
        {
            if (!HayToken)
                throw new InvalidOperationException(
                    "Falta la variable de entorno " + VariableToken + " con el Access Token de Mercado Pago.");

            HttpRequestMessage pedido = new HttpRequestMessage(metodo, UrlApi + ruta);
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            return pedido;
        }

        /// <summary>Envía el pedido y devuelve el JSON; si Mercado Pago responde con error, lanza una excepción con un mensaje claro.</summary>
        private static async Task<JsonDocument> EnviarAsync(HttpRequestMessage pedido)
        {
            using (HttpResponseMessage respuesta = await http.SendAsync(pedido).ConfigureAwait(false))
            {
                string texto = await respuesta.Content.ReadAsStringAsync().ConfigureAwait(false);

                if (respuesta.StatusCode == HttpStatusCode.Unauthorized || respuesta.StatusCode == HttpStatusCode.Forbidden)
                    throw new InvalidOperationException("Mercado Pago rechazó el Access Token (revise " + VariableToken + ").");
                if (!respuesta.IsSuccessStatusCode)
                    throw new InvalidOperationException("Mercado Pago respondió " + (int)respuesta.StatusCode + ": " + Recortar(texto));

                return JsonDocument.Parse(texto);
            }
        }

        /// <summary>Formato que pide Mercado Pago: 2026-12-05T10:55:00.000-05:00</summary>
        private static string FechaIso(DateTime fecha)
        {
            return fecha.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
        }

        private static string Recortar(string texto)
        {
            texto = texto ?? "";
            return texto.Length <= 300 ? texto : texto.Substring(0, 300) + "…";
        }
    }
}
