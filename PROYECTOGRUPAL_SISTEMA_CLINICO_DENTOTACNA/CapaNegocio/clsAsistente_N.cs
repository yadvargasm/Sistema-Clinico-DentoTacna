using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Anthropic.Exceptions;
using CapaDatos;
using CapaEntidad;

namespace CapaNegocio
{
    /// <summary>
    /// Asistente IA. Solo CONSULTA: nunca modifica citas, fichas ni pagos (lo único que guarda es el historial del chat).
    /// Fase 2: si hay API key responde Claude Haiku 5.5 (ProveedorClaude), usando como herramientas las consultas
    /// públicas de esta clase (mtdCitasPorFecha, mtdSaldoPaciente, ...).
    /// Fase 1 (respaldo): sin API key o si la IA falla, entiende palabras clave y contesta con datos reales de la BD.
    /// </summary>
    public class clsAsistente_N
    {
        private const int EstadoSinConfirmar = 2;   // dbo.EstadoCita
        private const int EstadoCancelada = 6;
        private static readonly CultureInfo Peru = new CultureInfo("es-PE");

        // Se crea al primer uso: si falta la cadena en App.config, el error se muestra en el chat
        // en lugar de impedir que se abra el formulario.
        private clsAsistente_D objAsistente;
        private clsAsistente_D Datos
        {
            get { return objAsistente ?? (objAsistente = new clsAsistente_D()); }
        }

        // =========================================================== Consultas

        public DataTable mtdCitasPorFecha(DateTime fecha, int? idEstadoCita) { return Datos.mtdCitasPorFecha(fecha, idEstadoCita); }
        public DataTable mtdBuscarPaciente(string texto) { return Datos.mtdBuscarPaciente(texto); }
        public DataTable mtdSaldoPaciente(int idPaciente) { return Datos.mtdSaldoPaciente(idPaciente); }
        public DataTable mtdPacientesConSaldo() { return Datos.mtdPacientesConSaldo(); }
        public DataTable mtdCobrado(DateTime fecha) { return Datos.mtdCobrado(fecha); }
        public DataTable mtdAlertasPaciente(int idPaciente) { return Datos.mtdAlertasPaciente(idPaciente); }
        public DataTable mtdUltimaVisita(int idPaciente) { return Datos.mtdUltimaVisita(idPaciente); }

        // Fase 2.1
        public const int MaxDiasCitas = 31;       // ej. "¿cómo está el mes?"
        public const int MaxDiasReportes = 366;   // ej. "¿cuánto se cobró este año?"

        public DataTable mtdCitasPorRango(DateTime desde, DateTime hasta, string odontologo)
        {
            ValidarRango(desde, hasta, MaxDiasCitas);
            return Datos.mtdCitasPorRango(desde, hasta, odontologo);
        }

        public DataTable mtdCobradoPorRango(DateTime desde, DateTime hasta)
        {
            ValidarRango(desde, hasta, MaxDiasReportes);
            return Datos.mtdCobradoPorRango(desde, hasta);
        }

        public DataTable mtdHistorialAtenciones(int idPaciente) { return Datos.mtdHistorialAtenciones(idPaciente); }
        public DataTable mtdPlanPaciente(int idPaciente) { return Datos.mtdPlanPaciente(idPaciente); }

        public DataTable mtdEstadisticas(DateTime desde, DateTime hasta)
        {
            ValidarRango(desde, hasta, MaxDiasReportes);
            return Datos.mtdEstadisticas(desde, hasta);
        }

        /// <summary>"hasta" no puede ser anterior a "desde" y el rango tiene un máximo de días.</summary>
        private static void ValidarRango(DateTime desde, DateTime hasta, int maxDias)
        {
            if (hasta.Date < desde.Date)
                throw new ArgumentException("La fecha final es anterior a la inicial.");
            if ((hasta.Date - desde.Date).Days + 1 > maxDias)
                throw new ArgumentException("El rango no puede pasar de " + maxDias + " días.");
        }

        // ====================================================== Punto de entrada

        // Fase 2: la IA (Claude Haiku 5.5). Es null si la PC no tiene la variable ANTHROPIC_API_KEY.
        private IProveedorIA proveedorIA;
        private bool iaRevisada;

        private IProveedorIA ProveedorIA
        {
            get
            {
                if (!iaRevisada)
                {
                    iaRevisada = true;
                    if (ProveedorClaude.HayApiKey) proveedorIA = new ProveedorClaude(this);
                }
                return proveedorIA;
            }
        }

        /// <summary>"Claude Haiku 5.5" o "Palabras clave", para mostrar en el formulario.</summary>
        public string mtdModo()
        {
            return ProveedorIA != null ? ProveedorIA.Nombre : "Palabras clave";
        }

        /// <summary>Empieza una conversación nueva (la IA olvida las preguntas anteriores).</summary>
        public void mtdReiniciarConversacion()
        {
            if (ProveedorIA != null) ProveedorIA.Reiniciar();
        }

        /// <summary>
        /// Contesta una pregunta con la IA si está disponible; si no hay API key o la IA falla
        /// (sin internet, key inválida, límite de uso), contesta con palabras clave y explica el motivo en avisoIA.
        /// Si <paramref name="idUsuario"/> tiene valor, guarda la consulta en el historial.
        /// </summary>
        public async Task<clsRespuestaAsistente> mtdResponderAsync(string pregunta, int? idUsuario)
        {
            pregunta = (pregunta ?? "").Trim();
            clsRespuestaAsistente r = null;
            string aviso = null;

            if (ProveedorIA != null)
            {
                try
                {
                    r = await ProveedorIA.ResponderAsync(pregunta).ConfigureAwait(false);
                }
                catch (AnthropicUnauthorizedException)
                {
                    aviso = "La API key de Anthropic no es válida.";
                }
                catch (AnthropicRateLimitException)
                {
                    aviso = "Se alcanzó el límite de uso de la IA. Espera un momento.";
                }
                catch (AnthropicIOException)
                {
                    aviso = "No hay conexión a internet.";
                }
                catch (HttpRequestException)
                {
                    aviso = "No hay conexión a internet.";
                }
                catch (TaskCanceledException)
                {
                    aviso = "La IA tardó demasiado en responder.";
                }
                catch (AnthropicException ex)
                {
                    aviso = "La IA no está disponible (" + ex.Message + ").";
                }
            }

            if (r == null)
            {
                r = await Task.Run(() => ResponderSinIA(pregunta)).ConfigureAwait(false);
                r.avisoIA = aviso;
            }

            if (idUsuario.HasValue && !r.errorConexion)
                RegistrarHistorial(idUsuario.Value, pregunta, r);
            return r;
        }

        /// <summary>
        /// Contesta solo con palabras clave (Fase 1), sin IA. Si <paramref name="idUsuario"/> tiene valor,
        /// guarda la consulta en el historial. Nunca lanza errores de BD: los devuelve con errorConexion = true.
        /// </summary>
        public clsRespuestaAsistente mtdResponder(string pregunta, int? idUsuario)
        {
            pregunta = (pregunta ?? "").Trim();
            clsRespuestaAsistente r = ResponderSinIA(pregunta);
            if (idUsuario.HasValue && !r.errorConexion)
                RegistrarHistorial(idUsuario.Value, pregunta, r);
            return r;
        }

        private clsRespuestaAsistente ResponderSinIA(string pregunta)
        {
            try
            {
                return ResponderPalabrasClave(pregunta);
            }
            catch (SqlException ex)
            {
                return ErrorConexion(ex.Message);
            }
            catch (InvalidOperationException ex)   // ej. falta la cadena "DentoTacnaDB" en App.config
            {
                return ErrorConexion(ex.Message);
            }
        }

        // ======================================================= Palabras clave

        private clsRespuestaAsistente ResponderPalabrasClave(string pregunta)
        {
            string k = Normalizar(pregunta);
            DateTime? fecha = DetectarFecha(k);

            if (k.Contains("confirm"))
                return SinConfirmar(fecha ?? DateTime.Today);
            if (k.Contains("recordatorio"))
                return RecordatoriosPendientes(fecha ?? DateTime.Today.AddDays(1));
            if (k.Contains("cobr") || k.Contains("recaud"))
                return Cobrado(fecha ?? DateTime.Today);
            if (k.Contains("alergi") || k.Contains("alerta"))
                return ConPaciente(k, "alergias", Alertas);
            if (k.Contains("visita") || k.Contains("vino"))
                return ConPaciente(k, "última visita", UltimaVisita);
            if (k.Contains("saldo") || k.Contains("debe") || k.Contains("deuda"))
                return ExtraerNombre(k) == "" ? PacientesConSaldo() : ConPaciente(k, "saldo", Saldo);
            if (k.Contains("cita") || fecha.HasValue)
                return Citas(fecha ?? DateTime.Today);
            return Ayuda();
        }

        private clsRespuestaAsistente Citas(DateTime fecha)
        {
            DataTable t = mtdCitasPorFecha(fecha, null);
            if (t.Rows.Count == 0)
                return Texto(Dia(fecha) + " no hay citas registradas.");

            // Conteo por estado, en el orden del catálogo (Programada, Sin confirmar, Confirmada...).
            var porEstado = t.AsEnumerable()
                .GroupBy(f => new { Id = Convert.ToInt32(f["IdEstadoCita"]), Nombre = Convert.ToString(f["Estado"]) })
                .OrderBy(g => g.Key.Id)
                .Select(g => g.Count() + " " + EstadoEnPlural(g.Key.Nombre, g.Count()));

            var filas = new List<string[]> { new[] { "Hora", "Paciente", "Tratamiento", "Odontólogo", "Estado" } };
            foreach (DataRow f in t.Rows)
                filas.Add(new[] { Hora(f), Str(f, "Paciente"), Str(f, "Tratamiento"), Str(f, "Odontologo"), Str(f, "Estado") });

            return Tabla(Dia(fecha) + " hay " + Cantidad(t.Rows.Count, "cita", "citas") + ": " + Enumerar(porEstado) + ".", filas);
        }

        private clsRespuestaAsistente SinConfirmar(DateTime fecha)
        {
            DataTable t = mtdCitasPorFecha(fecha, EstadoSinConfirmar);
            if (t.Rows.Count == 0)
                return Texto(Dia(fecha) + " no hay citas sin confirmar.");

            var filas = new List<string[]> { new[] { "Hora", "Paciente", "Teléfono", "Tratamiento" } };
            foreach (DataRow f in t.Rows)
                filas.Add(new[] { Hora(f), Str(f, "Paciente"), Str(f, "Telefono"), Str(f, "Tratamiento") });

            return Tabla(Dia(fecha) + " hay " + Cantidad(t.Rows.Count, "paciente", "pacientes") + " sin confirmar:", filas);
        }

        private clsRespuestaAsistente RecordatoriosPendientes(DateTime fecha)
        {
            DataTable t = mtdCitasPorFecha(fecha, null);
            var pendientes = t.AsEnumerable()
                .Where(f => Str(f, "Recordatorio") == "Pendiente" && Convert.ToInt32(f["IdEstadoCita"]) != EstadoCancelada)
                .ToList();

            if (t.Rows.Count == 0)
                return Texto(Dia(fecha) + " no hay citas registradas.");
            if (pendientes.Count == 0)
                return Texto(Dia(fecha) + " hay " + Cantidad(t.Rows.Count, "cita", "citas") + " y todas ya tienen su recordatorio.");

            var filas = new List<string[]> { new[] { "Hora", "Paciente", "Teléfono", "Tratamiento" } };
            foreach (DataRow f in pendientes)
                filas.Add(new[] { Hora(f), Str(f, "Paciente"), Str(f, "Telefono"), Str(f, "Tratamiento") });

            return Tabla(Dia(fecha) + " hay " + Cantidad(t.Rows.Count, "cita", "citas") + ". " +
                         Cantidad(pendientes.Count, "todavía no tiene", "todavía no tienen") + " recordatorio:", filas);
        }

        private clsRespuestaAsistente Cobrado(DateTime fecha)
        {
            DataTable t = mtdCobrado(fecha);
            if (t.Rows.Count == 0)
                return Texto(Dia(fecha) + " no se registraron pagos.");

            decimal total = 0;
            int pagos = 0;
            var filas = new List<string[]> { new[] { "Método", "Pagos", "Importe" } };
            foreach (DataRow f in t.Rows)
            {
                total += Convert.ToDecimal(f["Importe"]);
                pagos += Convert.ToInt32(f["Pagos"]);
                filas.Add(new[] { Str(f, "Metodo"), Str(f, "Pagos"), Dinero(Convert.ToDecimal(f["Importe"])) });
            }
            return Tabla(Dia(fecha) + " se cobraron " + Dinero(total) + " en " + Cantidad(pagos, "pago", "pagos") + ":", filas);
        }

        private clsRespuestaAsistente PacientesConSaldo()
        {
            DataTable t = mtdPacientesConSaldo();
            if (t.Rows.Count == 0)
                return Texto("Ningún paciente tiene saldo pendiente.");

            decimal total = 0;
            var filas = new List<string[]> { new[] { "Paciente", "Historia", "Saldo" } };
            foreach (DataRow f in t.Rows)
            {
                total += Convert.ToDecimal(f["Saldo"]);
                filas.Add(new[] { Str(f, "Paciente"), Str(f, "NumeroHistoria"), Dinero(Convert.ToDecimal(f["Saldo"])) });
            }
            return Tabla(Cantidad(t.Rows.Count, "paciente tiene", "pacientes tienen") + " saldo pendiente (total " + Dinero(total) + "):", filas);
        }

        private clsRespuestaAsistente Saldo(DataRow paciente)
        {
            DataTable t = mtdSaldoPaciente(Convert.ToInt32(paciente["IdPaciente"]));
            if (t.Rows.Count == 0)
                return Texto(Nombre(paciente) + " no tiene saldo pendiente.");

            decimal total = 0;
            var filas = new List<string[]> { new[] { "Tratamiento", "Pieza", "Fecha", "Total", "A cuenta", "Saldo" } };
            foreach (DataRow f in t.Rows)
            {
                total += Convert.ToDecimal(f["Saldo"]);
                filas.Add(new[]
                {
                    Str(f, "Tratamiento"), Str(f, "PiezaDental", "—"), Fecha(f, "Fecha"),
                    Dinero(Convert.ToDecimal(f["Total"])), Dinero(Convert.ToDecimal(f["ACuenta"])), Dinero(Convert.ToDecimal(f["Saldo"]))
                });
            }
            return Tabla(Nombre(paciente) + " tiene un saldo de " + Dinero(total) + " en su plan de tratamiento:", filas);
        }

        private clsRespuestaAsistente Alertas(DataRow paciente)
        {
            DataTable t = mtdAlertasPaciente(Convert.ToInt32(paciente["IdPaciente"]));
            if (t.Rows.Count == 0)
                return Texto(Nombre(paciente) + " no tiene alertas en su anamnesis.");
            return Texto("Alertas de " + Nombre(paciente) + ": " + Str(t.Rows[0], "Alertas") + ".");
        }

        private clsRespuestaAsistente UltimaVisita(DataRow paciente)
        {
            DataTable t = mtdUltimaVisita(Convert.ToInt32(paciente["IdPaciente"]));
            if (t.Rows.Count == 0)
                return Texto(Nombre(paciente) + " todavía no tiene atenciones registradas.");

            DataRow f = t.Rows[0];
            string pieza = Str(f, "PiezaDental");
            string procedimiento = Str(f, "Procedimiento");
            return Texto("La última visita de " + Nombre(paciente) + " fue el " + Fecha(f, "Fecha") +
                         " con " + Str(f, "Odontologo") + ". Motivo: " + Str(f, "Motivo") +
                         (pieza == "" ? "" : " (pieza " + pieza + ")") +
                         ". Diagnóstico: " + Str(f, "Diagnostico") + "." +
                         (procedimiento == "" ? "" : " Procedimiento: " + procedimiento + "."));
        }

        private static clsRespuestaAsistente Ayuda()
        {
            return Texto("Prueba con una palabra clave: \"citas hoy\", \"citas mañana\", \"sin confirmar\", " +
                         "\"recordatorios pendientes\", \"cobrado hoy\", \"saldo\" (o \"saldo\" y el apellido), " +
                         "\"alergias\" y el apellido, o \"última visita\" y el apellido.");
        }

        // ================================================= Búsqueda de paciente

        /// <summary>Busca al paciente nombrado en la pregunta y, si es uno solo, ejecuta la consulta.</summary>
        private clsRespuestaAsistente ConPaciente(string k, string tema, Func<DataRow, clsRespuestaAsistente> consulta)
        {
            string nombre = ExtraerNombre(k);
            if (nombre == "")
                return Texto("¿De qué paciente? Escribe, por ejemplo: \"" + tema + " Castillo\".");

            List<DataRow> encontrados = BuscarPaciente(nombre);
            if (encontrados.Count == 0)
                return Texto("No encontré ningún paciente con \"" + nombre + "\".");
            if (encontrados.Count > 1)
            {
                var filas = new List<string[]> { new[] { "Historia", "Paciente" } };
                foreach (DataRow f in encontrados)
                    filas.Add(new[] { Str(f, "NumeroHistoria"), Str(f, "Paciente") });
                return Tabla("Encontré " + encontrados.Count + " pacientes con \"" + nombre +
                             "\". Escribe también el nombre o el N.° de historia:", filas);
            }
            return consulta(encontrados[0]);
        }

        /// <summary>
        /// Busca por la palabra más larga y se queda con los pacientes que contienen TODAS las palabras.
        /// Si escriben un N.° de historia (HC-00001) o un documento, se busca tal cual.
        /// </summary>
        private List<DataRow> BuscarPaciente(string nombre)
        {
            string[] palabras = nombre.Split(' ');
            string codigo = palabras.FirstOrDefault(p => Regex.IsMatch(p, @"^(hc-\d+|\d{6,})$"));
            if (codigo != null)
                return mtdBuscarPaciente(codigo.ToUpperInvariant()).AsEnumerable().ToList();

            string principal = palabras.OrderByDescending(p => p.Length).First();
            return mtdBuscarPaciente(principal).AsEnumerable()
                .Where(f => palabras.All(p => Normalizar(Str(f, "Paciente")).Contains(p)))
                .ToList();
        }

        // Palabras de la pregunta que no son parte del nombre del paciente.
        private static readonly HashSet<string> Relleno = new HashSet<string>
        {
            "a", "al", "con", "de", "del", "el", "la", "las", "lo", "los", "un", "una", "y", "o", "su", "sus", "es", "son",
            "que", "cual", "cuales", "quien", "quienes", "cuando", "cuanto", "cuanta", "como", "donde",
            "me", "mi", "dime", "muestra", "muestrame", "ver", "dame", "busca", "por", "favor", "hay", "tengo", "tiene", "tienen",
            "fue", "vino", "ultima", "ultimo", "visita", "visitas", "saldo", "saldos", "debe", "deben", "deuda", "deudas",
            "pendiente", "pendientes", "alergia", "alergias", "alergico", "alergica", "alerta", "alertas", "medica", "medicas",
            "anamnesis", "paciente", "pacientes", "sr", "sra", "srta", "senor", "senora", "senorita", "don", "dona",
            "hoy", "manana", "ayer", "datos", "informacion", "sobre", "esta", "este", "plan", "tratamiento"
        };

        private static string ExtraerNombre(string k)
        {
            var palabras = k.Split(' ').Where(p => p != "" && !Relleno.Contains(p) && !p.Contains("/"));
            return string.Join(" ", palabras);
        }

        // ============================================================ Historial

        private void RegistrarHistorial(int idUsuario, string pregunta, clsRespuestaAsistente r)
        {
            var sb = new StringBuilder(r.texto);
            if (r.tabla != null)
                foreach (string[] fila in r.tabla)
                    sb.Append(Environment.NewLine).Append(string.Join(" | ", fila));
            try
            {
                Datos.mtdRegistrarConsulta(idUsuario, Recortar(pregunta, 1000), sb.ToString());
            }
            catch (SqlException)
            {
                // El historial es secundario: si no se puede guardar, la respuesta igual se muestra.
            }
        }

        // ============================================================ Auxiliares

        /// <summary>Minúsculas, sin tildes ni signos (deja "-" y "/" para HC-00001 y fechas).</summary>
        private static string Normalizar(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in (s ?? "").ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                sb.Append(char.IsLetterOrDigit(c) || c == '-' || c == '/' ? c : ' ');
            }
            return Regex.Replace(sb.ToString(), @"\s+", " ").Trim();
        }

        /// <summary>"hoy", "mañana", "ayer" o una fecha dd/mm o dd/mm/aaaa. Null si la pregunta no trae fecha.</summary>
        private static DateTime? DetectarFecha(string k)
        {
            Match m = Regex.Match(k, @"\b(\d{1,2})/(\d{1,2})(?:/(\d{4}))?\b");
            if (m.Success)
            {
                int anio = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : DateTime.Today.Year;
                DateTime fecha;
                if (DateTime.TryParseExact(m.Groups[1].Value.PadLeft(2, '0') + "/" + m.Groups[2].Value.PadLeft(2, '0') + "/" + anio,
                                           "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                    return fecha;
            }
            string[] palabras = k.Split(' ');
            if (palabras.Contains("manana")) return DateTime.Today.AddDays(1);
            if (palabras.Contains("ayer")) return DateTime.Today.AddDays(-1);
            if (palabras.Contains("hoy")) return DateTime.Today;
            return null;
        }

        /// <summary>"Hoy", "Mañana, lunes 23/11,", "Ayer" o "El lunes 23/11/2026".</summary>
        private static string Dia(DateTime fecha)
        {
            int dias = (fecha.Date - DateTime.Today).Days;
            if (dias == 0) return "Hoy";
            if (dias == 1) return "Mañana, " + fecha.ToString("dddd dd/MM", Peru) + ",";
            if (dias == -1) return "Ayer";
            return "El " + fecha.ToString("dddd dd/MM/yyyy", Peru);
        }

        private static string Nombre(DataRow paciente)
        {
            return Str(paciente, "Paciente") + " (" + Str(paciente, "NumeroHistoria") + ")";
        }

        /// <summary>"atendida" → "atendidas" si son varias; "en consulta" y "sin confirmar" no cambian.</summary>
        private static string EstadoEnPlural(string estado, int n)
        {
            string e = estado.ToLower(Peru);
            bool invariable = e.StartsWith("en ") || e.StartsWith("sin ");
            return n > 1 && !invariable && e.EndsWith("a") ? e + "s" : e;
        }

        private static string Cantidad(int n, string singular, string plural)
        {
            return n + " " + (n == 1 ? singular : plural);
        }

        /// <summary>"a", "a y b", "a, b y c".</summary>
        private static string Enumerar(IEnumerable<string> partes)
        {
            var lista = partes.ToList();
            if (lista.Count <= 1) return string.Join("", lista);
            return string.Join(", ", lista.Take(lista.Count - 1)) + " y " + lista.Last();
        }

        private static string Dinero(decimal monto)
        {
            return "S/ " + monto.ToString("#,0.00", CultureInfo.InvariantCulture).Replace(",", " ");
        }

        private static string Hora(DataRow f)
        {
            return ((TimeSpan)f["Hora"]).ToString(@"hh\:mm");
        }

        private static string Fecha(DataRow f, string columna)
        {
            return f[columna] == DBNull.Value ? "—" : Convert.ToDateTime(f[columna]).ToString("dd/MM/yyyy");
        }

        private static string Str(DataRow f, string columna, string siVacio = "")
        {
            string v = f[columna] == DBNull.Value ? "" : Convert.ToString(f[columna], Peru);
            return v == "" ? siVacio : v;
        }

        private static string Recortar(string s, int max)
        {
            return s.Length <= max ? s : s.Substring(0, max);
        }

        private static clsRespuestaAsistente Texto(string texto)
        {
            return new clsRespuestaAsistente { texto = texto };
        }

        private static clsRespuestaAsistente Tabla(string texto, List<string[]> filas)
        {
            return new clsRespuestaAsistente { texto = texto, tabla = filas.ToArray() };
        }

        private static clsRespuestaAsistente ErrorConexion(string detalle)
        {
            return new clsRespuestaAsistente
            {
                texto = "No pude conectarme a la base de datos. Revisa la cadena \"DentoTacnaDB\" en App.config. Detalle: " + detalle,
                errorConexion = true
            };
        }
    }
}
