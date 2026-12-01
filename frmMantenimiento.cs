using CapaEntidad;
using CapaNegocio;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmMantenimiento : Form
    {
        clsOdontologo_N objOdontologo = new clsOdontologo_N();
        clsEspecialidad_N objEspecialidad = new clsEspecialidad_N();
        clsTratamiento_N objTratamiento = new clsTratamiento_N();

        private int idOdontologo = -1;
        private int idTratamiento = -1;
        private int? idUsuario;
        private readonly SesionUsuario sesion;
        private readonly clsAcceso_N acceso = new clsAcceso_N();

        public frmMantenimiento(SesionUsuario sesion)
        {
            if (sesion == null || sesion.Rol != RolUsuario.Administrador)
                throw new UnauthorizedAccessException("Mantenimiento está reservado al administrador.");
            this.sesion = sesion;
            InitializeComponent();
        }

        private void dgvUsuarios_CurrentCellChanged(object sender, EventArgs e)
        {
            var fila = dgvUsuarios.CurrentRow?.DataBoundItem as DataRowView;
            MostrarEstadoBoton(dgvUsuarios, btnEstadoUsuario);
            btnActualizarUsuario.Enabled = fila != null;
            btnGuardarUsuario.Enabled = fila == null;
            idUsuario = fila == null ? (int?)null : (int)fila["IdUsuario"];
            if (fila == null) return;

            txtUsuario.Text = (string)fila["Usuario"];
            txtNombreCompleto.Text = (string)fila["Nombre"];
            txtContrasena.Clear();
            cmbRol.SelectedIndex = (byte)fila["IdRol"] - 1;
            cmbOdontologo.SelectedIndex = -1;
            if (fila["IdOdontologo"] != DBNull.Value)
                cmbOdontologo.SelectedValue = (int)fila["IdOdontologo"];
        }

        private static void MostrarEstadoBoton(DataGridView tabla, Guna.UI2.WinForms.Guna2Button boton)
        {
            var fila = tabla.CurrentRow?.DataBoundItem as DataRowView;
            boton.Enabled = fila != null;
            boton.Text = fila == null ? "Estado" : (bool)fila["Activo"] ? "Desactivar" : "Activar";
            boton.ForeColor = fila != null && !(bool)fila["Activo"] ? Color.SeaGreen : Color.Firebrick;
        }

        private void dgvOdontologos_CurrentCellChanged(object sender, EventArgs e)
        {
            MostrarEstadoBoton(dgvOdontologos, btnEliminarOdontologo);
        }

        private void dgvTratamientos_CurrentCellChanged(object sender, EventArgs e)
        {
            MostrarEstadoBoton(dgvTratamientos, btnEliminarTratamiento);
        }

        private void ListarUsuarios()
        {
            dgvUsuarios.DataSource = acceso.ListarUsuarios(sesion);
            foreach (string columna in new[] { "IdUsuario", "IdRol", "IdOdontologo" })
                dgvUsuarios.Columns[columna].Visible = false;
            LimpiarUsuario();
        }

        private void LimpiarUsuario()
        {
            dgvUsuarios.CurrentCell = null;
            dgvUsuarios.ClearSelection();
            idUsuario = null;
            txtNombreCompleto.Clear();
            txtUsuario.Clear();
            txtContrasena.Clear();
            cmbRol.SelectedIndex = -1;
            cmbOdontologo.SelectedIndex = -1;
            cmbOdontologo.Enabled = false;
            btnGuardarUsuario.Enabled = true;
            btnActualizarUsuario.Enabled = false;
            MostrarEstadoBoton(dgvUsuarios, btnEstadoUsuario);
        }

        private void btnLimpiarUsuario_Click(object sender, EventArgs e)
        {
            LimpiarUsuario();
        }

        private void btnGuardarUsuario_Click(object sender, EventArgs e)
        {
            GuardarUsuario(null);
        }

        private void btnActualizarUsuario_Click(object sender, EventArgs e)
        {
            if (idUsuario.HasValue) GuardarUsuario(idUsuario);
        }

        private void btnEstadoUsuario_Click(object sender, EventArgs e)
        {
            CambiarEstado(dgvUsuarios, "IdUsuario", RegistroAdministrativo.Usuario, "la cuenta", ListarUsuarios);
        }

        private void cmbRol_SelectedIndexChanged(object sender, EventArgs e)
        {
            cmbOdontologo.Enabled = cmbRol.SelectedIndex == (int)RolUsuario.Odontologo - 1;
            if (!cmbOdontologo.Enabled) cmbOdontologo.SelectedIndex = -1;
        }

        private void GuardarUsuario(int? registro)
        {
            if (cmbRol.SelectedIndex < 0)
            {
                MessageBox.Show(this, "Selecciona un rol.", "DentoTacna");
                return;
            }
            var rolUsuario = (RolUsuario)(cmbRol.SelectedIndex + 1);
            int? odontologo = cmbOdontologo.SelectedValue as int?;
            try
            {
                acceso.GuardarUsuario(sesion, registro, txtUsuario.Text.Trim(), txtNombreCompleto.Text.Trim(),
                    rolUsuario, odontologo, txtContrasena.Text);
                ListarUsuarios();
                MessageBox.Show(this, "Usuario guardado.", "DentoTacna");
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, "DentoTacna");
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(this, ex.Number == 51011 ? ex.Message : "No se pudo guardar el usuario.", "DentoTacna");
            }
        }

        private void CambiarEstado(DataGridView tabla, string columnaId, RegistroAdministrativo entidad, string etiqueta, Action recargar)
        {
            var fila = tabla.CurrentRow?.DataBoundItem as DataRowView;
            if (fila == null) return;
            bool activar = !(bool)fila["Activo"];
            string operacion = activar ? "activar" : "desactivar";
            if (MessageBox.Show(this, "¿Quieres " + operacion + " " + etiqueta + "?", "Confirmar",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                acceso.CambiarEstado(sesion, entidad, (int)fila[columnaId], activar);
                recargar();
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                MessageBox.Show(this, ex.Number >= 51001 && ex.Number <= 51005 ? ex.Message : "No se pudo cambiar el estado.",
                    "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void mtdListarOdontologos()
        {
            dgvOdontologos.DataSource =
                objOdontologo.mtdListarOdontologos();

            dgvOdontologos.ClearSelection();
            dgvOdontologos.CurrentCell = null;
            var odontologos = ((DataTable)dgvOdontologos.DataSource).Copy();
            odontologos.Columns.Add("NombreVisible", typeof(string), "Nombres + ' ' + Apellidos");
            cmbOdontologo.DisplayMember = "NombreVisible";
            cmbOdontologo.ValueMember = "IdOdontologo";
            cmbOdontologo.DataSource = odontologos;
            cmbOdontologo.SelectedIndex = -1;
        }
        private void mtdListarTratamientos()
        {
            dgvTratamientos.DataSource =
                objTratamiento.mtdListarTratamientos();

            dgvTratamientos.ClearSelection();
            dgvTratamientos.CurrentCell = null;
        }
        private void mtdListarEspecialidades()
        {
            cmbEspecialidad.DataSource =
                objEspecialidad.mtdListarEspecialidades();

            cmbEspecialidad.DisplayMember = "Nombre";
            cmbEspecialidad.ValueMember = "IdEspecialidad";
            cmbEspecialidad.SelectedIndex = -1;
        }

        private void txtNombres_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsLetter(e.KeyChar) &&
                e.KeyChar != ' ' &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void txtApellidos_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsLetter(e.KeyChar) &&
                e.KeyChar != ' ' &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void txtCop_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void txtTelefono_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }
        private bool mtdValidarOdontologo()
        {
            string nombres = txtNombres.Text.Trim();
            string apellidos = txtApellidos.Text.Trim();
            string cop = txtCop.Text.Trim();
            string telefono = txtTelefono.Text.Trim();

            if (nombres == "")
            {
                MessageBox.Show("Ingrese los nombres");
                txtNombres.Focus();
                return false;
            }

            if (apellidos == "")
            {
                MessageBox.Show("Ingrese los apellidos.");
                txtApellidos.Focus();
                return false;
            }

            if (cop == "")
            {
                MessageBox.Show("Ingrese el número COP.");
                txtCop.Focus();
                return false;
            }


            if (telefono.Length != 9 ||
                telefono[0] != '9')
            {
                MessageBox.Show(
                    "El teléfono debe tener exactamente " +
                    "9 dígitos y comenzar con 9.");
                txtTelefono.Focus();
                return false;
            }

            if (cmbEspecialidad.SelectedIndex == -1 ||
                cmbEspecialidad.SelectedValue == null)
            {
                MessageBox.Show(
                    "Seleccione una especialidad.");
                cmbEspecialidad.Focus();
                return false;
            }

            return true;
        }

        private void btnGuardarOdontologo_Click(object sender, EventArgs e)
        {
            if (!mtdValidarOdontologo())
                return;

            try
            {
                clsOdontologo odontologo = new clsOdontologo();

                odontologo.nombres = txtNombres.Text.Trim();
                odontologo.apellidos = txtApellidos.Text.Trim();
                odontologo.numeroCOP = txtCop.Text.Trim();
                odontologo.telefono = txtTelefono.Text.Trim();

                odontologo.idEspecialidad =
                    Convert.ToInt32(cmbEspecialidad.SelectedValue);

                objOdontologo.mtdRegistrarOdontologo(odontologo);

                MessageBox.Show(
                    "Odontólogo registrado correctamente.");

                mtdListarOdontologos();
                mtdLimpiarOdontologo();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnActualizar_Click(object sender, EventArgs e)
        {
            if (idOdontologo == -1)
            {
                MessageBox.Show(
                    "Seleccione un odontólogo para actualizar.");
                return;
            }

            if (!mtdValidarOdontologo())
                return;

            try
            {
                clsOdontologo odontologo = new clsOdontologo();

                odontologo.idOdontologo = idOdontologo;
                odontologo.nombres = txtNombres.Text.Trim();
                odontologo.apellidos = txtApellidos.Text.Trim();
                odontologo.numeroCOP = txtCop.Text.Trim();
                odontologo.telefono = txtTelefono.Text.Trim();

                odontologo.idEspecialidad =
                    Convert.ToInt32(cmbEspecialidad.SelectedValue);

                objOdontologo.mtdActualizarOdontologo(odontologo);

                MessageBox.Show(
                    "Odontólogo actualizado correctamente.");

                mtdListarOdontologos();
                mtdLimpiarOdontologo();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnEliminarOdontologo_Click(object sender, EventArgs e)
        {
            CambiarEstado(dgvOdontologos, "IdOdontologo", RegistroAdministrativo.Odontologo, "al odontólogo", () =>
            {
                mtdListarOdontologos();
                mtdLimpiarOdontologo();
            });
        }

        private void dgvOdontologos_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            DataGridViewRow fila =
                dgvOdontologos.Rows[e.RowIndex];

            if (fila.IsNewRow)
                return;

            idOdontologo = Convert.ToInt32(
                fila.Cells["IdOdontologo"].Value);

            txtNombres.Text = Convert.ToString(
                fila.Cells["Nombres"].Value);

            txtApellidos.Text = Convert.ToString(
                fila.Cells["Apellidos"].Value);

            txtCop.Text = Convert.ToString(
                fila.Cells["NumeroCOP"].Value);

            txtTelefono.Text = Convert.ToString(
                fila.Cells["Telefono"].Value);

            cmbEspecialidad.SelectedValue =Convert.ToInt32(fila.Cells["IdEspecialidad"].Value);
            
        }
        private void mtdLimpiarOdontologo()
        {
            txtNombres.Clear();
            txtApellidos.Clear();
            txtCop.Clear();
            txtTelefono.Clear();

            cmbEspecialidad.SelectedIndex = -1;
            idOdontologo = -1;

            dgvOdontologos.ClearSelection();
            dgvOdontologos.CurrentCell = null;
        }
        private bool mtdValidarTratamiento()
        {
            string nombre = txtNombreTratamiento.Text.Trim();
            string descripcion = txtDescripcion.Text.Trim();
            string textoPrecio = txtPrecio.Text.Trim();

            if (nombre == "")
            {
                MessageBox.Show(
                    "Ingrese el nombre del tratamiento.");
                txtNombreTratamiento.Focus();
                return false;
            }

            if (textoPrecio == "")
            {
                MessageBox.Show("Ingrese el precio");
                txtPrecio.Focus();
                return false;
            }

            if(descripcion=="")
            {
                MessageBox.Show("Ingrese la descripción del tratamiento");
                txtDescripcion.Focus();
                return false;
            }

            if (!decimal.TryParse(txtPrecio.Text, out decimal precio) || precio<=0)
            {
                MessageBox.Show("Ingrese un precio válido");
                txtPrecio.Focus();
                return false;
            }

            return true;
        }

        private void btnGuardarTratamiento_Click(object sender, EventArgs e)
        {

            if (!mtdValidarTratamiento())
                return;

            try
            {
                clsTratamiento tratamiento = new clsTratamiento();

                tratamiento.nombre =
                    txtNombreTratamiento.Text.Trim();

                tratamiento.descripcion =
                    txtDescripcion.Text.Trim();

                tratamiento.precio = Convert.ToDecimal(txtPrecio.Text);

                tratamiento.duracionMin =
                    Convert.ToInt32(nudDuracion.Value);

                objTratamiento.mtdRegistrarTratamiento(tratamiento);

                MessageBox.Show(
                    "Tratamiento registrado correctamente.");

                mtdListarTratamientos();
                mtdLimpiarTratamiento();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnActualizarTratamiento_Click(object sender, EventArgs e)
        {
            if (idTratamiento == -1)
            {
                MessageBox.Show(
                    "Seleccione un tratamiento para actualizar");
                return;
            }

            decimal precio;

            if (!mtdValidarTratamiento())
                return;

            try
            {
                clsTratamiento tratamiento = new clsTratamiento();

                tratamiento.idTratamiento = idTratamiento;

                tratamiento.nombre =
                    txtNombreTratamiento.Text.Trim();

                tratamiento.descripcion =
                    txtDescripcion.Text.Trim();

                tratamiento.precio = Convert.ToDecimal(txtPrecio.Text);

                tratamiento.duracionMin =
                    Convert.ToInt32(nudDuracion.Value);

                objTratamiento.mtdActualizarTratamiento(tratamiento);

                MessageBox.Show(
                    "Tratamiento actualizado correctamente.");

                mtdListarTratamientos();
                mtdLimpiarTratamiento();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void btnEliminarTratamiento_Click(object sender, EventArgs e)
        {
            CambiarEstado(dgvTratamientos, "IdTratamiento", RegistroAdministrativo.Tratamiento, "el tratamiento", () =>
            {
                mtdListarTratamientos();
                mtdLimpiarTratamiento();
            });
        }

        private void dgvTratamientos_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
                return;

            DataGridViewRow fila =dgvTratamientos.Rows[e.RowIndex];

            if (fila.IsNewRow)
                return;

            idTratamiento = Convert.ToInt32(
                fila.Cells["IdTratamiento"].Value);

            txtNombreTratamiento.Text = Convert.ToString(
                fila.Cells["Nombre"].Value);

            txtDescripcion.Text = Convert.ToString(
                fila.Cells["Descripcion"].Value);

            decimal precio = Convert.ToDecimal(
                fila.Cells["Precio"].Value);

            txtPrecio.Text = precio.ToString(
                "0.00", CultureInfo.InvariantCulture);

            decimal duracion = Convert.ToDecimal(
                fila.Cells["DuracionMin"].Value);

            nudDuracion.Value = duracion;
        }
        private void mtdLimpiarTratamiento()
        {
            txtNombreTratamiento.Clear();
            txtPrecio.Clear();
            txtDescripcion.Clear();

            nudDuracion.Value = 30;
            idTratamiento = -1;

            dgvTratamientos.ClearSelection();
            dgvTratamientos.CurrentCell = null;
        }

        private void frmMantenimiento_Load(object sender, EventArgs e)
        {
            cmbRol.Items.AddRange(new[] { "Administrador", "Recepcionista", "Odontólogo" });
            mtdListarEspecialidades();
            mtdListarOdontologos();
            mtdLimpiarOdontologo();
            mtdLimpiarTratamiento();
            mtdListarTratamientos();
            ListarUsuarios();
            dgvOdontologos.Columns["IdOdontologo"].Visible = false;
            dgvOdontologos.Columns["IdEspecialidad"].Visible = false;
            dgvTratamientos.Columns["IdTratamiento"].Visible = false;
        }

        private void txtPrecio_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar !='.')
            {
                e.Handled = true;
            }
            if (e.KeyChar == '.' && txtPrecio.Text.Contains("."))
            {
                e.Handled = true;
            }
        }

        private void btnLimpiarDatOd_Click(object sender, EventArgs e)
        {
            mtdLimpiarOdontologo();
        }

        private void btnLimpiarDatTrat_Click(object sender, EventArgs e)
        {
            mtdLimpiarTratamiento();
        }

        private void txtNombreTratamiento_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsLetter(e.KeyChar) &&
                e.KeyChar != ' ' &&
                !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
            }
        }
    }
}
