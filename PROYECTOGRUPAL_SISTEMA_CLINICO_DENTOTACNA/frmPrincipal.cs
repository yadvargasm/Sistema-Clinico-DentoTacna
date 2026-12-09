using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;
using Guna.UI2.WinForms;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    public partial class frmPrincipal : Form
    {
        // color del texto del menú lateral
        private readonly Color colorTextoMenu = Color.FromArgb(235, 248, 248);

        // módulo abierto dentro del panel y los íconos del menú (blancos y verdes)
        private Form formularioActual;
        private readonly Dictionary<Guna2Button, Image> iconosBlancos = new Dictionary<Guna2Button, Image>();
        private readonly Dictionary<Guna2Button, Image> iconosVerdes = new Dictionary<Guna2Button, Image>();

        // capa de negocio del panel y la cita del recuadro "Próximo paciente"
        private readonly clsPanel_N negocioPanel = new clsPanel_N();
        private readonly clsPaciente_N negocioPaciente = new clsPaciente_N();
        private clsCita proximaCita;

        // true si el usuario pulsó "Salir" (vuelve al login)
        public bool CerroSesion { get; private set; }

        // usuario que inició sesión
        private readonly SesionUsuario sesion;

        public frmPrincipal(SesionUsuario sesion)
        {
            // prepara el menú, muestra los datos del usuario y carga el panel principal
            this.sesion = sesion;
            InitializeComponent();
            Tema.Aplicar(this);
            PrepararMenu();
            PrepararTablas();

            lblNombreUsuario.Text = sesion.Nombre;
            lblRolUsuario.Text = sesion.NombreRol;
            lblAvatar.Text = Iniciales(sesion.Nombre, "");
            if (lblAvatar.Text.Length < 2)
                lblAvatar.Text = sesion.Usuario.Substring(0, Math.Min(2, sesion.Usuario.Length)).ToUpperInvariant();
            lblEstadoUsuario.Text = "Usuario: " + sesion.Usuario + " (" + sesion.NombreRol + ")";
            ConfigurarMenuPorRol();

            CargarPanelPrincipal();
            MarcarBotonActivo(btnInicio);
            Tema.Aviso(this, "Bienvenido(a), " + sesion.Nombre);
        }

        private void ConfigurarMenuPorRol()
        {
            // oculta los módulos que el rol del usuario no puede usar
            btnPagos.Visible = PuedeAbrir(btnPagos);
            btnAsistente.Visible = PuedeAbrir(btnAsistente);
            btnMantenimiento.Visible = PuedeAbrir(btnMantenimiento);
            pnlSepMenu.Visible = PuedeAbrir(btnMantenimiento);
        }

        private bool PuedeAbrir(Guna2Button boton)
        {
            // permisos: Mantenimiento solo Administrador; Asistente Administrador y Odontólogo; Pagos Administrador y Recepcionista
            RolUsuario rol = sesion.Rol;
            if (boton == btnMantenimiento)
                return rol == RolUsuario.Administrador;
            if (boton == btnAsistente)
                return rol == RolUsuario.Administrador || rol == RolUsuario.Odontologo;
            if (boton == btnPagos)
                return rol == RolUsuario.Administrador || rol == RolUsuario.Recepcionista;
            return true;
        }

        // botones del menú lateral
        private Guna2Button[] BotonesMenu
        {
            get { return new[] { btnInicio, btnCitas, btnPacientes, btnPagos, btnAsistente, btnMantenimiento }; }
        }

        private void PrepararMenu()
        {
            // guarda cada ícono en blanco y en verde para el botón activo
            foreach (var b in BotonesMenu)
            {
                iconosBlancos[b] = b.Image;
                iconosVerdes[b] = Tema.ColorearIcono(b.Image, Tema.Marca600);
            }
        }

        private void MarcarBotonActivo(Guna2Button activo)
        {
            // resalta el botón del módulo abierto
            foreach (var b in BotonesMenu)
            {
                bool esActivo = b == activo;
                b.FillColor = esActivo ? Color.White : Color.Transparent;
                b.HoverState.FillColor = esActivo ? Color.White : Color.FromArgb(28, 255, 255, 255);
                b.ForeColor = esActivo ? Tema.Marca600 : colorTextoMenu;
                b.HoverState.ForeColor = b.ForeColor;
                b.Font = new Font("Segoe UI", 9.75F, esActivo ? FontStyle.Bold : FontStyle.Regular);
                b.Image = esActivo ? iconosVerdes[b] : iconosBlancos[b];
            }
        }

        private void AbrirFormulario(Form formulario, Guna2Button boton)
        {
            // abre un módulo dentro del área de contenido, si el rol lo permite
            if (!PuedeAbrir(boton))
            {
                formulario.Dispose();
                Tema.Aviso(this, "Su rol no tiene acceso a este módulo");
                return;
            }
            // cerrar el módulo anterior y mostrar el nuevo sin bordes, ocupando el área
            CerrarFormularioActual();

            formulario.TopLevel = false;
            formulario.FormBorderStyle = FormBorderStyle.None;
            formulario.Dock = DockStyle.Fill;

            pnlArea.Controls.Add(formulario);
            pnlDashboard.Visible = false;
            formulario.BringToFront();
            formulario.Show();

            formularioActual = formulario;
            lblEstadoFormulario.Text = "Formulario: " + formulario.Name;
            MarcarBotonActivo(boton);
        }

        private void CerrarFormularioActual()
        {
            // cierra el módulo abierto y vuelve a mostrar el panel
            if (formularioActual != null)
            {
                formularioActual.Close();
                formularioActual.Dispose();
                formularioActual = null;
            }
            pnlDashboard.Visible = true;
            lblEstadoFormulario.Text = "Formulario: frmPrincipal";
        }

        private void IrAlPanel()
        {
            // vuelve al panel y recarga los datos si se venía de otro módulo
            bool veniaDeOtroModulo = formularioActual != null;
            CerrarFormularioActual();
            MarcarBotonActivo(btnInicio);
            if (veniaDeOtroModulo) CargarPanelPrincipal();
        }

        // botones del menú: cada uno abre su módulo
        private void btnInicio_Click(object sender, EventArgs e) { IrAlPanel(); }
        private void btnCitas_Click(object sender, EventArgs e) { AbrirFormulario(new frmCitas(), btnCitas); }
        private void btnPacientes_Click(object sender, EventArgs e) { AbrirFormulario(new frmPacientes(), btnPacientes); }
        private void btnPagos_Click(object sender, EventArgs e) { AbrirFormulario(new frmPagos(), btnPagos); }
        private void btnAsistente_Click(object sender, EventArgs e) { AbrirFormulario(new frmAsistente(lblNombreUsuario.Text, lblAvatar.Text), btnAsistente); }
        private void btnMantenimiento_Click(object sender, EventArgs e) { AbrirFormulario(new frmMantenimiento(), btnMantenimiento); }

        private void btnCerrarSesion_Click(object sender, EventArgs e)
        {
            // cierra la sesión y vuelve al login
            CerroSesion = true;
            Close();
        }

        // accesos rápidos del panel
        private void btnNuevaCita_Click(object sender, EventArgs e) { AbrirFormulario(new frmCitas(), btnCitas); }
        private void btnNuevoPaciente_Click(object sender, EventArgs e) { AbrirFormulario(new frmPacientes(), btnPacientes); }
        private void btnRecordatorios_Click(object sender, EventArgs e) { IrAlPanel(); }

        private void btnActualizar_Click(object sender, EventArgs e)
        {
            // recarga el panel con los datos de la BD
            CerrarFormularioActual();
            MarcarBotonActivo(btnInicio);
            if (CargarPanelPrincipal()) Tema.Aviso(this, "Datos actualizados");
        }

        private void txtBuscarPaciente_KeyDown(object sender, KeyEventArgs e)
        {
            // al presionar Enter busca el paciente en el módulo Pacientes
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            AbrirFormulario(new frmPacientes(txtBuscarPaciente.Text.Trim()), btnPacientes);
        }

        private void PrepararTablas()
        {
            // colores de las etiquetas de estado y el botón "Avisar" de los recordatorios
            Tema.PintarEtiquetas(dgvCitas, "colEstado");
            Tema.PintarEtiquetas(dgvRecordatorios, "colRRecordatorio");
            dgvRecordatorios.CellPainting += PintarBotonAvisar;
            dgvRecordatorios.CellMouseMove += (s, e) =>
            {
                bool sobreBoton = e.RowIndex >= 0 && e.ColumnIndex == colRAvisar.Index
                                  && Convert.ToString(dgvRecordatorios.Rows[e.RowIndex].Cells[colRAvisar.Index].Value) != "";
                dgvRecordatorios.Cursor = sobreBoton ? Cursors.Hand : Cursors.Default;
            };
        }

        private bool CargarPanelPrincipal()
        {
            // lee de la BD los indicadores, las citas de hoy, los recordatorios y el próximo paciente
            DateTime hoy = DateTime.Today;
            lblFecha.Text = Tema.FechaLarga(hoy);
            lblEstadoFecha.Text = hoy.ToString("ddd dd/MM/yyyy", new CultureInfo("es-PE"));
            lblAvisoDia.Left = lblAvisoDiaTitulo.Right + 2;

            // traer los datos desde la capa de negocio
            clsIndicadoresPanel indicadores;
            List<clsCita> citasHoy, recordatorios;
            try
            {
                indicadores = negocioPanel.mtdIndicadores(hoy);
                citasHoy = negocioPanel.mtdCitasDelDia(hoy);
                recordatorios = negocioPanel.mtdRecordatorios(hoy);
            }
            catch (Exception ex)
            {
                lblEstadoConexion.Text = "Sin conexión a la base de datos";
                MessageBox.Show("No se pudo cargar el panel principal.\n\n" + ex.Message +
                                "\n\nRevise que la base de datos esté creada y la cadena \"DentoTacnaDB\" de App.config.",
                                "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            lblEstadoConexion.Text = "Conectado a SQL Server · DentoTacnaDB";

            // se mantiene la cita elegida; si no hay, se elige la del próximo paciente
            int seleccionada = dgvCitas.CurrentRow != null && dgvCitas.CurrentRow.Tag is clsCita
                               ? ((clsCita)dgvCitas.CurrentRow.Tag).idCita : 0;
            proximaCita = clsPanel_N.mtdProximaCita(citasHoy, DateTime.Now);

            // llenar la tabla de citas de hoy
            dgvCitas.Rows.Clear();
            foreach (clsCita c in citasHoy)
            {
                int i = dgvCitas.Rows.Add(c.hora.ToString(@"hh\:mm"), c.paciente, c.tratamiento, c.odontologo, c.estado);
                dgvCitas.Rows[i].Tag = c;
            }
            int elegir = seleccionada != 0 ? seleccionada : (proximaCita != null ? proximaCita.idCita : 0);
            dgvCitas.ClearSelection();
            foreach (DataGridViewRow f in dgvCitas.Rows)
            {
                if (((clsCita)f.Tag).idCita == elegir) { dgvCitas.CurrentCell = f.Cells[0]; break; }
            }

            // llenar la tabla de recordatorios de mañana (solo las pendientes tienen "Avisar")
            dgvRecordatorios.Rows.Clear();
            foreach (clsCita c in recordatorios)
            {
                int i = dgvRecordatorios.Rows.Add(c.hora.ToString(@"hh\:mm"), c.paciente, c.telefono, c.tratamiento,
                                                  c.recordatorio, c.recordatorio == "Pendiente" ? "Avisar" : "");
                dgvRecordatorios.Rows[i].Tag = c;
            }
            dgvRecordatorios.ClearSelection();

            // mostrar los indicadores y el recuadro del próximo paciente
            MostrarIndicadores(indicadores);
            MostrarProximoPaciente();
            return true;
        }

        private void MostrarIndicadores(clsIndicadoresPanel k)
        {
            // muestra los indicadores del día y el aviso del día
            lblTotalCitas.Text = k.citasHoy.ToString();
            lblTextoCitas.Text = "Citas hoy · " + k.atendidas + (k.atendidas == 1 ? " atendida" : " atendidas");
            lblTotalManana.Text = k.citasManana.ToString();
            lblTextoManana.Text = "Citas mañana · " + k.recordatoriosPendientes + " por recordar";
            lblCobradoHoy.Text = Tema.Dinero(k.cobradoHoy);
            lblSaldos.Text = Tema.Dinero(k.saldosPendientes);

            // aviso con los pacientes de hoy, los que no confirman y los recordatorios pendientes
            lblAvisoDia.Text = (k.citasHoy == 0 ? "hoy no hay citas registradas." :
                                "hoy vienen " + k.citasHoy + (k.citasHoy == 1 ? " paciente. " : " pacientes. ") +
                                k.sinConfirmar + (k.sinConfirmar == 1 ? " aún no confirma su cita" : " aún no confirman su cita") + ".") +
                               (k.recordatoriosPendientes == 0 ? " No hay recordatorios pendientes para mañana."
                                : " Hay " + k.recordatoriosPendientes + (k.recordatoriosPendientes == 1 ? " recordatorio" : " recordatorios") +
                                  " para las citas de mañana sin enviar.");

            lblBadgeRecordatorios.Text = k.recordatoriosPendientes.ToString();
            lblBadgeRecordatorios.Visible = k.recordatoriosPendientes > 0;
        }

        private void MostrarProximoPaciente()
        {
            // llena el recuadro "Próximo paciente" con su ficha y su resumen
            clsPaciente p = null;
            clsResumenPaciente r = null;
            // traer la ficha y el resumen (alertas, saldo, consentimiento)
            if (proximaCita != null)
            {
                try
                {
                    p = negocioPaciente.mtdObtenerPaciente(proximaCita.idPaciente);
                    r = negocioPanel.mtdResumenPaciente(proximaCita.idPaciente);
                }
                catch (Exception)
                {
                    p = null;
                }
            }

            // si no queda nadie hoy, se ocultan los datos del recuadro
            bool hay = p != null && r != null;
            foreach (Control c in new Control[] { pnlAvatarProximo, lblProximoHistoria, pnlAlertaProximo, lblPxHora, lblProximoHora,
                                                  lblPxOdontologo, lblProximoOdontologo, lblPxTratamiento, lblProximoTratamiento,
                                                  lblPxPrograma, tagPrograma, lblPxConsentimiento, tagConsentimiento,
                                                  lblPxSaldo, lblProximoSaldo, btnAbrirFicha, btnCobrar })
                c.Visible = hay;
            btnCobrar.Visible = hay && PuedeAbrir(btnPagos);
            if (!hay)
            {
                lblProximoNombre.Text = "No hay más pacientes hoy";
                return;
            }

            // datos del paciente: nombre, historia, documento y edad
            lblProximoTitulo.Text = proximaCita.idEstadoCita == clsPanel_N.EnConsulta ? "En consulta" : "Próximo paciente";
            lblAvatarProximo.Text = Iniciales(p.nombres, p.apellidos);
            lblProximoNombre.Text = p.nombres + " " + p.apellidos;
            int? edad = p.Edad(DateTime.Today);
            lblProximoHistoria.Text = p.numeroHistoria + " · DNI " + p.numeroDocumento + (edad.HasValue ? " · " + edad + (edad == 1 ? " año" : " años") : "");

            // alertas médicas de la anamnesis
            string alertas = string.IsNullOrWhiteSpace(r.alertas) ? "" : r.alertas;
            if (!string.IsNullOrWhiteSpace(p.anamnesisOtros))
                alertas += (alertas == "" ? "" : " · ") + p.anamnesisOtros.Trim();
            pnlAlertaProximo.Visible = alertas != "";
            lblAlertaProximo.Text = "Alertas de la anamnesis: " + alertas + ".";

            // datos de la cita, programa, consentimiento y saldo
            lblProximoHora.Text = proximaCita.hora.ToString(@"hh\:mm");
            lblProximoOdontologo.Text = proximaCita.odontologo;
            lblProximoTratamiento.Text = proximaCita.tratamiento;
            Etiqueta(tagPrograma, p.programa);
            Etiqueta(tagConsentimiento, !r.consentimientoFirmado.HasValue ? "Sin registrar"
                                        : r.consentimientoFirmado.Value ? "Firmado" : "Pendiente de firma");
            lblProximoSaldo.Text = r.saldo > 0 ? Tema.Dinero(r.saldo) : "Sin saldo";
            lblProximoSaldo.ForeColor = r.saldo > 0 ? Tema.Bad : Tema.Ok;
        }

        private static void Etiqueta(Guna2Button tag, string texto)
        {
            // pinta una etiqueta con el color según su texto
            Color fg, bg;
            Tema.ColorEtiqueta(texto, out fg, out bg);
            tag.Text = texto;
            tag.ForeColor = fg;
            tag.FillColor = bg;
        }

        private static string Iniciales(string nombres, string apellidos)
        {
            // iniciales del nombre para el avatar
            string n = (nombres ?? "").Trim(), a = (apellidos ?? "").Trim();
            return ((n.Length > 0 ? n.Substring(0, 1) : "") + (a.Length > 0 ? a.Substring(0, 1) : "")).ToUpperInvariant();
        }

        private clsCita CitaSeleccionada()
        {
            // cita elegida en la tabla de citas de hoy
            return dgvCitas.CurrentRow != null ? dgvCitas.CurrentRow.Tag as clsCita : null;
        }

        private void btnMarcarAtendida_Click(object sender, EventArgs e)
        {
            // abre la ficha del paciente en Evolución para registrar la atención de la cita
            clsCita c = CitaSeleccionada();
            if (c == null)
            {
                Tema.Aviso(this, "Seleccione una cita de la tabla");
                return;
            }
            if (c.idEstadoCita == clsEstadoCita.Atendida)
            {
                Tema.Aviso(this, "La cita de " + c.paciente + " ya está atendida");
                return;
            }
            AbrirFormulario(new frmPacientes(c.idPaciente, c.idCita), btnPacientes);
        }

        // abre la cita en el módulo Citas para reprogramarla
        private void btnReprogramar_Click(object sender, EventArgs e) { AbrirCita(CitaSeleccionada()); }

        private void dgvCitas_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            // doble clic en una cita: la abre en el módulo Citas
            if (e.RowIndex >= 0) AbrirCita(dgvCitas.Rows[e.RowIndex].Tag as clsCita);
        }

        private void AbrirCita(clsCita c)
        {
            // abre Citas en la fecha de la cita y con ella seleccionada
            if (c == null)
            {
                Tema.Aviso(this, "Seleccione una cita de la tabla");
                return;
            }
            AbrirFormulario(new frmCitas(c.fecha, c.idCita), btnCitas);
        }

        private void btnAbrirFicha_Click(object sender, EventArgs e)
        {
            // abre la ficha del próximo paciente
            if (proximaCita == null) return;
            AbrirFormulario(new frmPacientes(proximaCita.idPaciente, 0), btnPacientes);
        }

        // abre Pagos con el próximo paciente ya elegido
        private void btnCobrar_Click(object sender, EventArgs e) { AbrirFormulario(new frmPagos(proximaCita != null ? proximaCita.idPaciente : 0), btnPagos); }

        private void PintarBotonAvisar(object sender, DataGridViewCellPaintingEventArgs e)
        {
            // dibuja el botón "Avisar" dentro de la tabla de recordatorios
            if (e.RowIndex < 0 || e.ColumnIndex != colRAvisar.Index) return;
            e.PaintBackground(e.CellBounds, true);
            if (Convert.ToString(e.Value) == "")
            {
                e.Handled = true;
                return;
            }

            var r = new Rectangle(e.CellBounds.X + 6, e.CellBounds.Y + 6, Math.Min(84, e.CellBounds.Width - 12), e.CellBounds.Height - 12);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var p = Tema.Redondeado(r, 5))
            using (var fondo = new SolidBrush(Color.White))
            using (var borde = new Pen(Tema.LineaFuerte))
            {
                e.Graphics.FillPath(fondo, p);
                e.Graphics.DrawPath(borde, p);
            }
            using (var verde = new SolidBrush(Color.FromArgb(37, 162, 68)))
            {
                e.Graphics.FillEllipse(verde, r.X + 8, r.Y + (r.Height - 10) / 2, 10, 10);
            }
            TextRenderer.DrawText(e.Graphics, "Avisar", Tema.FuenteChica, new Rectangle(r.X + 22, r.Y, r.Width - 24, r.Height),
                Tema.Texto, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            e.Handled = true;
        }

        private void dgvRecordatorios_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // envía el recordatorio por WhatsApp y lo marca como enviado
            if (e.RowIndex < 0 || e.ColumnIndex != colRAvisar.Index) return;
            DataGridViewRow fila = dgvRecordatorios.Rows[e.RowIndex];
            clsCita c = fila.Tag as clsCita;
            if (c == null || Convert.ToString(fila.Cells[colRAvisar.Index].Value) == "") return;

            // validar el teléfono del paciente
            string numero = clsPanel_N.mtdNumeroWhatsApp(c.telefono);
            if (numero == null)
            {
                MessageBox.Show("El teléfono de " + c.paciente + " (" + c.telefono + ") no es válido para WhatsApp: debe tener al menos " +
                                clsPanel_N.DigitosTelefono + " dígitos.\n\nCorríjalo en la ficha del paciente.",
                                "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                // abrir WhatsApp con el mensaje listo
                Process.Start("https://wa.me/" + numero + "?text=" + Uri.EscapeDataString(clsPanel_N.mtdMensajeRecordatorio(c)));
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo abrir WhatsApp.\n\n" + ex.Message, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // como el envío lo hace la recepcionista, se pregunta si lo envió
            if (MessageBox.Show("¿Se envió el recordatorio a " + c.paciente + " por WhatsApp?", "DentoTacna",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            // guardar en la BD que se envió y recargar el panel
            string mensaje;
            try
            {
                if (!negocioPanel.mtdMarcarRecordatorioEnviado(c.idCita, out mensaje))
                    Tema.Aviso(this, mensaje);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar el recordatorio.\n\n" + ex.Message, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            CargarPanelPrincipal();
            Tema.Aviso(this, "Recordatorio de " + c.paciente + " registrado como enviado");
        }
    }
}
