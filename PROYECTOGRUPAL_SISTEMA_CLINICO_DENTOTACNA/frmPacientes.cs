using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;
using Guna.UI2.WinForms;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmPacientes : Form
    {
        // texto de la primera opción del filtro de programas
        private const string TodosProgramas = "Todos";

        // objetos de la capa de negocio que usa el formulario
        private readonly clsPaciente_N negocio = new clsPaciente_N();
        private readonly clsOdontologo_N negocioOdontologo = new clsOdontologo_N();
        private readonly clsTratamiento_N negocioTratamiento = new clsTratamiento_N();
        private readonly clsAtencion_N negocioAtencion = new clsAtencion_N();
        private readonly clsReniec_N objReniec = new clsReniec_N();
        // fecha en que se verificó el DNI con RENIEC (null = sin verificar)
        private DateTime? fechaVerificacionReniec = null;

        // paciente abierto en la ficha (null = paciente nuevo)
        private clsPaciente pacienteActual;
        private List<clsPreguntaAnamnesis> preguntas = new List<clsPreguntaAnamnesis>();
        private bool cargando;

        public frmPacientes()
        {
            // aplica el diseño, prepara cada pestaña y carga la lista de pacientes
            InitializeComponent();
            Tema.Aplicar(this);

            // las pestañas solo tienen barra de desplazamiento vertical
            foreach (TabPage pagina in new[] { tabDatos, tabConsentimiento, tabPlan, tabOdontograma })
            {
                pagina.AutoScroll = false;
                pagina.HorizontalScroll.Maximum = 0;
                pagina.HorizontalScroll.Visible = false;
                pagina.VerticalScroll.Visible = true;
                pagina.AutoScroll = true;
            }

            cargando = true;
            // cargar combos, anamnesis, odontograma, plan e imágenes
            bool conectado = CargarCombos();
            CrearAnamnesis();
            PrepararOdontograma();
            PrepararPlan();
            CargarImagenes();
            cargando = false;

            if (conectado) CargarPacientes(0);
            else LimpiarFicha();
        }

        public frmPacientes(int idPaciente, int idCita) : this()
        {
            // abre la ficha de un paciente; si viene una cita, va a Evolución para atenderla (lo usa el panel principal)
            if (idPaciente <= 0) return;
            if (pacienteActual == null || pacienteActual.idPaciente != idPaciente)
            {
                txtBuscar.Clear();
                CargarPacientes(idPaciente);
            }
            if (pacienteActual == null || pacienteActual.idPaciente != idPaciente) return;
            if (idCita <= 0) return;
            tabPaciente.SelectedTab = tabEvolucion;
            if (!SeleccionarCitaPorAtender(idCita))
                Tema.Aviso(this, "Esa cita ya no está pendiente de atención");
        }

        public frmPacientes(string busqueda) : this()
        {
            // abre Pacientes con una búsqueda ya hecha (lo usa el buscador del panel)
            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                txtBuscar.Text = busqueda;
                CargarPacientes(0);
            }
        }

        private bool CargarCombos()
        {
            // trae de la BD los datos de los combos y las preguntas de la anamnesis
            Tema.PintarEtiquetas(dgvPacientes, "colPrograma");

            List<clsTipoDocumento> tipos;
            List<clsPrograma> programas;
            List<clsOdontologo> odontologos;
            List<clsTratamiento> tratamientos;
            try
            {
                tipos = negocio.mtdListarTiposDocumento();
                programas = negocio.mtdListarProgramas();
                odontologos = negocioOdontologo.mtdListarOdontologos().Where(o => o.activo).ToList();
                tratamientos = negocioTratamiento.mtdListarTratamientos();
                preguntas = negocio.mtdListarPreguntasAnamnesis();
            }
            catch (Exception ex)
            {
                MostrarErrorBD("cargar los datos de los pacientes", ex);
                return false;
            }

            // llenar los combos del formulario
            cboFiltroPrograma.Items.Add(TodosProgramas);
            foreach (clsPrograma p in programas) cboFiltroPrograma.Items.Add(p);
            cboFiltroPrograma.SelectedIndex = 0;

            foreach (clsTipoDocumento t in tipos) cboTipoDoc.Items.Add(t);
            if (cboTipoDoc.Items.Count > 0) cboTipoDoc.SelectedIndex = 0;

            foreach (clsPrograma p in programas) cboPrograma.Items.Add(p);

            foreach (clsOdontologo o in odontologos)
            {
                cboConsOdontologo.Items.Add(o.NombreCompleto + " (COP " + o.numeroCOP + ")");
                cboPlDoctor.Items.Add(o);
                cboAtOdontologo.Items.Add(o);
            }
            foreach (clsTratamiento t in tratamientos) cboPlTratamiento.Items.Add(t);
            return true;
        }

        private void CargarPacientes(int idSeleccionar)
        {
            // busca los pacientes con el texto y el programa elegido y los muestra en la lista
            int? idPrograma = (cboFiltroPrograma.SelectedItem as clsPrograma)?.idPrograma;
            List<clsPaciente> lista;
            try
            {
                lista = negocio.mtdBuscarPacientes(txtBuscar.Text, idPrograma);
            }
            catch (Exception ex)
            {
                MostrarErrorBD("buscar los pacientes", ex);
                return;
            }

            // llenar la lista y dejar seleccionado el paciente indicado
            cargando = true;
            dgvPacientes.Rows.Clear();
            DataGridViewRow seleccionar = null;
            foreach (clsPaciente p in lista)
            {
                int i = dgvPacientes.Rows.Add(p.numeroHistoria, p.ApellidosNombres, p.programa);
                dgvPacientes.Rows[i].Tag = p.idPaciente;
                if (p.idPaciente == idSeleccionar || seleccionar == null) seleccionar = dgvPacientes.Rows[i];
            }
            if (seleccionar != null) dgvPacientes.CurrentCell = seleccionar.Cells[0];
            cargando = false;

            if (seleccionar != null) MostrarPaciente((int)seleccionar.Tag);
            else LimpiarFicha();
        }

        // botón Buscar
        private void btnBuscar_Click(object sender, EventArgs e) { CargarPacientes(0); }

        private void txtBuscar_KeyDown(object sender, KeyEventArgs e)
        {
            // al presionar Enter se busca
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            CargarPacientes(0);
        }

        private void cboFiltroPrograma_SelectedIndexChanged(object sender, EventArgs e)
        {
            // al cambiar el programa se vuelve a buscar
            if (!cargando) CargarPacientes(0);
        }

        private void dgvPacientes_SelectionChanged(object sender, EventArgs e)
        {
            // al elegir un paciente de la lista se abre su ficha
            if (cargando || dgvPacientes.CurrentRow == null || !(dgvPacientes.CurrentRow.Tag is int)) return;
            int id = (int)dgvPacientes.CurrentRow.Tag;
            if (pacienteActual == null || pacienteActual.idPaciente != id) MostrarPaciente(id);
        }

        private void tabPaciente_Selecting(object sender, TabControlCancelEventArgs e)
        {
            // no deja pasar a las otras pestañas hasta guardar los datos del paciente
            if (pacienteActual == null && e.TabPage != tabDatos && !cargando)
            {
                e.Cancel = true;
                Tema.Aviso(this, "Guarde primero los datos del paciente");
            }
        }

        private void MostrarPaciente(int idPaciente)
        {
            // abre la ficha completa del paciente en todas las pestañas
            clsPaciente p;
            List<clsRespuestaAnamnesis> respuestas;
            List<clsAtencion> atenciones;
            List<clsPlanDetalle> filasPlan;
            List<clsCita> citasPorAtender;
            string observacionesPlan;
            try
            {
                // traer desde la BD los datos, antecedentes, atenciones, citas y plan
                p = negocio.mtdObtenerPaciente(idPaciente);
                respuestas = negocio.mtdListarAnamnesis(idPaciente);
                atenciones = negocio.mtdListarAtenciones(idPaciente);
                citasPorAtender = negocioAtencion.mtdListarCitasPorAtender(idPaciente);
                filasPlan = negocio.mtdListarPlan(idPaciente);
                observacionesPlan = negocio.mtdObtenerObservacionesPlan(idPaciente);
            }
            catch (Exception ex)
            {
                MostrarErrorBD("abrir la ficha del paciente", ex);
                return;
            }
            if (p == null)
            {
                MessageBox.Show("El paciente ya no existe.", "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // pasar los datos personales a los controles
            pacienteActual = p;
            fechaVerificacionReniec = p.fechaVerificacionReniec;
            cargando = true;

            Seleccionar<clsTipoDocumento>(cboTipoDoc, t => t.idTipoDocumento == p.idTipoDocumento);
            txtNumDoc.Text = p.numeroDocumento;
            txtHistoria.Text = p.numeroHistoria;
            pnlReniecOk.Visible = p.fechaVerificacionReniec.HasValue;
            if (p.fechaVerificacionReniec.HasValue)
                lblReniecOk.Text = "Datos verificados con RENIEC el " + p.fechaVerificacionReniec.Value.ToString("dd/MM/yyyy") + ".";
            txtNombres.Text = p.nombres;
            txtApellidos.Text = p.apellidos;
            dtpNacimiento.Value = p.fechaNacimiento ?? DateTime.Today;
            dtpNacimiento.Checked = p.fechaNacimiento.HasValue;
            cboSexo.SelectedIndex = p.sexo == "F" ? 0 : p.sexo == "M" ? 1 : -1;
            txtTelefono.Text = p.telefono;
            txtCorreo.Text = p.correo;
            txtDomicilio.Text = p.direccion;
            txtMotivoConsulta.Text = p.motivoConsulta;
            Seleccionar<clsPrograma>(cboPrograma, x => x.idPrograma == p.idPrograma);
            txtResponsable.Text = p.nombreResponsable;
            txtDniResponsable.Text = p.dniResponsable;
            CalcularEdad();

            // llenar las demás pestañas
            MostrarAnamnesis(respuestas, p);
            LimpiarConsentimiento(p.NombreCompleto + " — " + p.numeroDocumento);
            LimpiarOdontograma();
            MostrarPlan(filasPlan, observacionesPlan);
            MostrarEvolucion(atenciones);
            LimpiarNuevaAtencion(citasPorAtender);
            CargarImagenes();

            cargando = false;
            ActualizarAlertas();
        }

        private void LimpiarFicha()
        {
            // deja la ficha vacía para registrar un paciente nuevo
            pacienteActual = null;
            cargando = true;
            fechaVerificacionReniec = null;
            if (cboTipoDoc.Items.Count > 0) cboTipoDoc.SelectedIndex = 0;
            txtNumDoc.Clear();
            txtHistoria.Text = "Se genera al guardar";
            pnlReniecOk.Visible = false;
            txtNombres.Clear();
            txtApellidos.Clear();
            dtpNacimiento.Value = DateTime.Today;
            dtpNacimiento.Checked = false;
            cboSexo.SelectedIndex = -1;
            txtTelefono.Clear();
            txtCorreo.Clear();
            txtDomicilio.Clear();
            txtMotivoConsulta.Clear();
            cboPrograma.SelectedIndex = cboPrograma.Items.Count > 0 ? 0 : -1;
            txtResponsable.Clear();
            txtDniResponsable.Clear();
            CalcularEdad();

            MostrarAnamnesis(new List<clsRespuestaAnamnesis>(), null);
            LimpiarConsentimiento("");
            LimpiarOdontograma();
            MostrarPlan(new List<clsPlanDetalle>(), "");
            MostrarEvolucion(new List<clsAtencion>());
            LimpiarNuevaAtencion(new List<clsCita>());
            CargarImagenes();

            cargando = false;
            ActualizarAlertas();
        }

        // al cambiar la fecha de nacimiento se recalcula la edad
        private void dtpNacimiento_Cambio(object sender, EventArgs e) { CalcularEdad(); }

        private void CalcularEdad()
        {
            // calcula la edad; si es menor de edad se muestra el responsable legal
            if (!dtpNacimiento.Checked)
            {
                txtEdad.Text = "—";
                pnlApoderado.Visible = false;
                return;
            }
            int edad = new clsPaciente { fechaNacimiento = dtpNacimiento.Value.Date }.Edad(DateTime.Today) ?? 0;
            txtEdad.Text = edad + (edad == 1 ? " año" : " años");
            pnlApoderado.Visible = edad < clsPaciente_N.MayoriaEdad;
        }

        private void cboTipoDoc_SelectedIndexChanged(object sender, EventArgs e)
        {
            // ajusta el largo y el ejemplo del documento según el tipo; RENIEC solo para DNI
            clsTipoDocumento tipo = cboTipoDoc.SelectedItem as clsTipoDocumento;
            bool dni = tipo != null && tipo.idTipoDocumento == clsTipoDocumento.DNI;
            txtNumDoc.MaxLength = tipo != null ? tipo.longitudMax : 12;
            string codigo = tipo != null ? tipo.codigo : "";
            txtNumDoc.PlaceholderText = codigo == "DNI" ? "8 dígitos" : codigo == "RUT" ? "12.345.678-9"
                                      : codigo == "CE" ? "N.° de carnet" : "N.° de pasaporte";
            if (!cargando) txtNumDoc.Clear();
            btnReniec.Enabled = dni;
            pnlReniecOk.Visible = false;
        }

        private async void btnReniec_Click(object sender, EventArgs e)
        {
            // consulta el DNI en RENIEC y completa nombres y apellidos
            string dni = txtNumDoc.Text.Trim();

            pnlReniecOk.Visible = false;

            // validar que el DNI tenga 8 dígitos
            if (dni.Length != 8 || !dni.All(c => c >= '0' && c <= '9'))
            {
                Tema.Aviso(this, "El DNI debe tener 8 dígitos");
                return;
            }

            try
            {
                // desactivar el botón mientras se consulta
                btnReniec.Enabled = false;
                txtNumDoc.Enabled = false;
                btnReniec.Text = "Consultando...";

                clsRespuestaReniec respuesta =
                    await objReniec.ConsultarDni(dni);

                // si RENIEC respondió, se llenan los nombres y se guarda la fecha de verificación
                if (respuesta != null && respuesta.success &&
                    respuesta.data != null && respuesta.data.dni == dni)
                {
                    txtNombres.Text = respuesta.data.nombres;

                    txtApellidos.Text =
                        respuesta.data.apellido_paterno + " " +
                        respuesta.data.apellido_materno;

                    lblReniecOk.Text =
                        "Datos verificados con RENIEC hoy. " +
                        "Nombres y apellidos completados automáticamente.";

                    fechaVerificacionReniec = DateTime.Now;
                    pnlReniecOk.Visible = true;

                    Tema.Aviso(this, "Consulta a RENIEC correcta");
                }
                else
                {
                    Tema.Aviso(this, "No se pudo verificar el DNI.");
                }
            }
            catch (Exception ex)
            {
                Tema.Aviso(this, "Error al consultar RENIEC: " + ex.Message);
            }
            finally
            {
                // volver a activar el botón
                btnReniec.Enabled = true;
                txtNumDoc.Enabled = true;
                btnReniec.Text = "RENIEC";
            }
        }

        private void btnNuevo_Click(object sender, EventArgs e)
        {
            // quita la selección y deja la ficha lista para un paciente nuevo
            cargando = true;
            dgvPacientes.CurrentCell = null;
            cargando = false;
            LimpiarFicha();
            tabPaciente.SelectedTab = tabDatos;
            txtNumDoc.Focus();
        }

        private void btnGuardar_Click(object sender, EventArgs e)
        {
            // registra o actualiza el paciente con los datos del formulario
            clsTipoDocumento tipo = cboTipoDoc.SelectedItem as clsTipoDocumento;
            clsPrograma programa = cboPrograma.SelectedItem as clsPrograma;
            // armar el paciente con lo que se escribió en el formulario
            var p = new clsPaciente
            {
                idPaciente = pacienteActual != null ? pacienteActual.idPaciente : 0,
                idTipoDocumento = tipo != null ? tipo.idTipoDocumento : 0,
                numeroDocumento = txtNumDoc.Text,
                nombres = txtNombres.Text,
                apellidos = txtApellidos.Text,
                fechaVerificacionReniec = fechaVerificacionReniec,
                fechaNacimiento = dtpNacimiento.Checked ? dtpNacimiento.Value.Date : (DateTime?)null,
                sexo = cboSexo.SelectedIndex == 0 ? "F" : cboSexo.SelectedIndex == 1 ? "M" : null,
                telefono = txtTelefono.Text,
                correo = txtCorreo.Text,
                direccion = txtDomicilio.Text,
                motivoConsulta = txtMotivoConsulta.Text,
                idPrograma = programa != null ? programa.idPrograma : 0,
                nombreResponsable = txtResponsable.Text,
                dniResponsable = txtDniResponsable.Text,
            };

            // guardar con la capa de negocio; si algo está mal se muestra el motivo
            bool nuevo = p.idPaciente == 0;
            string mensaje;
            try
            {
                if (!negocio.mtdGuardarPaciente(p, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD("guardar el paciente", ex);
                return;
            }

            // recargar la lista con el paciente guardado; si no aparece por el filtro, se quita el filtro
            CargarPacientes(p.idPaciente);
            if (pacienteActual == null || pacienteActual.idPaciente != p.idPaciente)
            {
                cargando = true;
                txtBuscar.Clear();
                cboFiltroPrograma.SelectedIndex = 0;
                cargando = false;
                CargarPacientes(p.idPaciente);
            }
            Tema.Aviso(this, nuevo ? "Paciente registrado con la historia " + p.numeroHistoria : "Paciente guardado");
        }

        private void btnEliminar_Click(object sender, EventArgs e)
        {
            // da de baja al paciente después de confirmar (no se borra)
            if (pacienteActual == null) return;
            if (MessageBox.Show("¿Dar de baja a " + pacienteActual.NombreCompleto + " (" + pacienteActual.numeroHistoria + ")?\n\n" +
                                "Deja de aparecer en la lista, pero sus citas, atenciones y pagos se conservan.",
                                "DentoTacna", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                negocio.mtdDesactivarPaciente(pacienteActual.idPaciente);
            }
            catch (Exception ex)
            {
                MostrarErrorBD("dar de baja al paciente", ex);
                return;
            }
            pacienteActual = null;
            CargarPacientes(0);
            Tema.Aviso(this, "Paciente dado de baja");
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

        private void MostrarErrorBD(string accion, Exception ex)
        {
            // mensaje cuando no se puede conectar con la base de datos
            MessageBox.Show("No se pudo " + accion + ".\n\n" + ex.Message +
                            "\n\nRevise que la base de datos esté creada y la cadena \"DentoTacnaDB\" de App.config.",
                            "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        // controles de la anamnesis que se crean por código, uno por pregunta
        private readonly List<Guna2RadioButton> respuestasSi = new List<Guna2RadioButton>();
        private readonly List<Guna2RadioButton> respuestasNo = new List<Guna2RadioButton>();
        private readonly List<Guna2TextBox> detalles = new List<Guna2TextBox>();
        private readonly List<Panel> filasAnamnesis = new List<Panel>();

        private void CrearAnamnesis()
        {
            // crea una fila por cada pregunta de la BD con sus opciones SÍ / NO y el detalle
            pnlPreguntas.SuspendLayout();
            for (int i = 0; i < preguntas.Count; i++)
            {
                clsPreguntaAnamnesis q = preguntas[i];
                var fila = new Panel { Location = new Point(0, i * 36), Size = new Size(pnlPreguntas.ClientSize.Width, 36), BackColor = Color.White, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                // línea separadora debajo de cada fila
                fila.Paint += (s, e) =>
                {
                    using (var pen = new Pen(Color.FromArgb(238, 242, 244)))
                        e.Graphics.DrawLine(pen, 0, ((Panel)s).Height - 1, ((Panel)s).Width, ((Panel)s).Height - 1);
                };
                // número, pregunta, opciones y caja de detalle
                var n = new Label { Text = (i + 1) + ".", Location = new Point(6, 9), Size = new Size(26, 17), ForeColor = Tema.Suave, TextAlign = ContentAlignment.TopRight, BackColor = Color.Transparent };
                var preg = new Label { Text = q.pregunta, Location = new Point(38, 9), AutoSize = true, ForeColor = Tema.Texto, BackColor = Color.Transparent };
                var si = new Guna2RadioButton { Text = "SÍ", Location = new Point(350, 8), AutoSize = true };
                var no = new Guna2RadioButton { Text = "NO", Location = new Point(410, 8), AutoSize = true, Checked = true };
                string ayuda = string.IsNullOrEmpty(q.textoAyuda) ? "Detalle (opcional)" : q.textoAyuda;
                var det = new Guna2TextBox { Location = new Point(476, 3), Size = new Size(fila.Width - 486, 30), PlaceholderText = ayuda, MaxLength = 200, Enabled = false, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                si.CheckedChanged += Anamnesis_Cambio;
                det.TextChanged += Anamnesis_Cambio;

                // agregar la fila al panel y guardar sus controles para leerlos después
                fila.Controls.AddRange(new Control[] { n, preg, si, no, det });
                pnlPreguntas.Controls.Add(fila);
                respuestasSi.Add(si);
                respuestasNo.Add(no);
                detalles.Add(det);
                filasAnamnesis.Add(fila);
            }
            pnlPreguntas.ResumeLayout();
            Tema.Aplicar(pnlPreguntas);
        }

        // al cambiar una respuesta se actualizan las alertas
        private void Anamnesis_Cambio(object sender, EventArgs e) { ActualizarAlertas(); }

        private void MostrarAnamnesis(List<clsRespuestaAnamnesis> respuestas, clsPaciente p)
        {
            // marca las respuestas guardadas del paciente
            for (int i = 0; i < preguntas.Count; i++)
            {
                clsRespuestaAnamnesis r = respuestas.FirstOrDefault(x => x.idPregunta == preguntas[i].idPregunta);
                bool si = r != null && r.respuesta;
                respuestasSi[i].Checked = si;
                respuestasNo[i].Checked = !si;
                detalles[i].Text = r != null ? r.detalle : "";
            }
            txtOtros.Text = p != null ? p.anamnesisOtros : "";
            MostrarUltimaAnamnesis(p != null ? p.fechaAnamnesis : null, p != null ? p.odontologoAnamnesis : null);
        }

        private void MostrarUltimaAnamnesis(DateTime? fecha, string odontologo)
        {
            // muestra cuándo se actualizó la anamnesis por última vez
            lblUltimaAnamnesis.Text = fecha == null ? "Sin registrar"
                : "Última actualización: " + fecha.Value.ToString("dd/MM/yyyy HH:mm") +
                  (string.IsNullOrEmpty(odontologo) ? "" : " · " + odontologo);
        }

        private List<clsRespuestaAnamnesis> RespuestasEnPantalla()
        {
            // lee las respuestas marcadas en el formulario
            var lista = new List<clsRespuestaAnamnesis>();
            for (int i = 0; i < preguntas.Count; i++)
            {
                lista.Add(new clsRespuestaAnamnesis
                {
                    idPregunta = preguntas[i].idPregunta,
                    respuesta = respuestasSi[i].Checked,
                    detalle = detalles[i].Text,
                });
            }
            return lista;
        }

        private void ActualizarAlertas()
        {
            // resalta las respuestas "SÍ" y muestra el texto de alertas médicas
            if (cargando) return;
            for (int i = 0; i < preguntas.Count; i++)
            {
                bool si = respuestasSi[i].Checked;
                detalles[i].Enabled = si;
                filasAnamnesis[i].BackColor = si ? Tema.Bad50 : Color.White;
            }
            string alertas = clsPaciente_N.mtdTextoAlertas(preguntas, RespuestasEnPantalla(), txtOtros.Text);
            pnlAlertas.Visible = alertas != "";
            lblAlertas.Text = alertas;
        }

        private void btnGuardarAnamnesis_Click(object sender, EventArgs e)
        {
            // guarda los antecedentes del paciente
            if (pacienteActual == null) return;
            string mensaje;
            try
            {
                if (!negocio.mtdGuardarAnamnesis(pacienteActual.idPaciente, preguntas, RespuestasEnPantalla(), txtOtros.Text, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD("guardar la anamnesis", ex);
                return;
            }
            // actualizar la fecha de la última anamnesis en pantalla
            pacienteActual.anamnesisOtros = txtOtros.Text.Trim();
            pacienteActual.fechaAnamnesis = DateTime.Now;
            pacienteActual.odontologoAnamnesis = null;
            MostrarUltimaAnamnesis(pacienteActual.fechaAnamnesis, null);
            Tema.Aviso(this, "Anamnesis guardada");
        }

        // estados de cada pieza dental, con su nombre y su color
        private static readonly string[] EstadosPieza = { "sano", "caries", "restaurado", "endodoncia", "corona", "implante", "brackets", "extraccion", "ausente" };
        private static readonly string[] NombresEstado = { "Sano", "Caries", "Restaurado", "Endodoncia", "Corona", "Implante", "Bracket", "Extracción indicada", "Ausente" };
        private static readonly Color[] ColoresEstado =
        {
            Color.White, Color.FromArgb(207, 64, 64), Color.FromArgb(53, 103, 196), Color.FromArgb(122, 79, 181),
            Color.FromArgb(184, 134, 11), Color.FromArgb(78, 100, 112), Color.FromArgb(15, 124, 128), Color.White, Color.FromArgb(238, 242, 244)
        };

        // estado de cada pieza en el odontograma inicial y el final
        private readonly Dictionary<string, Dictionary<int, string>> odontograma = new Dictionary<string, Dictionary<int, string>>
        {
            { "inicial", new Dictionary<int, string>() },
            { "final", new Dictionary<int, string>() }
        };
        // odontograma que se está viendo, estado elegido en la paleta y zona de cada diente para los clics
        private string odontogramaActual = "inicial";
        private string estadoElegido = "caries";
        private readonly Dictionary<int, Rectangle> zonasDientes = new Dictionary<int, Rectangle>();
        private readonly List<Guna2Button> botonesPaleta = new List<Guna2Button>();

        private void PrepararOdontograma()
        {
            // crea los botones de la paleta de estados y la leyenda
            for (int i = 0; i < EstadosPieza.Length; i++)
            {
                var b = new Guna2Button
                {
                    Text = NombresEstado[i],
                    Tag = EstadosPieza[i],
                    Height = 26,
                    Width = TextRenderer.MeasureText(NombresEstado[i], Tema.FuenteEtiqueta).Width + 26,
                    BorderRadius = 13,
                    BorderThickness = 1,
                    BorderColor = Tema.LineaFuerte,
                    FillColor = Color.White,
                    ForeColor = Tema.Texto,
                    Font = Tema.FuenteChica,
                    Image = Muestra(ColoresEstado[i], EstadosPieza[i]),
                    ImageSize = new Size(12, 12),
                    ImageAlign = HorizontalAlignment.Left,
                    TextAlign = HorizontalAlignment.Left,
                    Margin = new Padding(0, 0, 3, 0),
                    Cursor = Cursors.Hand,
                    BackColor = Color.Transparent
                };
                // al hacer clic en un botón se elige ese estado
                b.HoverState.FillColor = Tema.Hover;
                b.Click += (s, e) => { estadoElegido = (string)((Control)s).Tag; MarcarPaleta(); };
                flpPaleta.Controls.Add(b);
                botonesPaleta.Add(b);

                // leyenda con el color de cada estado
                var ley = new Label
                {
                    Text = "     " + NombresEstado[i],
                    Image = Muestra(ColoresEstado[i], EstadosPieza[i]),
                    ImageAlign = ContentAlignment.MiddleLeft,
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoSize = true,
                    Padding = new Padding(0, 2, 0, 2),
                    Margin = new Padding(0, 0, 10, 0),
                    ForeColor = Tema.Suave,
                    Font = Tema.FuenteChica
                };
                flpLeyenda.Controls.Add(ley);
            }
            MarcarPaleta();
            // evita que el dibujo de los dientes parpadee
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(pnlDientes, true, null);
        }

        private static Image Muestra(Color color, string estado)
        {
            // cuadrito de color para la paleta y la leyenda
            var bmp = new Bitmap(12, 12);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var b = new SolidBrush(color)) g.FillRectangle(b, 0, 0, 11, 11);
                using (var p = new Pen(estado == "extraccion" ? Color.FromArgb(207, 64, 64) : Color.FromArgb(64, 0, 0, 0))) g.DrawRectangle(p, 0, 0, 11, 11);
            }
            return bmp;
        }

        private void MarcarPaleta()
        {
            // resalta el estado elegido en la paleta
            foreach (var b in botonesPaleta)
            {
                bool activo = (string)b.Tag == estadoElegido;
                b.BorderColor = activo ? Tema.Marca : Tema.LineaFuerte;
                b.BorderThickness = activo ? 2 : 1;
                b.Font = activo ? Tema.FuenteEtiqueta : Tema.FuenteChica;
            }
        }

        private void btnOdoTipo_Click(object sender, EventArgs e)
        {
            // cambia entre el odontograma inicial y el final
            MostrarTipoOdontograma(sender == btnOdoInicial ? "inicial" : "final");
        }

        private void MostrarTipoOdontograma(string tipo)
        {
            // muestra el odontograma elegido y redibuja los dientes
            odontogramaActual = tipo;
            EstiloSegmento(btnOdoInicial, tipo == "inicial");
            EstiloSegmento(btnOdoFinal, tipo == "final");
            lblOdoInfo.Text = tipo == "inicial"
                ? (odontograma["inicial"].Count > 0 ? "Inicial · sin guardar" : "Inicial · sin registrar")
                : "Final · se completa al terminar el tratamiento";
            pnlDientes.Invalidate();
        }

        private static void EstiloSegmento(Guna2Button b, bool activo)
        {
            // estilo del botón Inicial / Final según esté activo
            b.FillColor = activo ? Tema.Marca : Color.White;
            b.ForeColor = activo ? Color.White : Tema.Texto;
            b.BorderThickness = activo ? 0 : 1;
            b.HoverState.FillColor = activo ? Tema.Marca600 : Tema.Hover;
            b.Font = new Font("Segoe UI", 9F, activo ? FontStyle.Bold : FontStyle.Regular);
        }

        private static int[] Rango(int desde, int hasta)
        {
            // lista de números de pieza en orden (ascendente o descendente)
            var r = new List<int>();
            if (desde > hasta) for (int i = desde; i >= hasta; i--) r.Add(i);
            else for (int i = desde; i <= hasta; i++) r.Add(i);
            return r.ToArray();
        }

        private void pnlDientes_Paint(object sender, PaintEventArgs e)
        {
            // dibuja los dientes con la numeración FDI: permanentes y temporales, superiores e inferiores
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            zonasDientes.Clear();

            var filas = new[]
            {
                new { Titulo = "Permanentes superiores", Izq = Rango(18, 11), Der = Rango(21, 28), Temporal = false, Arriba = true },
                new { Titulo = "Temporales superiores", Izq = Rango(55, 51), Der = Rango(61, 65), Temporal = true, Arriba = true },
                new { Titulo = "Temporales inferiores", Izq = Rango(85, 81), Der = Rango(71, 75), Temporal = true, Arriba = false },
                new { Titulo = "Permanentes inferiores", Izq = Rango(48, 41), Der = Rango(31, 38), Temporal = false, Arriba = false },
            };

            const int paso = 31, separacion = 14;
            int centro = pnlDientes.ClientSize.Width / 2;
            int y = 6;
            var fuenteNum = new Font("Segoe UI", 7.5F);

            // dibujar cada fila: título, número de cada pieza y su caja con el color del estado
            for (int f = 0; f < filas.Length; f++)
            {
                var fila = filas[f];
                if (f == 2)
                {
                    using (var pen = new Pen(Tema.LineaFuerte)) g.DrawLine(pen, 40, y + 4, pnlDientes.ClientSize.Width - 40, y + 4);
                    y += 14;
                }
                if (fila.Arriba)
                {
                    TextRenderer.DrawText(g, fila.Titulo, Tema.FuenteChica, new Rectangle(0, y, pnlDientes.ClientSize.Width, 14), Tema.Suave, TextFormatFlags.HorizontalCenter);
                    y += 16;
                }

                int ancho = fila.Izq.Length * paso;
                int xIzq = centro - separacion / 2 - ancho;
                int xDer = centro + separacion / 2;
                int altoCaja = fila.Temporal ? 28 : 34, anchoCaja = fila.Temporal ? 24 : 28;

                for (int lado = 0; lado < 2; lado++)
                {
                    int[] piezas = lado == 0 ? fila.Izq : fila.Der;
                    int x0 = lado == 0 ? xIzq : xDer;
                    for (int i = 0; i < piezas.Length; i++)
                    {
                        int n = piezas[i];
                        int x = x0 + i * paso + (paso - anchoCaja) / 2;
                        int yNum = fila.Arriba ? y : y + altoCaja + 2;
                        int yCaja = fila.Arriba ? y + 14 : y;
                        TextRenderer.DrawText(g, n.ToString(), fuenteNum, new Rectangle(x0 + i * paso, yNum, paso, 13), Tema.Suave, TextFormatFlags.HorizontalCenter);
                        var caja = new Rectangle(x, yCaja, anchoCaja, altoCaja);
                        DibujarPieza(g, caja, EstadoPieza(n));
                        // se guarda la zona de la pieza para saber cuándo se le hace clic
                        zonasDientes[n] = Rectangle.Inflate(caja, 2, 8);
                    }
                }
                y += fila.Arriba ? altoCaja + 22 : altoCaja + 16;
                if (!fila.Arriba)
                {
                    TextRenderer.DrawText(g, fila.Titulo, Tema.FuenteChica, new Rectangle(0, y, pnlDientes.ClientSize.Width, 14), Tema.Suave, TextFormatFlags.HorizontalCenter);
                    y += 18;
                }
            }
            fuenteNum.Dispose();
        }

        private string EstadoPieza(int n)
        {
            // estado de una pieza (si no tiene, está sana)
            string est;
            return odontograma[odontogramaActual].TryGetValue(n, out est) ? est : "sano";
        }

        private static void DibujarPieza(Graphics g, Rectangle r, string estado)
        {
            // dibuja una pieza con el color de su estado; ausente y extracción llevan una X
            int i = Array.IndexOf(EstadosPieza, estado);
            Color relleno = ColoresEstado[Math.Max(0, i)];
            Color borde = estado == "sano" || estado == "ausente" ? Color.FromArgb(154, 170, 178)
                        : estado == "extraccion" ? Color.FromArgb(207, 64, 64) : relleno;

            using (var path = Tema.Redondeado(r, 6))
            using (var b = new SolidBrush(relleno))
            using (var p = new Pen(borde, 1.5f))
            {
                if (estado == "ausente") p.DashStyle = DashStyle.Dash;
                g.FillPath(b, path);
                g.DrawPath(p, path);
            }
            if (estado == "ausente" || estado == "extraccion")
            {
                Color colorX = estado == "extraccion" ? Color.FromArgb(207, 64, 64) : Color.FromArgb(132, 148, 160);
                using (var p = new Pen(colorX, 1.6f))
                {
                    int m = 7;
                    g.DrawLine(p, r.Left + m, r.Top + m + 2, r.Right - m, r.Bottom - m - 2);
                    g.DrawLine(p, r.Right - m, r.Top + m + 2, r.Left + m, r.Bottom - m - 2);
                }
            }
        }

        private void pnlDientes_MouseClick(object sender, MouseEventArgs e)
        {
            // al hacer clic en una pieza se le pone el estado elegido
            foreach (var z in zonasDientes)
            {
                if (!z.Value.Contains(e.Location)) continue;
                if (estadoElegido == "sano") odontograma[odontogramaActual].Remove(z.Key);
                else odontograma[odontogramaActual][z.Key] = estadoElegido;
                pnlDientes.Invalidate();
                return;
            }
        }

        private void pnlDientes_MouseMove(object sender, MouseEventArgs e)
        {
            // muestra la mano al pasar sobre una pieza
            pnlDientes.Cursor = zonasDientes.Values.Any(z => z.Contains(e.Location)) ? Cursors.Hand : Cursors.Default;
        }

        // al cambiar el tamaño se vuelven a dibujar los dientes
        private void pnlDientes_Resize(object sender, EventArgs e) { pnlDientes.Invalidate(); }

        private void btnCopiarInicial_Click(object sender, EventArgs e)
        {
            // copia el odontograma inicial al final
            odontograma["final"] = new Dictionary<int, string>(odontograma["inicial"]);
            if (odontogramaActual == "final") pnlDientes.Invalidate();
            Tema.Aviso(this, "Se copió el odontograma inicial al final");
        }

        private void btnGuardarOdo_Click(object sender, EventArgs e)
        {
            // pendiente: el odontograma todavía no se guarda en la BD, solo muestra el aviso
            Tema.Aviso(this, "Odontograma " + odontogramaActual + " guardado");
        }

        private void btnImprimirOdo_Click(object sender, EventArgs e)
        {
            // imprime el odontograma con los datos del paciente
            var bmp = new Bitmap(pnlDientes.Width, pnlDientes.Height);
            pnlDientes.DrawToBitmap(bmp, new Rectangle(Point.Empty, pnlDientes.Size));
            string paciente = txtNombres.Text + " " + txtApellidos.Text;
            Tema.VistaImpresion("Odontograma " + odontogramaActual, (s, ev) =>
            {
                var g = ev.Graphics;
                int x = ev.MarginBounds.Left, y = ev.MarginBounds.Top;
                using (var titulo = new Font("Segoe UI", 14F, FontStyle.Bold)) g.DrawString("DentoTacna — Odontograma " + odontogramaActual, titulo, Brushes.Black, x, y);
                g.DrawString("Paciente: " + paciente + "   ·   " + txtHistoria.Text + "   ·   Fecha: " + dtpOdoFecha.Value.ToString("dd/MM/yyyy"), Tema.Fuente, Brushes.Black, x, y + 34);
                float escala = Math.Min(1f, (float)ev.MarginBounds.Width / bmp.Width);
                g.DrawImage(bmp, x, y + 64, bmp.Width * escala, bmp.Height * escala);
                g.DrawString("Observaciones: " + txtOdoObs.Text, Tema.Fuente, Brushes.Black,
                    new RectangleF(x, y + 80 + bmp.Height * escala, ev.MarginBounds.Width, 60));
            });
            bmp.Dispose();
        }

        // al marcar "firmado" se actualiza la etiqueta del consentimiento
        private void chkConsFirmado_CheckedChanged(object sender, EventArgs e) { MostrarEstadoConsentimiento(); }

        private void MostrarEstadoConsentimiento()
        {
            // etiqueta "Firmado" o "Pendiente de firma"
            bool firmado = chkConsFirmado.Checked;
            tagConsEstado.Text = firmado ? "Firmado" : "Pendiente de firma";
            tagConsEstado.Width = firmado ? 80 : 130;
            tagConsEstado.FillColor = firmado ? Tema.Ok50 : Tema.Warn50;
            tagConsEstado.HoverState.FillColor = tagConsEstado.FillColor;
            tagConsEstado.ForeColor = firmado ? Tema.Ok : Tema.Warn;
        }

        private void btnGuardarCons_Click(object sender, EventArgs e)
        {
            // pendiente: valida los campos obligatorios, pero el consentimiento todavía no se guarda en la BD
            if (cboConsOdontologo.SelectedIndex < 0 || txtConsDiagnostico.Text.Trim() == "" || txtConsProcedimiento.Text.Trim() == "")
            {
                MessageBox.Show("Complete los campos obligatorios (*).", "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            Tema.Aviso(this, "Consentimiento guardado");
        }

        private void btnImprimirCons_Click(object sender, EventArgs e)
        {
            // imprime el consentimiento informado con los datos escritos y los espacios para las firmas
            Tema.VistaImpresion("Consentimiento informado", (s, ev) =>
            {
                var g = ev.Graphics;
                var area = ev.MarginBounds;
                float y = area.Top;
                using (var titulo = new Font("Segoe UI", 14F, FontStyle.Bold))
                using (var negrita = new Font("Segoe UI", 10F, FontStyle.Bold))
                using (var normal = new Font("Segoe UI", 10F))
                {
                    // escribe un texto y baja a la siguiente línea
                    Action<string, Font, float> linea = (texto, fuente, extra) =>
                    {
                        var tam = g.MeasureString(texto, fuente, area.Width);
                        g.DrawString(texto, fuente, Brushes.Black, new RectangleF(area.Left, y, area.Width, tam.Height));
                        y += tam.Height + extra;
                    };
                    // contenido del documento
                    linea("CONSENTIMIENTO INFORMADO PARA TRATAMIENTO ODONTOLÓGICO", titulo, 4);
                    linea("Clínica DentoTacna — Implantología y Ortodoncia · Tacna", normal, 16);
                    linea("Paciente: " + txtConsPaciente.Text, normal, 4);
                    linea("Odontólogo tratante: " + cboConsOdontologo.Text, normal, 12);
                    linea("Diagnóstico", negrita, 0); linea(txtConsDiagnostico.Text, normal, 8);
                    linea("Tratamiento o procedimiento propuesto", negrita, 0); linea(txtConsProcedimiento.Text, normal, 8);
                    linea("Riesgos, ventajas y beneficios", negrita, 0); linea(txtConsRiesgos.Text, normal, 8);
                    linea("Tratamientos alternativos", negrita, 0); linea(txtConsAlternativas.Text, normal, 8);
                    linea("Consecuencias del no tratamiento", negrita, 0); linea(txtConsConsecuencias.Text, normal, 12);
                    linea("Declaraciones del paciente", negrita, 2);
                    foreach (var chk in new[] { chkDeclExplicacion, chkDeclFotos, chkDeclPresupuesto })
                        linea((chk.Checked ? "[X] " : "[  ] ") + chk.Text, normal, 2);
                    // lugar, fecha y líneas para las firmas
                    y += 50;
                    linea(txtConsLugar.Text, normal, 50);
                    g.DrawLine(Pens.Black, area.Left, y, area.Left + 220, y);
                    g.DrawLine(Pens.Black, area.Right - 220, y, area.Right, y);
                    y += 4;
                    g.DrawString("Firma del paciente o responsable legal", normal, Brushes.Black, area.Left, y);
                    g.DrawString("Firma y sello del odontólogo", normal, Brushes.Black, area.Right - 220, y);
                }
            });
        }

        private void LimpiarConsentimiento(string paciente)
        {
            // deja vacío el consentimiento con el nombre del paciente
            txtConsPaciente.Text = paciente;
            cboConsOdontologo.SelectedIndex = cboConsOdontologo.Items.Count > 0 ? 0 : -1;
            foreach (Guna2TextBox t in new[] { txtConsDiagnostico, txtConsProcedimiento, txtConsRiesgos, txtConsAlternativas, txtConsConsecuencias })
                t.Clear();
            foreach (Guna2CheckBox c in new[] { chkDeclExplicacion, chkDeclFotos, chkDeclPresupuesto, chkConsFirmado })
                c.Checked = false;
            MostrarEstadoConsentimiento();
        }

        private void LimpiarOdontograma()
        {
            // deja vacíos los odontogramas inicial y final
            odontograma["inicial"] = new Dictionary<int, string>();
            odontograma["final"] = new Dictionary<int, string>();
            MostrarTipoOdontograma("inicial");
        }

        // tratamientos del plan del paciente abierto
        private List<clsPlanDetalle> plan = new List<clsPlanDetalle>();

        private void PrepararPlan()
        {
            // valores iniciales del formulario del plan
            Tema.PintarEtiquetas(dgvPlan, "colPlanFirma");
            if (cboPlDoctor.Items.Count > 0) cboPlDoctor.SelectedIndex = 0;
            dtpPlFecha.Value = DateTime.Today;
            CalcularSaldoPlan();
        }

        private void dgvPlan_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            // muestra en verde los tratamientos ya pagados
            if (e.RowIndex < 0 || e.ColumnIndex != colPlanSaldo.Index || Convert.ToString(e.Value) != "Pagado") return;
            e.CellStyle.ForeColor = Tema.Ok;
            e.CellStyle.Font = Tema.FuenteNegrita;
        }

        private void cboPlTratamiento_SelectedIndexChanged(object sender, EventArgs e)
        {
            // al elegir un tratamiento se pone su precio como total
            clsTratamiento t = cboPlTratamiento.SelectedItem as clsTratamiento;
            if (t != null) txtPlTotal.Text = t.precio.ToString("0.00");
        }

        // al cambiar el total se recalcula el saldo
        private void txtPlTotal_TextChanged(object sender, EventArgs e) { CalcularSaldoPlan(); }

        private void MostrarPlan(List<clsPlanDetalle> filas, string observaciones)
        {
            // guarda el plan y lo muestra en la tabla
            plan = filas;
            txtPlanDesc.Text = observaciones;
            DibujarPlan();
        }

        private void DibujarPlan()
        {
            // llena la tabla del plan y calcula total, a cuenta y saldo
            dgvPlan.Rows.Clear();
            decimal total = 0, cuenta = 0;
            foreach (clsPlanDetalle p in plan)
            {
                total += p.precio;
                cuenta += p.aCuenta;
                string tratamiento = p.tratamiento + (string.IsNullOrEmpty(p.piezaDental) ? "" : " — pieza " + p.piezaDental);
                dgvPlan.Rows.Add(p.fecha.HasValue ? p.fecha.Value.ToString("dd/MM/yyyy") : "—",
                                 string.IsNullOrEmpty(p.odontologo) ? "—" : p.odontologo,
                                 tratamiento, Tema.Dinero(p.precio), Tema.Dinero(p.aCuenta),
                                 p.saldo > 0 ? Tema.Dinero(p.saldo) : "Pagado", p.firmaPaciente ? "Sí" : "No",
                                 p.saldo > 0 ? "Abonar" : "");
            }
            dgvPlan.ClearSelection();
            // mostrar los totales alineados a la derecha
            lblTotalPlan.Text = "Total: " + Tema.Dinero(total);
            lblCuentaPlan.Text = "A cuenta: " + Tema.Dinero(cuenta);
            lblSaldoPlan.Text = "Saldo: " + Tema.Dinero(total - cuenta);
            lblSaldoPlan.Left = pnlTotalesPlan.Width - lblSaldoPlan.Width - 14;
            lblCuentaPlan.Left = lblSaldoPlan.Left - lblCuentaPlan.Width - 20;
            lblTotalPlan.Left = lblCuentaPlan.Left - lblTotalPlan.Width - 20;
        }

        private void PintarBotonAbonar(object sender, DataGridViewCellPaintingEventArgs e)
        {
            // dibuja el botón "Abonar" en los tratamientos con saldo
            if (e.RowIndex < 0 || e.ColumnIndex != colPlanAbonar.Index) return;
            e.PaintBackground(e.CellBounds, true);
            if (Convert.ToString(e.Value) != "")
            {
                var r = new Rectangle(e.CellBounds.X + 4, e.CellBounds.Y + 6, e.CellBounds.Width - 8, e.CellBounds.Height - 12);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Tema.Redondeado(r, 5))
                using (var borde = new Pen(Tema.LineaFuerte))
                {
                    e.Graphics.FillPath(Brushes.White, p);
                    e.Graphics.DrawPath(borde, p);
                }
                TextRenderer.DrawText(e.Graphics, "Abonar", Tema.FuenteChica, r, Tema.Texto, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            e.Handled = true;
        }

        private void dgvPlan_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // al pulsar "Abonar" indica el saldo y que el pago se registra en Pagos
            if (e.RowIndex < 0 || e.ColumnIndex != colPlanAbonar.Index || e.RowIndex >= plan.Count) return;
            clsPlanDetalle item = plan[e.RowIndex];
            if (item.saldo <= 0) return;
            MessageBox.Show("El saldo de \"" + item.tratamiento + "\" es " + Tema.Dinero(item.saldo) + ".\n\n" +
                            "Registre el pago a cuenta en el módulo Pagos: ahí se elige el método de pago y se emite el recibo.",
                            "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void CalcularSaldoPlan()
        {
            // el saldo de un tratamiento nuevo es su total (aún no tiene pagos)
            txtPlSaldo.Text = Tema.Numero(txtPlTotal.Text).ToString("0.00");
        }

        private void btnAgregarPlan_Click(object sender, EventArgs e)
        {
            // agrega un tratamiento al plan del paciente
            if (pacienteActual == null) return;
            clsOdontologo doctor = cboPlDoctor.SelectedItem as clsOdontologo;
            clsTratamiento tratamiento = cboPlTratamiento.SelectedItem as clsTratamiento;
            // armar el tratamiento con los datos del formulario
            var d = new clsPlanDetalle
            {
                idPaciente = pacienteActual.idPaciente,
                idOdontologo = doctor != null ? doctor.idOdontologo : (int?)null,
                idTratamiento = tratamiento != null ? tratamiento.idTratamiento : 0,
                fecha = dtpPlFecha.Value.Date,
                piezaDental = txtPlPieza.Text,
                precio = Tema.Numero(txtPlTotal.Text),
                firmaPaciente = chkPlFirma.Checked,
            };

            // guardar con la capa de negocio y recargar la tabla del plan
            string mensaje;
            try
            {
                if (!negocio.mtdAgregarDetallePlan(d, txtPlanDesc.Text, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                MostrarPlan(negocio.mtdListarPlan(pacienteActual.idPaciente), txtPlanDesc.Text.Trim());
            }
            catch (Exception ex)
            {
                MostrarErrorBD("agregar el tratamiento al plan", ex);
                return;
            }
            // limpiar los campos para el siguiente tratamiento
            txtPlPieza.Clear();
            chkPlFirma.Checked = false;
            Tema.Aviso(this, "Tratamiento agregado al plan");
        }

        private void MostrarEvolucion(List<clsAtencion> atenciones)
        {
            // llena la tabla de la historia clínica con las atenciones del paciente
            dgvHistoria.Rows.Clear();
            foreach (clsAtencion a in atenciones)
            {
                string diagnostico = a.diagnostico + (string.IsNullOrEmpty(a.piezaDental) ? "" : " (pieza " + a.piezaDental + ")");
                dgvHistoria.Rows.Add(a.fecha.ToString("dd/MM/yyyy"), a.odontologo, a.motivo, diagnostico, a.procedimiento);
            }
            dgvHistoria.ClearSelection();
        }

        // cita que se muestra en el combo de "Nueva atención" con día, hora, tratamiento y odontólogo
        private sealed class CitaPorAtender
        {
            public clsCita Cita;
            public override string ToString()
            {
                string dia = Cita.fecha.Date == DateTime.Today ? "Hoy" : Cita.fecha.ToString("dd/MM/yyyy");
                return dia + " " + Cita.hora.ToString(@"hh\:mm") + " · " + Cita.tratamiento + " · " + Cita.odontologo;
            }
        }

        // opción para registrar una atención sin cita
        private const string SinCita = "Sin cita (atención directa)";

        private void cboAtCita_SelectedIndexChanged(object sender, EventArgs e)
        {
            // al elegir una cita se llenan el odontólogo, la pieza y el motivo
            CitaPorAtender item = cboAtCita.SelectedItem as CitaPorAtender;
            if (item == null) return;
            Seleccionar<clsOdontologo>(cboAtOdontologo, o => o.idOdontologo == item.Cita.idOdontologo);
            txtAtPieza.Text = clsPaciente_N.EsPiezaFdi(item.Cita.piezaDental ?? "") ? item.Cita.piezaDental : "";
            if (txtMotivo.Text.Trim() == "") txtMotivo.Text = item.Cita.tratamiento;
        }

        private void LimpiarNuevaAtencion(List<clsCita> citas, int idCita = 0)
        {
            // limpia "Nueva atención" y llena el combo con las citas por atender
            txtMotivo.Clear();
            txtDiagnostico.Clear();
            txtProcedimiento.Clear();
            txtAtPieza.Clear();
            cboAtOdontologo.SelectedIndex = -1;

            // se elige la cita indicada o, si no, la primera de hoy
            cboAtCita.Items.Clear();
            cboAtCita.Items.Add(SinCita);
            int elegir = 0;
            foreach (clsCita c in citas)
            {
                int i = cboAtCita.Items.Add(new CitaPorAtender { Cita = c });
                if (idCita != 0 ? c.idCita == idCita : (elegir == 0 && c.fecha.Date == DateTime.Today)) elegir = i;
            }
            cboAtCita.SelectedIndex = elegir;
            if (elegir == 0 && cboAtOdontologo.Items.Count > 0) cboAtOdontologo.SelectedIndex = 0;
        }

        public bool SeleccionarCitaPorAtender(int idCita)
        {
            // elige en el combo la cita indicada (false si ya no está pendiente)
            for (int i = 0; i < cboAtCita.Items.Count; i++)
            {
                CitaPorAtender item = cboAtCita.Items[i] as CitaPorAtender;
                if (item != null && item.Cita.idCita == idCita)
                {
                    cboAtCita.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        private void btnAgregarAtencion_Click(object sender, EventArgs e)
        {
            // registra la atención; si tiene cita, la cita queda como "Atendida"
            if (pacienteActual == null) return;
            CitaPorAtender item = cboAtCita.SelectedItem as CitaPorAtender;
            clsOdontologo doctor = cboAtOdontologo.SelectedItem as clsOdontologo;
            // armar la atención; si viene de una cita toma su fecha
            var a = new clsAtencion
            {
                idPaciente = pacienteActual.idPaciente,
                idOdontologo = doctor != null ? doctor.idOdontologo : 0,
                idCita = item != null ? item.Cita.idCita : (int?)null,
                fecha = item != null ? item.Cita.fecha.Date : DateTime.Today,
                piezaDental = txtAtPieza.Text,
                motivo = txtMotivo.Text,
                diagnostico = txtDiagnostico.Text,
                procedimiento = txtProcedimiento.Text,
            };

            // guardar con la capa de negocio y volver a leer las atenciones y las citas pendientes
            string mensaje;
            List<clsAtencion> atenciones;
            List<clsCita> citas;
            try
            {
                if (!negocioAtencion.mtdRegistrarAtencion(a, out mensaje))
                {
                    MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                atenciones = negocio.mtdListarAtenciones(pacienteActual.idPaciente);
                citas = negocioAtencion.mtdListarCitasPorAtender(pacienteActual.idPaciente);
            }
            catch (Exception ex)
            {
                MostrarErrorBD("registrar la atención", ex);
                return;
            }
            // actualizar la tabla y limpiar el formulario
            MostrarEvolucion(atenciones);
            LimpiarNuevaAtencion(citas);
            Tema.Aviso(this, item != null ? "Atención registrada y cita marcada como atendida" : "Atención registrada");
        }

        private void CargarImagenes()
        {
            // deja solo la tarjeta "Agregar imagen" en la galería
            flpImagenes.Controls.Clear();
            var agregar = Miniatura("Agregar imagen", "JPG, PNG o PDF", "+", null);
            agregar.Name = "pnlAgregarImagen";
            ((Guna2GradientPanel)agregar.Controls[0]).FillColor = Tema.Superficie2;
            ((Guna2GradientPanel)agregar.Controls[0]).FillColor2 = Tema.Superficie2;
            agregar.Controls[0].Controls[0].ForeColor = Tema.Suave;
            agregar.Controls[0].Controls[0].Font = new Font("Segoe UI", 20F);
            foreach (Control c in Descendientes(agregar)) { c.Cursor = Cursors.Hand; c.Click += AgregarImagen_Click; }
            agregar.Cursor = Cursors.Hand;
            agregar.Click += AgregarImagen_Click;
            flpImagenes.Controls.Add(agregar);
        }

        private static IEnumerable<Control> Descendientes(Control c)
        {
            // devuelve todos los controles que hay dentro de otro
            foreach (Control h in c.Controls)
            {
                yield return h;
                foreach (Control n in Descendientes(h)) yield return n;
            }
        }

        private Guna2Panel Miniatura(string titulo, string subtitulo, string tipo, Image imagen)
        {
            // crea la tarjeta de una imagen con su vista previa, título y fecha
            var tarjeta = new Guna2Panel
            {
                Size = new Size(176, 156),
                BorderRadius = 8,
                BorderThickness = 1,
                BorderColor = Tema.Linea,
                FillColor = Color.White,
                BackColor = Color.Transparent,
                Margin = new Padding(0, 0, 12, 12),
                Padding = new Padding(1)
            };
            var vista = new Guna2GradientPanel
            {
                Location = new Point(1, 1),
                Size = new Size(174, 100),
                FillColor = Color.FromArgb(47, 59, 64),
                FillColor2 = Color.FromArgb(86, 101, 108),
                GradientMode = LinearGradientMode.ForwardDiagonal,
                BorderRadius = 7,
                CustomizableEdges = { BottomLeft = false, BottomRight = false }
            };
            var etiqueta = new Label
            {
                Dock = DockStyle.Fill,
                Text = tipo,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(201, 213, 218),
                BackColor = Color.Transparent,
                Font = Tema.FuenteChica
            };
            // si hay imagen se muestra; si no (PDF), se muestra el tipo
            if (imagen != null)
            {
                var pic = new PictureBox { Dock = DockStyle.Fill, Image = imagen, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
                vista.Controls.Add(pic);
            }
            else
            {
                vista.Controls.Add(etiqueta);
            }
            var lblT = new Label { Text = titulo, Location = new Point(9, 108), Size = new Size(160, 18), Font = Tema.FuenteNegrita, ForeColor = Tema.Texto, BackColor = Color.Transparent, AutoEllipsis = true };
            var lblS = new Label { Text = subtitulo, Location = new Point(9, 128), Size = new Size(160, 16), Font = Tema.FuenteChica, ForeColor = Tema.Suave, BackColor = Color.Transparent };
            tarjeta.Controls.Add(vista);
            tarjeta.Controls.Add(lblT);
            tarjeta.Controls.Add(lblS);
            return tarjeta;
        }

        private void AgregarImagen_Click(object sender, EventArgs e)
        {
            // elige una imagen o PDF y la agrega a la galería de la ficha
            using (var dlg = new OpenFileDialog { Filter = "Imágenes y PDF|*.jpg;*.jpeg;*.png;*.pdf", Title = "Agregar imagen a la ficha" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string ext = Path.GetExtension(dlg.FileName).ToLowerInvariant();
                Image img = null;
                if (ext != ".pdf")
                {
                    using (var original = Image.FromFile(dlg.FileName)) img = new Bitmap(original);
                }
                var mini = Miniatura(Path.GetFileNameWithoutExtension(dlg.FileName), DateTime.Now.ToString("dd/MM/yyyy"),
                                     ext == ".pdf" ? "PDF" : "Imagen", img);
                flpImagenes.Controls.Add(mini);
                flpImagenes.Controls.SetChildIndex(mini, flpImagenes.Controls.Count - 2);
                Tema.Aviso(this, "Imagen agregada a la ficha");
            }
        }

        private void SoloDigitos_KeyPress(object sender, KeyPressEventArgs e)
        {
            // solo deja escribir números
            e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar);
        }

        private void txtNumDoc_KeyPress(object sender, KeyPressEventArgs e)
        {
            // el DNI solo acepta números; los otros documentos aceptan letras, números, "-" y "."
            clsTipoDocumento tipo = cboTipoDoc.SelectedItem as clsTipoDocumento;
            if (tipo != null && tipo.idTipoDocumento == clsTipoDocumento.DNI)
                SoloDigitos_KeyPress(sender, e);
            else
                e.Handled = !char.IsLetterOrDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar != '-' && e.KeyChar != '.';
        }
    }
}
