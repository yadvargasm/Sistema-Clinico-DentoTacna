using CapaEntidad;
using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace CapaNegocio
{
    public class clsReniec_N
    {
        private const string TOKEN = "ep_live_m0B4JJi5K6V8lVcuKhLgciszpdLNfU3YpHUPdKXZ";

        private static readonly HttpClient cliente = new HttpClient()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        public async Task<clsRespuestaReniec> ConsultarDni(string dni)
        {
            if (!Regex.IsMatch(dni ?? "", @"^[0-9]{8}$"))
            {
                throw new ArgumentException("El DNI debe tener 8 dígitos.");
            }

            string url = $"https://api.endpoint.pe/v1/dni/{dni}";

            using (HttpRequestMessage peticion =
                new HttpRequestMessage(HttpMethod.Get, url))
            {
                peticion.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", TOKEN);

                using (HttpResponseMessage respuesta =
                    await cliente.SendAsync(peticion))
                {
                    if (respuesta.StatusCode == HttpStatusCode.NotFound)
                    {
                        return new clsRespuestaReniec
                        {
                            success = false,
                            message = "DNI no encontrado en RENIEC."
                        };
                    }

                    if (!respuesta.IsSuccessStatusCode)
                    {
                        throw new Exception(
                            "Error al consultar la API: " +
                            (int)respuesta.StatusCode);
                    }

                    string json =
                        await respuesta.Content.ReadAsStringAsync();

                    return JsonSerializer.Deserialize<clsRespuestaReniec>(json);
                }
            }
        }
    }
}