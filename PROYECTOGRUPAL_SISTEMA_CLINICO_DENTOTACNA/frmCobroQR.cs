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

    public partial class frmCobroQR : Form
    {
        private clsCobroQR cobro;          // el cobro que se pidió a Mercado Pago
        private clsPago_N negocioPago;     // Capa de Negocio de pagos
        private bool consultando = false;  // true mientras se espera la respuesta de Mercado Pago
        private bool terminado = false;    // true cuando ya no hay que seguir preguntando

        public string NumeroRecibo = "";

        public frmCobroQR(clsCobroQR cobro, clsPago_N negocioPago)
        {
            InitializeComponent();
            this.cobro = cobro;
            this.negocioPago = negocioPago;
        }

        private void frmCobroQR_Load(object sender, EventArgs e)
        {
            lblPaciente.Text = cobro.paciente;
            lblMonto.Text = Tema.Dinero(cobro.monto);
            if (cobro.tipoPago == "C")
            {
                lblMonto.Text = lblMonto.Text + "  (a cuenta)";
            }

            picQR.Image = CrearImagenQR(cobro.link);

            timerConsulta.Start();   
            timerReloj.Start();     
        }

        private Bitmap CrearImagenQR(string texto)
        {
            QRCodeGenerator generador = new QRCodeGenerator();
            QRCodeData datos = generador.CreateQrCode(texto, QRCodeGenerator.ECCLevel.Q);
            QRCode codigoQR = new QRCode(datos);
            return codigoQR.GetGraphic(10);  
        }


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

            lblTiempo.Text = "El QR venció";
            await UltimaConsulta();
            if (NumeroRecibo == "")
            {
                MostrarError("El QR venció. Si el paciente no alcanzó a pagar, genere un QR nuevo.", true);
            }
        }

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
                    MostrarError(estado.mensaje, false);   
                }
                else
                {
                    MostrarEspera(estado.mensaje);
                }
            }
            catch (Exception ex)
            {
                MostrarEspera("Sin respuesta de Mercado Pago, reintentando… (" + ex.Message + ")");
            }

            consultando = false;
        }


        private async Task UltimaConsulta()
        {
            timerConsulta.Stop();
            timerReloj.Stop();
            while (consultando)
            {
                await Task.Delay(200);  
            }
            await ConsultarPago();
        }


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


        private void btnCancelar_Click(object sender, EventArgs e)
        {
            Close(); 
        }

        private void lnkAbrirLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start(cobro.link);
        }

        private void lnkCopiarLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Clipboard.SetText(cobro.link);
            Tema.Aviso(this, "Link copiado");
        }

        private async void frmCobroQR_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (terminado)
            {
                return;  
            }

            DialogResult respuesta = MessageBox.Show(
                "¿Cancelar el cobro con QR?" + Environment.NewLine +
                "Si el paciente ya pagó, se revisará una última vez antes de cerrar.",
                "DentoTacna", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            e.Cancel = true;  
            if (respuesta == DialogResult.No)
            {
                return;
            }

            btnCancelar.Enabled = false;
            await UltimaConsulta();
            terminado = true;

            if (NumeroRecibo == "")
            {
                Close();  
            }
            else
            {
                btnCancelar.Enabled = true;  
            }
        }
    }
}
