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
        /// <summary>Elemento del combo Rol.</summary>
        private sealed class RolItem
        {
            public RolUsuario Rol;
            public string Nombre;
            public override string ToString() { return Nombre; }
        }

        public frmLogin()
        {
            InitializeComponent();
            Tema.Aplicar(this);
            CargarRoles();
        }

        /// <summary>
        /// Llena el combo Rol con dbo.Rol (USP_ListarRoles). Si la BD no responde se usan los tres roles
        /// fijos para que la pantalla igual se vea; el error de conexión se avisa al pulsar Ingresar.
        /// </summary>
        private void CargarRoles()
        {
            cboRol.Items.Clear();
            try
            {
                foreach (var r in new clsAcceso_N().ListarRoles())
                    cboRol.Items.Add(new RolItem { Rol = r.Key, Nombre = r.Value });
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                cboRol.Items.Add(new RolItem { Rol = RolUsuario.Administrador, Nombre = "Administrador" });
                cboRol.Items.Add(new RolItem { Rol = RolUsuario.Recepcionista, Nombre = "Recepcionista" });
                cboRol.Items.Add(new RolItem { Rol = RolUsuario.Odontologo, Nombre = "Odontólogo" });
            }
            cboRol.SelectedIndex = -1;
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

        private void MostrarError(string texto, Control foco)
        {
            lblError.Text = texto;
            pnlError.Visible = true;
            if (foco != null) foco.Focus();
        }

        /// <summary>
        /// Doble validación: 1) el rol elegido en el combo debe ser el de la cuenta y 2) la clave debe
        /// coincidir con su hash (PBKDF2-HMAC-SHA256 en clsAcceso_N). El hash tarda un momento a propósito
        /// (600 000 iteraciones), así que corre fuera del hilo de la ventana.
        /// </summary>
        private async void btnIngresar_Click(object sender, EventArgs e)
        {
            if (!btnIngresar.Enabled) return;
            RolItem rol = cboRol.SelectedItem as RolItem;
            string usuario = txtUsuario.Text.Trim(), clave = txtContrasenia.Text;
            pnlError.Visible = false;
            if (rol == null) { MostrarError("Elija su rol.", cboRol); return; }
            if (usuario == "") { MostrarError("Ingrese su usuario.", txtUsuario); return; }
            if (clave == "") { MostrarError("Ingrese su contraseña.", txtContrasenia); return; }

            btnIngresar.Enabled = false;
            SesionUsuario sesion;
            try
            {
                sesion = await Task.Run(() => new clsAcceso_N().Validar(usuario, clave, rol.Rol));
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
                // No se dice cuál falló (rol, usuario o clave) para no revelar qué cuentas existen.
                MostrarError("Rol, usuario o contraseña incorrectos.", txtContrasenia);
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
