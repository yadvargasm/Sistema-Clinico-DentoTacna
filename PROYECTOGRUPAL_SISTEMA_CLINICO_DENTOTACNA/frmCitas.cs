using System;
using System.Collections.Generic;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmCitas : Form
    {
        // textos de la primera opción de los filtros
        private const string TodosOdontologos = "Todos los odontólogos";
        private const string TodosEstados = "Todos los estados";

        // objetos de la capa de negocio que usa el formulario
        private readonly clsCita_N negocioCita = new clsCita_N();
        private readonly clsPaciente_N negocioPaciente = new clsPaciente_N();
        private readonly clsOdontologo_N negocioOdontologo = new clsOdontologo_N();
        private readonly clsTratamiento_N negocioTratamiento = new clsTratamiento_N();

        // cita que se está editando (null = cita nueva)
        private clsCita citaActual;
        private bool cargando;

        public frmCitas()
        {
            // aplica el diseño, deja el filtro en la fecha de hoy y carga los combos y las citas
            InitializeComponent();
            Tema.Aplicar(this);
            Tema.PintarEtiquetas(dgvCitas, "colEstado", "colRecordatorio");

            dtpFiltroFecha.ShowCheckBox = true;
            dtpFiltroFecha.Checked = true;
            dtpFiltroFecha.Value = DateTime.Today;

            dgvCitas.SelectionChanged += dgvCitas_SelectionChanged;
            if (CargarCombos()) CargarCitas(0);
        }

        public frmCitas(DateTime fecha, int idCita) : this()
        {
            // abre Citas en una fecha y con una cita seleccionada (lo usa el panel principal)
            dtpFiltroFecha.Checked = true;
            dtpFiltroFecha.Value = fecha.Date;
            CargarCitas(idCita);
        }

        private bool CargarCombos()
        {
            // llena los combos de pacientes, odontólogos, tratamientos y estados
            List<clsPaciente> pacientes;
            List<clsOdontologo> odontologos;
            List<clsTratamiento> tratamientos;
            List<clsEstadoCita> estados;
            try
            {
                pacientes = negocioPaciente.mtdListarPacientesActivos();
                odontologos = negocioOdontologo.mtdListarOdontologos();
                tratamientos = negocioTratamiento.mtdListarTratamientos();
                estados = negocioCita.mtdListarEstadosCita();
            }
            catch (Exception ex)
            {
                MostrarErrorBD("cargar los datos de las citas", ex);
                return false;
            }

            // combos del formulario: solo odontólogos activos para nuevas citas
            foreach (clsPaciente p in pacientes) cboPaciente.Items.Add(p);
            foreach (clsOdontologo o in odontologos)
            {
                if (o.activo) cboOdontologo.Items.Add(o);
            }
            foreach (clsTratamiento t in tratamientos) cboTratamiento.Items.Add(t);
            foreach (clsEstadoCita e in estados) cboEstado.Items.Add(e);

            // combos de filtro: incluyen a los odontólogos inactivos para ver sus citas antiguas
            cboFiltroOdontologo.Items.Add(TodosOdontologos);
            foreach (clsOdontologo o in odontologos) cboFiltroOdontologo.Items.Add(o);
            cboFiltroEstado.Items.Add(TodosEstados);
            foreach (clsEstadoCita e in estados) cboFiltroEstado.Items.Add(e);
            cboFiltroOdontologo.SelectedIndex = 0;
            cboFiltroEstado.SelectedIndex = 0;
            return true;
        }

        private void CargarCitas(int idSeleccionar)
        {
            // lee las citas con los filtros elegidos y las muestra en la grilla
            // leer los filtros (fecha sin marcar = todas las fechas)
            DateTime? fecha = dtpFiltroFecha.Checked ? dtpFiltroFecha.Value.Date : (DateTime?)null;
            int? idOdontologo = (cboFiltroOdontologo.SelectedItem as clsOdontologo)?.idOdontologo;
            int? idEstado = (cboFiltroEstado.SelectedItem as clsEstadoCita)?.idEstadoCita;

            List<clsCita> citas;
            try
            {
                citas = negocioCita.mtdListarCitas(fecha, idOdontologo, idEstado);
            }
            catch (Exception ex)
            {
                MostrarErrorBD("cargar las citas", ex);
                return;
            }

            // llenar la grilla y dejar seleccionada la cita indicada
            cargando = true;
            dgvCitas.Rows.Clear();
            DataGridViewRow seleccionar = null;
            foreach (clsCita c in citas)
            {
                int i = dgvCitas.Rows.Add(c.idCita, c.fecha.ToString("dd/MM/yyyy"), c.hora.ToString(@"hh\:mm"), c.paciente,
                                          c.telefono, c.tratamiento, c.odontologo, c.estado, c.recordatorio);
                dgvCitas.Rows[i].Tag = c;
                if (c.idCita == idSeleccionar || seleccionar == null) seleccionar = dgvCitas.Rows[i];
            }
            if (seleccionar != null) dgvCitas.CurrentCell = seleccionar.Cells[0];
            cargando = false;

            // mostrar el total y la cita seleccionada en el formulario
            lblRegistros.Text = citas.Count + (citas.Count == 1 ? " registro" : " registros");
            if (seleccionar != null) MostrarCita((clsCita)seleccionar.Tag);
            else LimpiarFormulario();
        }

        // vuelve a cargar las citas con los filtros
        private void btnBuscar_Click(object sender, EventArgs e) { CargarCitas(0); }

        private void dgvCitas_SelectionChanged(object sender, EventArgs e)
        {
            // al elegir una fila se muestran sus datos en el formulario
            if (cargando || dgvCitas.CurrentRow == null) return;
            clsCita c = dgvCitas.CurrentRow.Tag as clsCita;
            if (c != null) MostrarCita(c);
        }

        private void dgvCitas_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // doble clic: lleva el cursor al formulario para editar
            if (e.RowIndex >= 0) cboPaciente.Focus();
        }

        private void MostrarCita(clsCita c)
        {
            // pasa los datos de la cita a los controles del formulario
            citaActual = c;
            Seleccionar<clsPaciente>(cboPaciente, p => p.idPaciente == c.idPaciente);
            Seleccionar<clsOdontologo>(cboOdontologo, o => o.idOdontologo == c.idOdontologo);
            Seleccionar<clsTratamiento>(cboTratamiento, t => t.idTratamiento == c.idTratamiento);
            Seleccionar<clsEstadoCita>(cboEstado, s => s.idEstadoCita == c.idEstadoCita);
            dtpFecha.Value = c.fecha.Date;
            dtpHora.Value = DateTime.Today + c.hora;
            chkRecordarDiaAntes.Checked = c.recordarDiaAntes;
            chkMostrarPanel.Checked = c.mostrarEnPanel;
            txtObservaciones.Text = c.observaciones;
            // solo se puede cancelar si no está atendida ni cancelada
            btnEliminar.Enabled = c.idEstadoCita != clsEstadoCita.Atendida && c.idEstadoCita != clsEstadoCita.Cancelada;
        }

        private void LimpiarFormulario()
        {
            // deja el formulario listo para una cita nueva
            citaActual = null;
            cboPaciente.SelectedIndex = -1;
            cboOdontologo.SelectedIndex = -1;
            cboTratamiento.SelectedIndex = -1;
            Seleccionar<clsEstadoCita>(cboEstado, s => s.idEstadoCita == clsEstadoCita.Programada);

            // propone la próxima hora en punto (mínimo 09:00)
            DateTime hora = DateTime.Today.AddHours(Math.Max(9, DateTime.Now.Hour + 1));
            dtpFecha.Value = hora.Date;
            dtpHora.Value = hora;
            chkRecordarDiaAntes.Checked = true;
            chkMostrarPanel.Checked = true;
            txtObservaciones.Clear();
            btnEliminar.Enabled = false;
        }

        private static void Seleccionar<T>(ComboBox combo, Func<T, bool> coincide) where T : class
        {
            // selecciona en el combo el elemento que cumple la condición
            combo.SelectedIndex = -1;
            for (int i = 0; i < combo.Items.Count; i++)
            {
                T item = combo.Items[i] as T;
                if (item != null && coincide(item))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            // quita la selección de la grilla y limpia el formulario
            cargando = true;
            dgvCitas.ClearSelection();
            dgvCitas.CurrentCell = null;
            cargando = false;
            LimpiarFormulario();
            cboPaciente.Focus();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            // registra o actualiza la cita con los datos del formulario
            clsPaciente paciente = cboPaciente.SelectedItem as clsPaciente;
            clsOdontologo odontologo = cboOdontologo.SelectedItem as clsOdontologo;
            clsTratamiento tratamiento = cboTratamiento.SelectedItem as clsTratamiento;
            clsEstadoCita estado = cboEstado.SelectedItem as clsEstadoCita;

            // armar la cita con lo que se eligió en el formulario
            var c = new clsCita
            {
                idCita = citaActual != null ? citaActual.idCita : 0,
                idPaciente = paciente != null ? paciente.idPaciente : 0,
                idOdontologo = odontologo != null ? odontologo.idOdontologo : 0,
                idTratamiento = tratamiento != null ? tratamiento.idTratamiento : 0,
                idEstadoCita = estado != null ? estado.idEstadoCita : 0,
                piezaDental = citaActual != null ? citaActual.piezaDental : null,
                fecha = dtpFecha.Value.Date,
                hora = dtpHora.Value.TimeOfDay,
                observaciones = txtObservaciones.Text,
                recordarDiaAntes = chkRecordarDiaAntes.Checked,
                mostrarEnPanel = chkMostrarPanel.Checked,
            };

            // si cambió la fecha u hora, se pide confirmar la reprogramación
            bool reprograma = clsCita_N.EsReprogramacion(c, citaActual);
            if (reprograma && MessageBox.Show(
                    "¿Reprogramar la cita N.° " + c.idCita + " del " + citaActual.Inicio.ToString("dd/MM/yyyy HH:mm") +
                    " al " + (c.fecha + c.hora).ToString("dd/MM/yyyy HH:mm") + "?\n\nEl recordatorio volverá a quedar pendiente.",
                    "DentoTacna", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            // guardar con la capa de negocio; si no pasa una regla se muestra el motivo
            bool nueva = c.idCita == 0;
            string mensaje;
            try
            {
                if (!negocioCita.mtdGuardarCita(c, citaActual, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD("guardar la cita", ex);
                return;
            }

            // recargar la grilla con la cita guardada seleccionada
            MostrarEnFiltros(c);
            CargarCitas(c.idCita);
            Tema.Aviso(this, nueva ? "Cita N.° " + c.idCita + " registrada" : reprograma ? "Cita reprogramada" : "Cita actualizada");
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            // cancela la cita (no se borra) después de confirmar
            if (citaActual == null) return;
            if (MessageBox.Show("¿Cancelar la cita N.° " + citaActual.idCita + " de " + citaActual.paciente + " (" +
                                citaActual.Inicio.ToString("dd/MM/yyyy HH:mm") + ")?\n\nEl horario quedará libre.",
                                "DentoTacna", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            string mensaje;
            try
            {
                if (!negocioCita.mtdCancelarCita(citaActual, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD("cancelar la cita", ex);
                return;
            }

            // recargar la grilla para ver la cita como "Cancelada"
            int id = citaActual.idCita;
            if (cboFiltroEstado.SelectedItem is clsEstadoCita) cboFiltroEstado.SelectedIndex = 0;
            CargarCitas(id);
            Tema.Aviso(this, "Cita cancelada");
        }

        private void MostrarEnFiltros(clsCita c)
        {
            // ajusta los filtros para que la cita guardada se vea en la grilla
            if (dtpFiltroFecha.Checked) dtpFiltroFecha.Value = c.fecha.Date;
            clsOdontologo o = cboFiltroOdontologo.SelectedItem as clsOdontologo;
            if (o != null && o.idOdontologo != c.idOdontologo) cboFiltroOdontologo.SelectedIndex = 0;
            clsEstadoCita s = cboFiltroEstado.SelectedItem as clsEstadoCita;
            if (s != null && s.idEstadoCita != c.idEstadoCita) cboFiltroEstado.SelectedIndex = 0;
        }

        private void MostrarErrorBD(string accion, Exception ex)
        {
            // mensaje cuando no se puede conectar con la base de datos
            MessageBox.Show("No se pudo " + accion + ".\n\n" + ex.Message +
                            "\n\nRevise que la base de datos esté creada y la cadena \"DentoTacnaDB\" de App.config.",
                            "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
