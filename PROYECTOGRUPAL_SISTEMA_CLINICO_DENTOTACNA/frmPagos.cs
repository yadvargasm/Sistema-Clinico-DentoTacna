using System;
using System.Collections.Generic;
using System.Windows.Forms;
using CapaEntidad;
using CapaNegocio;

namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    /// <summary>
    /// Pagos: buscar paciente, marcar cargos de su plan y cobrar.
    ///   - btnCobrar   -> pago a mano (efectivo, tarjeta, Yape, Plin o transferencia).
    ///   - btnCobrarQR -> Mercado Pago: el paciente escanea el QR y el pago se registra solo.
    /// El formulario solo habla con la Capa de Negocio (clsPago_N y clsPaciente_N).
    /// </summary>
    public partial class frmPagos : Form
    {
        private clsPago_N negocioPago = new clsPago_N();
        private clsPaciente_N negocioPaciente = new clsPaciente_N();

        private clsPaciente pacienteActual = null;                       // paciente elegido
        private List<clsPaciente> pacientesEncontrados = new List<clsPaciente>();   // resultados de la búsqueda
        private int idPacienteInicial = 0;                               // si se abre desde "Cobrar" del panel

        // Posición original de los controles que suben cuando el método no pide N.° de operación.
        private Dictionary<Control, int> posicionOriginal = new Dictionary<Control, int>();

        public frmPagos()
        {
            InitializeComponent();
            Tema.Aplicar(this);
            Tema.PintarEtiquetas(dgvPagosHoy, "colTipo");

            Control[] controlesQueSeMueven = { lblRecibo, txtRecibo, lblMonto, txtMonto, pnlResumen, btnCancelar, btnCobrar };
            foreach (Control c in controlesQueSeMueven)
            {
                posicionOriginal[c] = c.Top;
            }
        }

        /// <summary>Abre Pagos con el paciente ya elegido (botón "Cobrar" del panel principal).</summary>
        public frmPagos(int idPaciente) : this()
        {
            idPacienteInicial = idPaciente;
        }

        // ============================================================ Al abrir

        private void frmPagos_Load(object sender, EventArgs e)
        {
            try
            {
                CargarMetodosPago();
                CargarPagosHoy();

                if (idPacienteInicial > 0)
                {
                    ElegirPaciente(negocioPaciente.mtdObtenerPaciente(idPacienteInicial));
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD(ex);
            }

            if (!clsPago_N.PasarelaDisponible)
            {
                lblPasarelaDesc.Text = "Para activarla, configure la variable de Windows " + clsMercadoPago.VariableToken + ".";
            }
            ActualizarFormulario();
        }

        private void CargarMetodosPago()
        {
            cboMetodo.Items.Clear();
            foreach (clsMetodoPago metodo in negocioPago.mtdListarMetodosManuales())
            {
                cboMetodo.Items.Add(metodo);   // el combo muestra metodo.ToString() = el nombre
            }
            if (cboMetodo.Items.Count > 0)
            {
                cboMetodo.SelectedIndex = 0;
            }
        }

        // ============================================================ Buscar paciente

        private void btnBuscarPaciente_Click(object sender, EventArgs e)
        {
            BuscarPaciente();
        }

        private void txtPaciente_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;   // evita el sonido de Windows
                BuscarPaciente();
            }
        }

        private void BuscarPaciente()
        {
            string texto = txtPaciente.Text.Trim();
            if (texto.Length < 2)
            {
                Aviso("Escriba al menos 2 letras o números para buscar.");
                return;
            }

            try
            {
                pacientesEncontrados = negocioPaciente.mtdBuscarPacientes(texto, null);
            }
            catch (Exception ex)
            {
                MostrarErrorBD(ex);
                return;
            }

            if (pacientesEncontrados.Count == 0)
            {
                Aviso("No se encontró ningún paciente con \"" + texto + "\".");
            }
            else if (pacientesEncontrados.Count == 1)
            {
                ElegirPaciente(pacientesEncontrados[0]);
            }
            else
            {
                // Varios resultados: se muestran en la lista para que elija uno.
                lstPacientes.Items.Clear();
                foreach (clsPaciente p in pacientesEncontrados)
                {
                    lstPacientes.Items.Add(p.NombreCompleto + "  —  " + p.numeroHistoria);
                }
                lstPacientes.Visible = true;
                lstPacientes.BringToFront();
            }
        }

        private void lstPacientes_Click(object sender, EventArgs e)
        {
            int posicion = lstPacientes.SelectedIndex;
            if (posicion >= 0)
            {
                ElegirPaciente(pacientesEncontrados[posicion]);
            }
        }

        private void ElegirPaciente(clsPaciente paciente)
        {
            lstPacientes.Visible = false;
            pacienteActual = paciente;
            if (paciente == null)
            {
                return;
            }

            txtPaciente.Text = paciente.NombreCompleto + " — " + paciente.numeroHistoria;
            lblCargos.Text = "Saldos del plan de tratamiento — " + paciente.NombreCompleto + " (" + paciente.numeroHistoria + ")";
            CargarCargos();
        }

        // ============================================================ Tablas

        /// <summary>Llena la tabla de saldos con los cargos pendientes del paciente.</summary>
        private void CargarCargos()
        {
            dgvCargos.Rows.Clear();
            if (pacienteActual == null)
            {
                return;
            }

            try
            {
                foreach (clsCargoPendiente cargo in negocioPago.mtdCargosPendientes(pacienteActual.idPaciente))
                {
                    string fecha = "—";
                    if (cargo.fecha.HasValue)
                    {
                        fecha = cargo.fecha.Value.ToString("dd/MM/yyyy");
                    }

                    int fila = dgvCargos.Rows.Add(false, cargo.tratamiento, cargo.piezaDental, fecha,
                                                  Tema.Dinero(cargo.total), Tema.Dinero(cargo.aCuenta), Tema.Dinero(cargo.saldo));
                    dgvCargos.Rows[fila].Tag = cargo;   // la fila guarda su cargo para usarlo al cobrar
                }
            }
            catch (Exception ex)
            {
                MostrarErrorBD(ex);
            }

            if (dgvCargos.Rows.Count == 0)
            {
                lblCargos.Text = lblCargos.Text + " · sin saldos pendientes";
            }
            dgvCargos.ClearSelection();
            ActualizarFormulario();
        }

        private void CargarPagosHoy()
        {
            List<clsPago> pagos = negocioPago.mtdPagosDelDia(DateTime.Today);
            decimal totalDia = 0;

            dgvPagosHoy.Rows.Clear();
            foreach (clsPago p in pagos)
            {
                string operacion = p.numeroOperacion;
                if (operacion == "")
                {
                    operacion = "—";
                }
                dgvPagosHoy.Rows.Add(p.hora.ToString(@"hh\:mm"), p.numeroRecibo, p.paciente, p.concepto,
                                     p.tipo, p.metodo, operacion, Tema.Dinero(p.total));
                totalDia = totalDia + p.total;
            }
            dgvPagosHoy.ClearSelection();

            if (pagos.Count == 1)
            {
                lblResumenMetodos.Text = "1 pago";
            }
            else
            {
                lblResumenMetodos.Text = pagos.Count + " pagos";
            }
            lblTotalDia.Text = "Total del día: " + Tema.Dinero(totalDia);
        }

        /// <summary>Los cargos marcados con el check, en el orden de la tabla.</summary>
        private List<clsCargoPendiente> CargosSeleccionados()
        {
            List<clsCargoPendiente> lista = new List<clsCargoPendiente>();
            foreach (DataGridViewRow fila in dgvCargos.Rows)
            {
                bool marcado = Convert.ToBoolean(fila.Cells[colSel.Index].Value);
                if (marcado && fila.Tag != null)
                {
                    lista.Add((clsCargoPendiente)fila.Tag);
                }
            }
            return lista;
        }

        private decimal TotalSeleccionado()
        {
            decimal total = 0;
            foreach (clsCargoPendiente cargo in CargosSeleccionados())
            {
                total = total + cargo.saldo;
            }
            return total;
        }

        // ============================================================ Actualizar pantalla

        private void cboMetodo_SelectedIndexChanged(object sender, EventArgs e) { ActualizarFormulario(); }
        private void rbPagoTotal_CheckedChanged(object sender, EventArgs e) { ActualizarFormulario(); }
        private void txtMonto_TextChanged(object sender, EventArgs e) { ActualizarFormulario(); }

        // El check de la tabla se aplica apenas se marca (sin esperar a salir de la celda).
        private void dgvCargos_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (dgvCargos.IsCurrentCellDirty)
            {
                dgvCargos.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void dgvCargos_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex == colSel.Index)
            {
                ActualizarFormulario();
            }
        }

        /// <summary>Muestra u oculta el N.° de operación y recalcula los montos de los botones.</summary>
        private void ActualizarFormulario()
        {
            clsMetodoPago metodo = cboMetodo.SelectedItem as clsMetodoPago;
            bool pideOperacion = metodo != null && metodo.requiereOperacion;

            pnlOperacion.Visible = pideOperacion;
            if (metodo != null && metodo.nombre == "Tarjeta")
            {
                txtOperacion.PlaceholderText = "Últimos 4 dígitos / voucher";
            }
            else
            {
                txtOperacion.PlaceholderText = "N.° de operación para verificar";
            }

            // Si no se pide N.° de operación, los controles de abajo suben 64 píxeles.
            foreach (KeyValuePair<Control, int> par in posicionOriginal)
            {
                if (pideOperacion)
                {
                    par.Key.Top = par.Value;
                }
                else
                {
                    par.Key.Top = par.Value - 64;
                }
            }
            if (pideOperacion)
            {
                pnlRegistrarPago.Height = 548;
            }
            else
            {
                pnlRegistrarPago.Height = 484;
            }
            pnlPasarela.Top = pnlRegistrarPago.Bottom + 14;

            decimal seleccionado = TotalSeleccionado();
            decimal monto = Tema.Numero(txtMonto.Text);
            lblSeleccionado.Text = Tema.Dinero(seleccionado);

            if (rbACuenta.Checked)
            {
                lblVueltoTexto.Text = "Saldo que queda";
                lblVuelto.Text = Tema.Dinero(Math.Max(seleccionado - monto, 0));
                btnCobrar.Text = "Registrar a cuenta " + Tema.Dinero(Math.Min(monto, seleccionado));
            }
            else
            {
                lblVueltoTexto.Text = "Vuelto";
                lblVuelto.Text = Tema.Dinero(Math.Max(monto - seleccionado, 0));
                btnCobrar.Text = "Cobrar " + Tema.Dinero(seleccionado);
            }

            // El QR solo se activa si hay token de Mercado Pago y cargos marcados.
            btnCobrarQR.Enabled = clsPago_N.PasarelaDisponible && seleccionado > 0;
        }

        private void btnCancelar_Click(object sender, EventArgs e)
        {
            LimpiarCobro();
        }

        private void LimpiarCobro()
        {
            rbPagoTotal.Checked = true;
            if (cboMetodo.Items.Count > 0)
            {
                cboMetodo.SelectedIndex = 0;
            }
            txtOperacion.Clear();
            txtMonto.Clear();
            ActualizarFormulario();
        }

        /// <summary>Después de cobrar: limpia, recarga saldos y pagos del día.</summary>
        private void DespuesDeCobrar()
        {
            LimpiarCobro();
            try
            {
                CargarCargos();
                CargarPagosHoy();
            }
            catch (Exception ex)
            {
                MostrarErrorBD(ex);
            }
        }

        // ============================================================ Cobro a mano

        private void btnCobrar_Click(object sender, EventArgs e)
        {
            if (pacienteActual == null)
            {
                Aviso("Busque y elija un paciente.");
                txtPaciente.Focus();
                return;
            }

            clsMetodoPago metodo = cboMetodo.SelectedItem as clsMetodoPago;

            clsPago pago = new clsPago();
            pago.idPaciente = pacienteActual.idPaciente;
            if (metodo != null)
            {
                pago.idMetodoPago = metodo.idMetodoPago;
            }
            pago.numeroOperacion = txtOperacion.Text;
            pago.montoRecibido = Tema.Numero(txtMonto.Text);

            string mensaje;
            bool guardado;
            try
            {
                guardado = negocioPago.mtdRegistrarPago(pago, CargosSeleccionados(), rbPagoTotal.Checked, out mensaje);
            }
            catch (Exception ex)
            {
                MostrarErrorBD(ex);
                return;
            }

            if (!guardado)
            {
                Aviso(mensaje);   // la Capa de Negocio explica qué falta
                return;
            }

            Tema.Aviso(this, mensaje);   // "Pago registrado con recibo R-000123"
            DespuesDeCobrar();
        }

        // ============================================================ Cobro con QR (Mercado Pago)

        private async void btnCobrarQR_Click(object sender, EventArgs e)
        {
            if (pacienteActual == null)
            {
                Aviso("Busque y elija un paciente.");
                txtPaciente.Focus();
                return;
            }

            // Pago total: todo el saldo marcado. A cuenta: lo escrito en "Monto".
            decimal seleccionado = TotalSeleccionado();
            decimal monto = seleccionado;
            if (rbACuenta.Checked)
            {
                monto = Math.Min(Tema.Numero(txtMonto.Text), seleccionado);
            }

            // Paso 1: pedir el link de pago a Mercado Pago (todavía no se guarda nada en la BD).
            clsCobroQR cobro;
            btnCobrarQR.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                cobro = await negocioPago.mtdIniciarCobroQR(pacienteActual.idPaciente, pacienteActual.NombreCompleto,
                                                            CargosSeleccionados(), monto);
            }
            catch (ArgumentException ex)
            {
                Aviso(ex.Message);   // validación de la Capa de Negocio
                return;
            }
            catch (Exception ex)
            {
                Aviso("No se pudo crear el cobro en Mercado Pago." + Environment.NewLine + ex.Message);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
                ActualizarFormulario();
            }

            // Paso 2: la ventana del QR espera el pago y lo registra cuando se aprueba.
            frmCobroQR ventana = new frmCobroQR(cobro, negocioPago);
            ventana.ShowDialog(TopLevelControl);   // TopLevelControl = el formulario principal
            if (ventana.NumeroRecibo != "")
            {
                Tema.Aviso(this, "Pago con QR registrado: recibo " + ventana.NumeroRecibo);
            }
            ventana.Dispose();

            DespuesDeCobrar();
        }

        // ============================================================ Mensajes

        private void Aviso(string mensaje)
        {
            MessageBox.Show(mensaje, "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void MostrarErrorBD(Exception ex)
        {
            MessageBox.Show("No se pudo consultar la base de datos." + Environment.NewLine + ex.Message + Environment.NewLine +
                            "Revise App.config y que se ejecutó BaseDatos/Pagos_Pasarela.sql.",
                            "DentoTacna", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
