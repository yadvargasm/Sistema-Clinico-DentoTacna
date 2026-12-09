using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Anthropic;
using Anthropic.Models.Messages;
using CapaEntidad;

namespace CapaNegocio
{
    // asistente con Claude Haiku 5.5 usando "tool use": la IA pide consultas y este código las ejecuta
    public class ProveedorClaude : IProveedorIA
    {
        // modelo de IA y límites: pasos de herramientas por pregunta y tamaño de la conversación
        private const string Modelo = "claude-haiku-5-5";
        private const int MaxPasos = 8;
        private const int MaxMensajes = 40;
        private static readonly CultureInfo Peru = new CultureInfo("es-PE");

        // cliente de la API de Anthropic y las consultas de solo lectura a la BD
        private readonly AnthropicClient cliente;
        private readonly clsAsistente_N consultas;

        // conversación guardada para entender preguntas de seguimiento ("¿y sus alergias?")
        private readonly List<MessageParam> historial = new List<MessageParam>();

        public ProveedorClaude(clsAsistente_N consultas)
        {
            // prepara la conexión segura (TLS 1.2) y crea el cliente; la API key se lee de ANTHROPIC_API_KEY
            if (ServicePointManager.SecurityProtocol != SecurityProtocolType.SystemDefault)
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            this.consultas = consultas;
            cliente = new AnthropicClient();
        }

        // true si la PC tiene configurada la API key
        public static bool HayApiKey
        {
            get { return !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")); }
        }

        // nombre que se muestra en el formulario
        public string Nombre { get { return "Claude Haiku 5.5"; } }

        public void Reiniciar()
        {
            // borra la conversación para empezar de nuevo
            historial.Clear();
        }

        public async Task<clsRespuestaAsistente> ResponderAsync(string pregunta)
        {
            // envía la pregunta a Claude y repite hasta que tenga los datos para responder
            if (historial.Count > MaxMensajes) historial.Clear();

            var mensajes = new List<MessageParam>(historial) { new UserMessageParam { Content = pregunta } };
            bool errorBD = false;

            // en cada vuelta se envían las instrucciones, las herramientas y la conversación
            for (int paso = 0; paso < MaxPasos; paso++)
            {
                Message respuesta = await cliente.Messages.Create(new MessageCreateParams
                {
                    Model = Modelo,
                    MaxTokens = 4096,
                    System = InstruccionesDelSistema(),
                    Tools = Herramientas,
                    Messages = mensajes,
                    OutputConfig = new OutputConfig { Effort = Effort.Low },
                }).ConfigureAwait(false);

                // si Claude se niega a responder
                if (respuesta.StopReason == "refusal")
                    return new clsRespuestaAsistente { texto = "No puedo responder esa consulta.", usoIA = true };

                var deClaude = new List<ContentBlockParam>();
                var resultados = new List<ContentBlockParam>();
                var texto = new StringBuilder();

                // revisar lo que devolvió Claude: texto, razonamiento o pedido de herramienta
                foreach (ContentBlock bloque in respuesta.Content)
                {
                    if (bloque.TryPickText(out TextBlock t))
                    {
                        deClaude.Add(new TextBlockParam { Text = t.Text });
                        texto.Append(t.Text);
                    }
                    else if (bloque.TryPickThinking(out ThinkingBlock razonamiento))
                    {
                        deClaude.Add(new ThinkingBlockParam { Thinking = razonamiento.Thinking, Signature = razonamiento.Signature });
                    }
                    else if (bloque.TryPickRedactedThinking(out RedactedThinkingBlock oculto))
                    {
                        deClaude.Add(new RedactedThinkingBlockParam { Data = oculto.Data });
                    }
                    else if (bloque.TryPickToolUse(out ToolUseBlock herramienta))
                    {
                        deClaude.Add(new ToolUseBlockParam { ID = herramienta.ID, Name = herramienta.Name, Input = herramienta.Input });
                        // Claude pidió una herramienta: se ejecuta la consulta en la BD
                        resultados.Add(EjecutarHerramienta(herramienta, ref errorBD));
                    }
                }

                if (deClaude.Count == 0)
                    return new clsRespuestaAsistente { texto = "No obtuve respuesta. Intenta de nuevo.", usoIA = true, errorConexion = errorBD };

                // se agrega a la conversación lo que respondió Claude
                mensajes.Add(new AssistantMessageParam { Content = deClaude });

                // si no pidió herramientas, ya es la respuesta final: se guarda la conversación
                if (resultados.Count == 0)
                {
                    historial.Clear();
                    historial.AddRange(mensajes);
                    clsRespuestaAsistente r = ConvertirRespuesta(texto.ToString());
                    r.errorConexion = errorBD;
                    return r;
                }

                // se le devuelven los resultados para que siga
                mensajes.Add(new UserMessageParam { Content = resultados });
            }

            // si se pasó del máximo de pasos
            return new clsRespuestaAsistente
            {
                texto = "La consulta necesitó demasiados pasos. Prueba con una pregunta más concreta.",
                usoIA = true,
                errorConexion = errorBD
            };
        }

        private static string InstruccionesDelSistema()
        {
            // instrucciones para la IA: fecha de hoy y reglas (solo consultar, no inventar datos)
            DateTime hoy = DateTime.Today;
            return
                "Eres el asistente de la clínica dental DentoTacna (Tacna, Perú). Ayudas al personal de recepción, " +
                "a los odontólogos y al administrador a consultar la agenda, los pacientes y los pagos.\n" +
                "Hoy es " + hoy.ToString("dddd d 'de' MMMM 'de' yyyy", Peru) + " (" + hoy.ToString("yyyy-MM-dd") + ").\n\n" +
                "Reglas:\n" +
                "- Obtén los datos SIEMPRE con las herramientas. Nunca inventes pacientes, horarios, montos ni diagnósticos. " +
                "Si una herramienta no devuelve datos, dilo tal cual.\n" +
                "- Solo puedes consultar. No puedes crear, cambiar, confirmar ni cancelar citas, fichas o pagos: si te lo piden, " +
                "explica que eso se hace en el módulo correspondiente del sistema.\n" +
                "- Para preguntas sobre un paciente usa primero buscar_paciente. Si coinciden varios, pregunta a cuál se refiere " +
                "y muestra su N.° de historia. Si no lo encuentras con el nombre completo, prueba solo con el apellido.\n" +
                "- Para períodos usa las herramientas de rango (citas_rango, cobrado_rango, estadisticas). \"Esta semana\" va de lunes a " +
                "domingo y \"este mes\" del día 1 al último día del mes, salvo que el usuario diga otra cosa.\n" +
                "- Montos en soles con el formato S/ 1 065.00. Fechas dd/mm/aaaa y horas hh:mm.\n" +
                "- Responde en español, breve y directo, sin negritas ni títulos. Cuando muestres varias filas (citas, pacientes, " +
                "pagos, filas del plan) usa una sola tabla Markdown con encabezado, solo con las columnas útiles.\n" +
                "- Si la pregunta no tiene relación con la clínica, explica brevemente qué puedes consultar.";
        }

        // lista de herramientas (consultas de solo lectura) que la IA puede pedir
        private static readonly List<ToolUnion> Herramientas = new List<ToolUnion>
        {
            Herramienta("citas_del_dia",
                "Citas de un día: hora, paciente (con IdPaciente y N.° de historia), teléfono, tratamiento, odontólogo, " +
                "estado (Programada, Sin confirmar, Confirmada, En consulta, Atendida, Cancelada) y recordatorio " +
                "(Pendiente, Enviado o No aplica).",
                Fecha()),
            Herramienta("buscar_paciente",
                "Busca pacientes activos por nombre, apellido, N.° de historia (ej. HC-00001) o documento, sin distinguir tildes. " +
                "Devuelve hasta 10 con su IdPaciente. Úsala antes de cualquier herramienta que pida id_paciente.",
                ("texto", "string", "Nombre, apellido, N.° de historia o documento a buscar.", true)),
            Herramienta("saldo_paciente",
                "Filas del plan de tratamiento de un paciente que tienen saldo pendiente: tratamiento, pieza, fecha, total, a cuenta y saldo.",
                IdPaciente()),
            Herramienta("pacientes_con_saldo",
                "Todos los pacientes que deben algo, de mayor a menor saldo, con su total, lo pagado y el saldo."),
            Herramienta("cobrado_del_dia",
                "Lo cobrado en un día, agrupado por método de pago (número de pagos e importe).",
                Fecha()),
            Herramienta("alertas_paciente",
                "Alertas médicas de la anamnesis de un paciente (alergias, enfermedades, medicación). Sin filas = no tiene alertas.",
                IdPaciente()),
            Herramienta("ultima_visita",
                "Última atención registrada de un paciente: fecha, odontólogo, pieza, motivo, diagnóstico y procedimiento.",
                IdPaciente()),

            Herramienta("citas_rango",
                "Citas entre dos fechas (máximo " + clsAsistente_N.MaxDiasCitas + " días): fecha, hora, paciente, tratamiento, " +
                "odontólogo y estado. Sirve para \"la semana\", \"el mes\" o la agenda de un odontólogo. " +
                "Para un solo día con teléfonos y recordatorios usa citas_del_dia.",
                Desde(), Hasta(),
                ("odontologo", "string", "Opcional. Nombre o apellido del odontólogo para ver solo su agenda (ej. Quispe).", false)),
            Herramienta("cobrado_rango",
                "Lo cobrado entre dos fechas (máximo " + clsAsistente_N.MaxDiasReportes + " días), agrupado por método de pago.",
                Desde(), Hasta()),
            Herramienta("historial_atenciones",
                "Las últimas 10 atenciones de un paciente (fecha, odontólogo, pieza, motivo, diagnóstico y procedimiento), " +
                "de la más reciente a la más antigua.",
                IdPaciente()),
            Herramienta("plan_tratamiento",
                "Plan de tratamiento completo de un paciente: cada tratamiento con pieza, odontólogo, fecha, estado " +
                "(Pendiente, En curso, Terminado), total, a cuenta, saldo y si el paciente lo firmó. No incluye los cancelados.",
                IdPaciente()),
            Herramienta("estadisticas",
                "Resumen de un período (máximo " + clsAsistente_N.MaxDiasReportes + " días) en una tabla Indicador | Detalle | Cantidad | Importe: " +
                "citas por estado, citas por odontólogo, tratamientos más agendados (sin canceladas), cobrado por método y pacientes nuevos.",
                Desde(), Hasta()),
        };

        // parámetros que se repiten en varias herramientas: (nombre, tipo, descripción, ¿obligatorio?)
        private static (string, string, string, bool) Fecha()
        {
            // fecha de un solo día
            return ("fecha", "string", "Fecha en formato AAAA-MM-DD.", true);
        }

        private static (string, string, string, bool) Desde()
        {
            // inicio y fin de un período
            return ("desde", "string", "Fecha inicial en formato AAAA-MM-DD (incluida).", true);
        }

        private static (string, string, string, bool) Hasta()
        {
            return ("hasta", "string", "Fecha final en formato AAAA-MM-DD (incluida).", true);
        }

        private static (string, string, string, bool) IdPaciente()
        {
            // id del paciente que devolvió buscar_paciente
            return ("id_paciente", "integer", "IdPaciente devuelto por buscar_paciente.", true);
        }

        private static ToolUnion Herramienta(string nombre, string descripcion,
            params (string nombre, string tipo, string descripcion, bool requerido)[] parametros)
        {
            // crea la definición de una herramienta con su nombre, descripción y parámetros
            var propiedades = new Dictionary<string, JsonElement>();
            foreach (var p in parametros)
                propiedades[p.nombre] = JsonSerializer.SerializeToElement(new { type = p.tipo, description = p.descripcion });

            return new Tool
            {
                Name = nombre,
                Description = descripcion,
                InputSchema = new InputSchema
                {
                    Properties = propiedades,
                    Required = parametros.Where(p => p.requerido).Select(p => p.nombre).ToList(),
                },
            };
        }

        private ContentBlockParam EjecutarHerramienta(ToolUseBlock h, ref bool errorBD)
        {
            // ejecuta la consulta que pidió Claude; si falla le devuelve el error
            string contenido;
            bool esError = false;
            try
            {
                contenido = Ejecutar(h.Name, h.Input);
            }
            catch (SqlException ex)
            {
                errorBD = true;
                esError = true;
                contenido = "No se pudo consultar la base de datos: " + ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                errorBD = true;
                esError = true;
                contenido = "No se pudo consultar la base de datos: " + ex.Message;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is FormatException || ex is KeyNotFoundException)
            {
                esError = true;
                contenido = "Parámetros no válidos: " + ex.Message;
            }
            return new ToolResultBlockParam { ToolUseID = h.ID, Content = contenido, IsError = esError };
        }

        private string Ejecutar(string nombre, IReadOnlyDictionary<string, JsonElement> e)
        {
            // según el nombre de la herramienta llama a la consulta correspondiente
            switch (nombre)
            {
                case "citas_del_dia": return ComoTexto(consultas.mtdCitasPorFecha(LeerFecha(e), null), "No hay citas ese día.");
                case "buscar_paciente": return ComoTexto(consultas.mtdBuscarPaciente(LeerTexto(e)), "No se encontraron pacientes.");
                case "saldo_paciente": return ComoTexto(consultas.mtdSaldoPaciente(LeerId(e)), "El paciente no tiene saldo pendiente.");
                case "pacientes_con_saldo": return ComoTexto(consultas.mtdPacientesConSaldo(), "Ningún paciente tiene saldo pendiente.");
                case "cobrado_del_dia": return ComoTexto(consultas.mtdCobrado(LeerFecha(e)), "No se registraron pagos ese día.");
                case "alertas_paciente": return ComoTexto(consultas.mtdAlertasPaciente(LeerId(e)), "El paciente no tiene alertas en su anamnesis.");
                case "ultima_visita": return ComoTexto(consultas.mtdUltimaVisita(LeerId(e)), "El paciente no tiene atenciones registradas.");
                case "citas_rango":
                    return ComoTexto(consultas.mtdCitasPorRango(LeerFecha(e, "desde"), LeerFecha(e, "hasta"), LeerOpcional(e, "odontologo")),
                                     "No hay citas en ese período.");
                case "cobrado_rango":
                    return ComoTexto(consultas.mtdCobradoPorRango(LeerFecha(e, "desde"), LeerFecha(e, "hasta")), "No se registraron pagos en ese período.");
                case "historial_atenciones": return ComoTexto(consultas.mtdHistorialAtenciones(LeerId(e)), "El paciente no tiene atenciones registradas.");
                case "plan_tratamiento": return ComoTexto(consultas.mtdPlanPaciente(LeerId(e)), "El paciente no tiene plan de tratamiento.");
                case "estadisticas":
                    return ComoTexto(consultas.mtdEstadisticas(LeerFecha(e, "desde"), LeerFecha(e, "hasta")), "No hay datos en ese período.");
                default: throw new ArgumentException("Herramienta desconocida: " + nombre);
            }
        }

        private static DateTime LeerFecha(IReadOnlyDictionary<string, JsonElement> e, string nombre = "fecha")
        {
            // lee una fecha AAAA-MM-DD que envió Claude
            return DateTime.ParseExact(e[nombre].GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        private static string LeerOpcional(IReadOnlyDictionary<string, JsonElement> e, string nombre)
        {
            // lee un texto opcional (ej. odontólogo); null si no lo envió o vino vacío
            if (!e.TryGetValue(nombre, out JsonElement v) || v.ValueKind != JsonValueKind.String) return null;
            string texto = v.GetString().Trim();
            if (texto == "") return null;
            return texto.Length > 60 ? texto.Substring(0, 60) : texto;
        }

        private static string LeerTexto(IReadOnlyDictionary<string, JsonElement> e)
        {
            // lee el texto a buscar (máximo 60 letras); no puede venir vacío
            string texto = (e["texto"].GetString() ?? "").Trim();
            if (texto == "") throw new ArgumentException("El texto a buscar está vacío.");
            return texto.Length > 60 ? texto.Substring(0, 60) : texto;
        }

        private static int LeerId(IReadOnlyDictionary<string, JsonElement> e)
        {
            // lee el id del paciente (acepta número o texto "4")
            JsonElement v = e["id_paciente"];
            return v.ValueKind == JsonValueKind.String ? int.Parse(v.GetString(), CultureInfo.InvariantCulture) : v.GetInt32();
        }

        // columnas internas que no se envían a la IA
        private static readonly HashSet<string> ColumnasOcultas = new HashSet<string> { "IdCita", "IdEstadoCita" };

        private static string ComoTexto(DataTable t, string siVacio)
        {
            // convierte el resultado de la consulta en texto: encabezados y una fila por línea
            if (t.Rows.Count == 0) return siVacio;

            var columnas = t.Columns.Cast<DataColumn>().Where(c => !ColumnasOcultas.Contains(c.ColumnName)).ToList();
            var sb = new StringBuilder(string.Join(" | ", columnas.Select(c => c.ColumnName)));
            foreach (DataRow f in t.Rows)
                sb.Append('\n').Append(string.Join(" | ", columnas.Select(c => Valor(f[c]))));
            return sb.ToString();
        }

        private static string Valor(object v)
        {
            // da formato a cada valor (fecha, hora, montos)
            if (v == null || v == DBNull.Value) return "—";
            if (v is DateTime d) return d.ToString("dd/MM/yyyy");
            if (v is TimeSpan h) return h.ToString(@"hh\:mm");
            if (v is decimal m) return m.ToString("0.00", CultureInfo.InvariantCulture);
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        private static clsRespuestaAsistente ConvertirRespuesta(string texto)
        {
            // separa la tabla del texto, porque el chat dibuja la tabla aparte
            var lineasTexto = new List<string>();
            var filas = new List<string[]>();
            bool tablaTerminada = false;

            foreach (string original in texto.Replace("\r", "").Split('\n'))
            {
                string linea = original.Trim();
                bool esFilaDeTabla = linea.StartsWith("|") && !tablaTerminada;

                if (esFilaDeTabla)
                {
                    // se salta la fila separadora |---|---|
                    if (Regex.IsMatch(linea, @"^\|?[\s:\-|]+$")) continue;
                    string[] celdas = linea.Trim('|').Split('|').Select(c => Limpiar(c.Trim())).ToArray();
                    if (filas.Count == 0 || celdas.Length == filas[0].Length)
                    {
                        filas.Add(celdas);
                        continue;
                    }
                }
                // lo que no es tabla queda como texto (sin # de títulos)
                if (filas.Count > 0) tablaTerminada = true;
                lineasTexto.Add(Limpiar(linea.TrimStart('#', ' ')));
            }

            string limpio = Regex.Replace(string.Join("\n", lineasTexto), @"\n{3,}", "\n\n").Trim();
            if (limpio == "" && filas.Count > 0) limpio = "Esto es lo que encontré:";

            return new clsRespuestaAsistente
            {
                texto = limpio,
                tabla = filas.Count > 1 ? filas.ToArray() : null,
                usoIA = true
            };
        }

        private static string Limpiar(string s)
        {
            // quita negritas y otros símbolos que el chat no muestra
            return s.Replace("**", "").Replace("__", "").Replace("`", "");
        }
    }
}
