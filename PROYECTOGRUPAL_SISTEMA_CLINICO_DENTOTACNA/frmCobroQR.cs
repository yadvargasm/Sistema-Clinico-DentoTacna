using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;
using QRCoder;   // Librería que dibuja el código QR (paquete NuGet "QRCoder")

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    /// <summary>
    /// Ventana del cobro con QR.
    /// 1. Al abrir, convierte el link de Mercado Pago en una imagen QR.
    /// 2. Cada 3 segundos (timerConsulta) pregunta si el paciente ya pagó.
    /// 3. Cuando el pago está aprobado, la Capa de Negocio lo guarda en la BD
    ///    y aquí se muestra "¡Pago recibido!".
    /// </summary>
    public partial class frmCobroQR : Form
    {
        private clsCobroQR cobro;          // el cobro que se pidió a Mercado Pago
        private clsPago_N negocioPago;     // Capa de Negocio de pagos
        private bool consultando = false;  // true mientras se espera la respuesta de Mercado Pago
        private bool terminado = false;    // true cuando ya no hay que seguir preguntando

        /// <summary>N.° de recibo si el pago se registró; queda vacío si se canceló.</summary>
        public string NumeroRecibo = "";

        public frmCobroQR(clsCobroQR cobro, clsPago_N negocioPago)
        {
            InitializeComponent();
            this.cobro = cobro;
            this.negocioPago = negocioPago;
        }

        // ------------------------------------------------------------ Al abrir

        private void frmCobroQR_Load(object sender, EventArgs e)
        {
            lblPaciente.Text = cobro.paciente;
            lblMonto.Text = Tema.Dinero(cobro.monto);
            if (cobro.tipoPago == "C")
            {
                lblMonto.Text = lblMonto.Text + "  (a cuenta)";
            }

            picQR.Image = CrearImagenQR(cobro.link);

            timerConsulta.Start();   // pregunta cada 3 segundos
            timerReloj.Start();      // actualiza el contador cada segundo
        }

        /// <summary>Convierte un texto (el link de pago) en una imagen QR.</summary>
        private Bitmap CrearImagenQR(string texto)
        {
            QRCodeGenerator generador = new QRCodeGenerator();
            QRCodeData datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.Q);
            QRCode codigoQR = new QRCode(datos);
            return codigoQR.GetGraphic(10);   // 10 = tamaño de cada cuadrito en píxeles
        }

        // ------------------------------------------------------------ Timers

        private async void timerConsulta_Tick(object sender, EventArgs e)
        {
            await ConsultarPago();
        }

        private async void timerReloj_Tick(object sender, EventArgs e)
        {
            TimeSpan falta = cobro.venceEn - DateTime.Now;

            if (falta.TotalSeconds > 0)
            {
                lblTiempo.Text = "El QR vence en " + falta.ToString(@"mm\:ss") + " · se verifica cada 3 s";
                return;
            }

            // Se acabó el tiempo: se pregunta una última vez por si pagaron en el último segundo.
            lblTiempo.Text = "El QR venció";
            await UltimaConsulta();
            if (NumeroRecibo == "")
            {
                MostrarError("El QR venció. Si el paciente no alcanzó a pagar, genere un QR nuevo.", true);
            }
        }

        // ------------------------------------------------------------ Consultar a Mercado Pago

        /// <summary>Pregunta a la Capa de Negocio cómo va el pago y muestra el resultado.</summary>
        private async Task ConsultarPago()
        {
            if (consultando || terminado)
            {
                return;
            }
            consultando = true;

            try
            {
                clsEstadoCobro estado = await negocioPago.mtdVerificarCobroQR(cobro);

                if (estado.EstaAprobado && estado.numeroRecibo != null)
                {
                    MostrarPagoRecibido(estado);
                }
                else if (estado.estado == "monto_distinto" || estado.estado == "error_bd")
                {
                    MostrarError(estado.mensaje, true);
                }
                else if (estado.estado == clsEstadoCobro.Rechazado)
                {
                    MostrarError(estado.mensaje, false);   // puede intentar otra vez con el mismo QR
                }
                else
                {
                    MostrarEspera(estado.mensaje);
                }
            }
            catch (Exception ex)
            {
                // Sin internet o Mercado Pago lento: se vuelve a intentar en la próxima vuelta.
                MostrarEspera("Sin respuesta de Mercado Pago, reintentando… (" + ex.Message + ")");
            }

            consultando = false;
        }

        /// <summary>Detiene los timers y pregunta una última vez (al vencer o al cerrar).</summary>
        private async Task UltimaConsulta()
        {
            timerConsulta.Stop();
            timerReloj.Stop();
            while (consultando)
            {
                await Task.Delay(200);   // espera a que termine la consulta que estaba en curso
            }
            await ConsultarPago();
        }

        // ------------------------------------------------------------ Mostrar estados

        private void MostrarEspera(string texto)
        {
            pnlEstado.FillColor = Tema.Info50;
            lblEstado.ForeColor = Tema.Info;
            lblEstado.Text = texto;
        }

        private void MostrarError(string texto, bool detener)
        {
            pnlEstado.FillColor = Tema.Bad50;
            lblEstado.ForeColor = Tema.Bad;
            lblEstado.Text = texto;

            if (detener)
            {
                terminado = true;
                timerConsulta.Stop();
                timerReloj.Stop();
                btnCancelar.Text = "Cerrar";
            }
        }

        private void MostrarPagoRecibido(clsEstadoCobro estado)
        {
            terminado = true;
            timerConsulta.Stop();
            timerReloj.Stop();
            NumeroRecibo = estado.numeroRecibo;

            lblTitulo.Text = "¡Pago recibido!";
            lblTitulo.ForeColor = Tema.Ok;
            picQR.Image = CrearImagenCheck();

            pnlEstado.FillColor = Tema.Ok50;
            lblEstado.ForeColor = Tema.Ok;
            lblEstado.Text = "Recibo " + estado.numeroRecibo + Environment.NewLine +
                             "Operación Mercado Pago N.° " + estado.idPagoExterno;
            lblTiempo.Text = "Pagado con: " + estado.medio;

            btnCancelar.Text = "Listo";
            System.Media.SystemSounds.Asterisk.Play();
        }

        /// <summary>Dibuja un ✔ verde del tamaño del QR.</summary>
        private Bitmap CrearImagenCheck()
        {
            Bitmap imagen = new Bitmap(280, 280);
            Graphics dibujo = Graphics.FromImage(imagen);
            dibujo.Clear(Tema.Ok50);
            Font fuente = new Font("Segoe UI", 110F, FontStyle.Bold);
            TextRenderer.DrawText(dibujo, "✔", fuente, new Rectangle(0, 0, 280, 280), Tema.Ok,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            fuente.Dispose();
            dibujo.Dispose();
            return imagen;
        }

        // ------------------------------------------------------------ Botones y enlaces

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            Close();   // el evento FormClosing decide si se puede cerrar
        }

        private void lnkAbrirLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Abre el link en el navegador (sirve para probar en la misma PC).
            Process.Start(cobro.link);
        }

        private void lnkCopiarLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Clipboard.SetText(cobro.link);
            Tema.Aviso(this, "Link copiado");
        }

        /// <summary>
        /// Si se cierra mientras se espera el pago, se pregunta una última vez a Mercado Pago,
        /// así no se pierde un pago que se aprobó justo en ese momento.
        /// </summary>
        private async void frmCobroQR_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (terminado)
            {
                return;   // ya terminó (pagado, vencido o error): se cierra normal
            }

            DialogResult respuesta = MessageBox.Show(
                "¿Cancelar el cobro con QR?" + Environment.NewLine +
                "Si el paciente ya pagó, se revisará una última vez antes de cerrar.",
                "DentoTacna", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            e.Cancel = true;   // por ahora no se cierra
            if (respuesta == DialogResult.No)
            {
                return;
            }

            btnCancelar.Enabled = false;
            await UltimaConsulta();
            terminado = true;

            if (NumeroRecibo == "")
            {
                Close();   // no pagó: ahora sí se cierra (terminado = true)
            }
            else
            {
                btnCancelar.Enabled = true;   // sí pagó: se queda abierta mostrando el ✔
            }
        }
    }
}
