using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;
using Guna.UI2.WinForms;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    // ventana del chat con el asistente IA (solo consulta, nunca modifica datos)
    public partial class frmAsistente : Form
    {
        // un mensaje del chat: quién lo dijo, el texto, la tabla opcional y la hora
        private class Mensaje
        {
            public bool EsBot;
            public string Texto;
            public string[][] Tabla;
            public string Hora;
        }

        // mensajes que se muestran en pantalla
        private readonly List<Mensaje> conversacion = new List<Mensaje>();
        // capa de negocio que responde las preguntas (Claude o palabras clave)
        private readonly clsAsistente_N objAsistente = new clsAsistente_N();
        // id del usuario de la sesión abierta en frmLogin, para guardar el historial
        // (null = sin sesión, no se guarda historial)
        private readonly int? idUsuario = CapaEntidad.SesionUsuario.Actual?.IdUsuario;
        // nombre e iniciales que se ven en el saludo y en el avatar del usuario
        private string nombreUsuario = "Rosa";
        private string inicialesUsuario = "RT";
        // ancho del chat la última vez que se dibujó (para redibujar si cambia el tamaño)
        private int anchoAnterior;

        public frmAsistente()
        {
            // prepara la ventana y muestra el saludo inicial
            InitializeComponent();
            Tema.Aplicar(this);
            txtMensaje.BorderThickness = 0;
            txtMensaje.KeyDown += txtMensaje_KeyDown;

            // si la ventana cambia de ancho, se vuelven a dibujar las burbujas
            flpChat.SizeChanged += (s, e) =>
            {
                if (Math.Abs(flpChat.ClientSize.Width - anchoAnterior) > 4) RedibujarConversacion();
            };
            ConversacionInicial();
        }

        public frmAsistente(string nombre, string iniciales) : this()
        {
            // abre el chat con el nombre del usuario que inició sesión
            nombreUsuario = PrimerNombre(nombre);
            inicialesUsuario = iniciales;
            ConversacionInicial();
        }

        private static string PrimerNombre(string nombre)
        {
            // quita "Dr./Dra." y se queda solo con el primer nombre
            string limpio = nombre.Replace("Dra. ", "").Replace("Dr. ", "").Trim();
            int i = limpio.IndexOf(' ');
            return i > 0 ? limpio.Substring(0, i) : limpio;
        }

        private void ConversacionInicial()
        {
            // limpia el chat y muestra solo el saludo (no consulta la BD al abrir)
            conversacion.Clear();

            // el subtítulo indica si responde la IA o el modo de palabras clave
            bool conIA = objAsistente.mtdModo() != "Palabras clave";
            lblSubtitulo.Text = conIA
                ? "Pregunta con tus palabras sobre citas, pacientes y pagos · " + objAsistente.mtdModo()
                : "Consultas por palabras clave sobre citas, pacientes y pagos";
            Agregar(true, Saludo(conIA), null);
        }

        private string Saludo(bool conIA)
        {
            // mensaje de bienvenida según el modo (IA o palabras clave)
            return "Hola, " + nombreUsuario + ". Puedo consultar la agenda, los pacientes y los pagos. " +
                   (conIA ? "Pregúntame con tus palabras, por ejemplo: ¿la señora Castillo debe algo y tiene alergias?"
                          : "Escribe tu pregunta o usa una palabra clave.");
        }

        // ----- burbujas de chat -----

        private void Agregar(bool esBot, string texto, string[][] tabla, string hora = null)
        {
            // agrega un mensaje a la conversación y lo dibuja
            conversacion.Add(new Mensaje { EsBot = esBot, Texto = texto, Tabla = tabla, Hora = hora ?? DateTime.Now.ToString("HH:mm") });
            RedibujarConversacion();
        }

        private void RedibujarConversacion()
        {
            // borra las burbujas y las vuelve a crear con el ancho actual
            anchoAnterior = flpChat.ClientSize.Width;
            flpChat.SuspendLayout();
            while (flpChat.Controls.Count > 0) flpChat.Controls[0].Dispose();

            Control ultima = null;
            foreach (var m in conversacion) ultima = CrearFila(m);
            flpChat.ResumeLayout();

            // baja el scroll hasta el último mensaje
            if (ultima != null) flpChat.ScrollControlIntoView(ultima);
        }

        private Control CrearFila(Mensaje m)
        {
            // crea una fila del chat: avatar + burbuja + hora
            // la burbuja ocupa como máximo el 78% del ancho
            int anchoFila = Math.Max(300, flpChat.ClientSize.Width - flpChat.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            int anchoMaxBurbuja = (int)(anchoFila * 0.78);

            var fila = new Panel { Width = anchoFila, BackColor = Color.White, Margin = new Padding(0, 0, 0, 14) };

            // avatar redondo: "IA" para el asistente, iniciales para el usuario
            var avatar = new Guna2Panel
            {
                Size = new Size(30, 30),
                BorderRadius = 15,
                FillColor = m.EsBot ? Tema.Marca : Color.FromArgb(191, 232, 234),
                BackColor = Color.Transparent
            };
            avatar.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = m.EsBot ? "IA" : inicialesUsuario,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = m.EsBot ? Color.White : Tema.Marca600,
                BackColor = Color.Transparent
            });

            // burbuja: gris para el asistente, color de la marca para el usuario
            var burbuja = new Guna2Panel
            {
                BorderRadius = 14,
                FillColor = m.EsBot ? Color.FromArgb(241, 246, 247) : Tema.Marca,
                BackColor = Color.Transparent
            };

            // texto del mensaje (salta de línea si es muy largo)
            var texto = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(anchoMaxBurbuja - 28, 0),
                Text = m.Texto,
                Font = Tema.Fuente,
                ForeColor = m.EsBot ? Tema.Texto : Color.White,
                BackColor = Color.Transparent,
                Location = new Point(14, 10)
            };
            burbuja.Controls.Add(texto);
            int ancho = texto.PreferredSize.Width, alto = texto.PreferredSize.Height;

            // si la respuesta trae tabla, se pone debajo del texto
            if (m.Tabla != null)
            {
                var tabla = CrearTabla(m.Tabla);
                tabla.Location = new Point(14, 10 + alto + 8);
                burbuja.Controls.Add(tabla);
                ancho = Math.Max(ancho, tabla.PreferredSize.Width);
                alto += 8 + tabla.PreferredSize.Height;
            }
            // la burbuja se ajusta al contenido
            burbuja.Size = new Size(Math.Min(anchoMaxBurbuja, ancho + 28), alto + 20);

            // etiqueta pequeña debajo: "Asistente · 09:30" o "Tú · 09:30"
            var meta = new Label
            {
                AutoSize = true,
                Text = (m.EsBot ? "Asistente · " : "Tú · ") + m.Hora,
                Font = Tema.FuenteChica,
                ForeColor = Tema.Suave,
                BackColor = Color.Transparent
            };

            // el asistente va a la izquierda y el usuario a la derecha
            if (m.EsBot)
            {
                avatar.Location = new Point(0, 0);
                burbuja.Location = new Point(40, 0);
                meta.Location = new Point(44, burbuja.Bottom + 3);
            }
            else
            {
                avatar.Location = new Point(anchoFila - 30, 0);
                burbuja.Location = new Point(anchoFila - 40 - burbuja.Width, 0);
                meta.Location = new Point(burbuja.Right - meta.PreferredSize.Width - 4, burbuja.Bottom + 3);
            }

            // agrega la fila terminada al chat
            fila.Controls.AddRange(new Control[] { avatar, burbuja, meta });
            fila.Height = meta.Bottom + 2;
            flpChat.Controls.Add(fila);
            return fila;
        }

        private static TableLayoutPanel CrearTabla(string[][] datos)
        {
            // dibuja la tabla de la respuesta (la fila 0 son los encabezados)
            var t = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = datos[0].Length,
                RowCount = datos.Length,
                BackColor = Color.White,
                CellBorderStyle = TableLayoutPanelCellBorderStyle.Single,
                Padding = new Padding(0)
            };

            // una etiqueta por celda; los encabezados van en negrita y con fondo gris
            for (int r = 0; r < datos.Length; r++)
            {
                for (int c = 0; c < datos[r].Length; c++)
                {
                    t.Controls.Add(new Label
                    {
                        Text = datos[r][c],
                        AutoSize = true,
                        Dock = DockStyle.Fill,
                        Padding = new Padding(6, 5, 10, 5),
                        Margin = new Padding(0),
                        Font = r == 0 ? new Font("Segoe UI", 8.25F, FontStyle.Bold) : new Font("Segoe UI", 9F),
                        ForeColor = r == 0 ? Tema.Suave : Tema.Texto,
                        BackColor = r == 0 ? Tema.Superficie2 : Color.White
                    }, c, r);
                }
            }
            return t;
        }

        // ----- respuestas (BD / IA) -----

        // true mientras se espera una respuesta (evita enviar dos preguntas a la vez)
        private bool respondiendo;

        private async Task Responder(string pregunta)
        {
            // pide la respuesta a la capa de negocio: Claude si hay API key, si no palabras clave
            // es asíncrono para que la ventana no se congele mientras la IA responde
            respondiendo = true;
            btnEnviar.Enabled = false;

            // muestra "Escribiendo…" mientras llega la respuesta
            var escribiendo = new Mensaje { EsBot = true, Texto = "Escribiendo…", Hora = DateTime.Now.ToString("HH:mm") };
            conversacion.Add(escribiendo);
            RedibujarConversacion();
            try
            {
                clsRespuestaAsistente r = await objAsistente.mtdResponderAsync(pregunta, idUsuario);
                conversacion.Remove(escribiendo);

                // si la IA falló, se avisa el motivo debajo de la respuesta por palabras clave
                string texto = string.IsNullOrEmpty(r.avisoIA)
                    ? r.texto
                    : r.texto + Environment.NewLine + Environment.NewLine + "(Respondí con palabras clave: " + r.avisoIA + ")";
                Agregar(true, texto, r.tabla);
                MostrarEstado(!r.errorConexion, r.usoIA);
            }
            catch (Exception ex)
            {
                // último recurso: un error inesperado no debe cerrar la aplicación
                conversacion.Remove(escribiendo);
                Agregar(true, "Ocurrió un error inesperado: " + ex.Message, null);
            }
            finally
            {
                // vuelve a habilitar el botón de enviar
                respondiendo = false;
                btnEnviar.Enabled = true;
            }
        }

        private void MostrarEstado(bool conectado, bool usoIA)
        {
            // actualiza el panel de estado: "Conectado · Claude Haiku 5.5" o "Sin conexión a la BD"
            string modo = usoIA ? objAsistente.mtdModo() : "Palabras clave";
            lblConectado.Text = conectado ? "Conectado · " + modo : "Sin conexión a la BD";
            lblPuntoEstado.ForeColor = conectado ? Tema.Ok : Tema.Bad;
        }

        private async void Enviar()
        {
            // envía lo escrito: lo muestra como mensaje del usuario y espera la respuesta
            string pregunta = txtMensaje.Text.Trim();
            if (pregunta == "" || respondiendo) return;
            Agregar(false, pregunta, null);
            txtMensaje.Clear();
            txtMensaje.Focus();
            await Responder(pregunta);
        }

        // botón enviar
        private void btnEnviar_Click(object sender, EventArgs e) { Enviar(); }

        private void txtMensaje_KeyDown(object sender, KeyEventArgs e)
        {
            // Enter envía la pregunta (Shift+Enter no)
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                Enviar();
            }
        }

        private void chip_Click(object sender, EventArgs e)
        {
            // los chips escriben el inicio de la pregunta para que el usuario la complete
            txtMensaje.Text = ((Control)sender).Text.Replace("[paciente]", "").TrimEnd() + " ";
            txtMensaje.Focus();
            txtMensaje.SelectionStart = txtMensaje.Text.Length;
        }

        private void pregunta_Click(object sender, EventArgs e)
        {
            // las preguntas sugeridas se envían directamente
            txtMensaje.Text = ((Control)sender).Text;
            Enviar();
        }

        private void btnBorrarConversacion_Click(object sender, EventArgs e)
        {
            // borra el chat y la memoria de la IA, y vuelve al saludo
            if (respondiendo) return;
            objAsistente.mtdReiniciarConversacion();
            ConversacionInicial();
        }
    }
}
