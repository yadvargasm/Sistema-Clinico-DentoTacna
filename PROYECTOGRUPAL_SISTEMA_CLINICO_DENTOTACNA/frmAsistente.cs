using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;
using Guna.UI2.WinForms;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmAsistente : Form
    {
        private class Mensaje
        {
            public bool EsBot;
            public string Texto;
            public string[][] Tabla;
            public string Hora;
        }

        private readonly List<Mensaje> conversacion = new List<Mensaje>();
        private readonly clsAsistente_N objAsistente = new clsAsistente_N();
        // Id del usuario en dbo.Usuario para guardar el historial (ConsultaAsistente).
        // Queda en null hasta que el login valide contra la BD; mientras tanto no se guarda historial.
        private int? idUsuario = null;
        private string nombreUsuario = "Rosa";
        private string inicialesUsuario = "RT";
        private int anchoAnterior;

        public frmAsistente()
        {
            InitializeComponent();
            Tema.Aplicar(this);
            txtMensaje.BorderThickness = 0;
            txtMensaje.KeyDown += txtMensaje_KeyDown;
            flpChat.SizeChanged += (s, e) =>
            {
                if (Math.Abs(flpChat.ClientSize.Width - anchoAnterior) > 4) RedibujarConversacion();
            };
            ConversacionInicial();
        }

        public frmAsistente(string nombre, string iniciales) : this()
        {
            nombreUsuario = PrimerNombre(nombre);
            inicialesUsuario = iniciales;
            ConversacionInicial();
        }

        private static string PrimerNombre(string nombre)
        {
            string limpio = nombre.Replace("Dra. ", "").Replace("Dr. ", "").Trim();
            int i = limpio.IndexOf(' ');
            return i > 0 ? limpio.Substring(0, i) : limpio;
        }

        // Solo el saludo: ya no se ejecutan preguntas de ejemplo al abrir (cada una consultaría la BD).
        private void ConversacionInicial()
        {
            conversacion.Clear();
            Agregar(true, Saludo(), null);
        }

        private string Saludo()
        {
            return "Hola, " + nombreUsuario + ". Puedo consultar la agenda, los pacientes y los pagos. Escribe tu pregunta o usa una palabra clave.";
        }

        // ===================================================== Burbujas de chat

        private void Agregar(bool esBot, string texto, string[][] tabla, string hora = null)
        {
            conversacion.Add(new Mensaje { EsBot = esBot, Texto = texto, Tabla = tabla, Hora = hora ?? DateTime.Now.ToString("HH:mm") });
            RedibujarConversacion();
        }

        private void RedibujarConversacion()
        {
            anchoAnterior = flpChat.ClientSize.Width;
            flpChat.SuspendLayout();
            while (flpChat.Controls.Count > 0) flpChat.Controls[0].Dispose();
            Control ultima = null;
            foreach (var m in conversacion) ultima = CrearFila(m);
            flpChat.ResumeLayout();
            if (ultima != null) flpChat.ScrollControlIntoView(ultima);
        }

        private Control CrearFila(Mensaje m)
        {
            int anchoFila = Math.Max(300, flpChat.ClientSize.Width - flpChat.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth);
            int anchoMaxBurbuja = (int)(anchoFila * 0.78);

            var fila = new Panel { Width = anchoFila, BackColor = Color.White, Margin = new Padding(0, 0, 0, 14) };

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

            var burbuja = new Guna2Panel
            {
                BorderRadius = 14,
                FillColor = m.EsBot ? Color.FromArgb(241, 246, 247) : Tema.Marca,
                BackColor = Color.Transparent
            };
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

            if (m.Tabla != null)
            {
                var tabla = CrearTabla(m.Tabla);
                tabla.Location = new Point(14, 10 + alto + 8);
                burbuja.Controls.Add(tabla);
                ancho = Math.Max(ancho, tabla.PreferredSize.Width);
                alto += 8 + tabla.PreferredSize.Height;
            }
            burbuja.Size = new Size(Math.Min(anchoMaxBurbuja, ancho + 28), alto + 20);

            var meta = new Label
            {
                AutoSize = true,
                Text = (m.EsBot ? "Asistente · " : "Tú · ") + m.Hora,
                Font = Tema.FuenteChica,
                ForeColor = Tema.Suave,
                BackColor = Color.Transparent
            };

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
            fila.Controls.AddRange(new Control[] { avatar, burbuja, meta });
            fila.Height = meta.Bottom + 2;
            flpChat.Controls.Add(fila);
            return fila;
        }

        private static TableLayoutPanel CrearTabla(string[][] datos)
        {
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

        // ==================================================== Respuestas (BD)

        /// <summary>
        /// Pide la respuesta a la Capa de Negocio (palabras clave sobre datos reales).
        /// Solo consulta datos; nunca modifica citas, fichas ni pagos.
        /// </summary>
        private void Responder(string pregunta)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                clsRespuestaAsistente r = objAsistente.mtdResponder(pregunta, idUsuario);
                Agregar(true, r.texto, r.tabla);
                MostrarEstado(!r.errorConexion);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void MostrarEstado(bool conectado)
        {
            lblConectado.Text = conectado ? "Conectado" : "Sin conexión a la BD";
            lblPuntoEstado.ForeColor = conectado ? Tema.Ok : Tema.Bad;
        }

        private void Enviar()
        {
            string pregunta = txtMensaje.Text.Trim();
            if (pregunta == "") return;
            Agregar(false, pregunta, null);
            Responder(pregunta);
            txtMensaje.Clear();
            txtMensaje.Focus();
        }

        private void btnEnviar_Click(object sender, EventArgs e) { Enviar(); }

        private void txtMensaje_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !e.Shift)
            {
                e.SuppressKeyPress = true;
                Enviar();
            }
        }

        private void chip_Click(object sender, EventArgs e)
        {
            txtMensaje.Text = ((Control)sender).Text.Replace("[paciente]", "").TrimEnd() + " ";
            txtMensaje.Focus();
            txtMensaje.SelectionStart = txtMensaje.Text.Length;
        }

        private void pregunta_Click(object sender, EventArgs e)
        {
            txtMensaje.Text = ((Control)sender).Text;
            Enviar();
        }

        private void btnBorrarConversacion_Click(object sender, EventArgs e)
        {
            ConversacionInicial();
        }
    }
}
