using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmLogin : Form
    {
        public frmLogin()
        {
            InitializeComponent();
            Tema.Aplicar(this);
        }

        private void btnMostrar_Click(object sender, EventArgs e)
        {
            txtContrasenia.UseSystemPasswordChar = !txtContrasenia.UseSystemPasswordChar;
            btnMostrar.Text = txtContrasenia.UseSystemPasswordChar ? "Mostrar" : "Ocultar";
        }

        // Enter en usuario pasa a la contraseña; Enter en la contraseña ingresa.
        private void txtCampo_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            if (sender == txtUsuario)
                txtContrasenia.Focus();
            else
                btnIngresar.PerformClick();
        }

        /// <summary>
        /// Valida contra dbo.Usuario (PBKDF2-HMAC-SHA256 en clsAcceso_N). El cálculo del hash
        /// tarda un momento a propósito (600 000 iteraciones), así que corre fuera del hilo de la ventana.
        /// </summary>
        private async void btnIngresar_Click(object sender, EventArgs e)
        {
            if (!btnIngresar.Enabled) return;
            string usuario = txtUsuario.Text.Trim(), clave = txtContrasenia.Text;
            pnlError.Visible = false;
            btnIngresar.Enabled = false;
            SesionUsuario sesion;
            try
            {
                sesion = await Task.Run(() => new clsAcceso_N().Validar(usuario, clave));
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                if (!IsDisposed)
                {
                    lblError.Text = "No se pudo conectar. Revise la base de datos y la cadena \"DentoTacnaDB\".";
                    pnlError.Visible = true;
                }
                return;
            }
            finally
            {
                if (!IsDisposed) btnIngresar.Enabled = true;
            }
            if (IsDisposed) return;
            txtContrasenia.Clear();
            if (sesion == null)
            {
                lblError.Text = "Usuario o contraseña incorrectos.";
                pnlError.Visible = true;
                txtContrasenia.Focus();
                return;
            }

            SesionUsuario.Actual = sesion;
            using (var principal = new frmPrincipal(sesion))
            {
                Hide();
                principal.ShowDialog();
                SesionUsuario.Actual = null;
                if (principal.CerroSesion)
                {
                    Show();
                    txtContrasenia.Focus();
                }
                else
                    Close();
            }
        }

        private void btnSalir_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}
