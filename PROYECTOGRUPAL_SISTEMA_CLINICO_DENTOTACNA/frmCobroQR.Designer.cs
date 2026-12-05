namespace PROYECTOGRUPAL_SISTEMA_CLINICO_DENTOTACNA
{
    partial class frmCobroQR
    {
        /// <summary>
        /// Variable del diseñador necesaria.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Limpiar los recursos que se estén usando.
        /// </summary>
        /// <param name="disposing">true si los recursos administrados se deben desechar; false en caso contrario.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Código generado por el Diseñador de Windows Forms

        /// <summary>
        /// Método necesario para admitir el Diseñador. No se puede modificar
        /// el contenido de este método con el editor de código.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.lblTitulo = new System.Windows.Forms.Label();
            this.lblPaciente = new System.Windows.Forms.Label();
            this.lblMonto = new System.Windows.Forms.Label();
            this.pnlQR = new Guna.UI2.WinForms.Guna2Panel();
            this.picQR = new System.Windows.Forms.PictureBox();
            this.lblMedios = new System.Windows.Forms.Label();
            this.pnlEstado = new Guna.UI2.WinForms.Guna2Panel();
            this.lblEstado = new System.Windows.Forms.Label();
            this.lblTiempo = new System.Windows.Forms.Label();
            this.lnkAbrirLink = new System.Windows.Forms.LinkLabel();
            this.lnkCopiarLink = new System.Windows.Forms.LinkLabel();
            this.btnCancelar = new Guna.UI2.WinForms.Guna2Button();
            this.timerConsulta = new System.Windows.Forms.Timer(this.components);
            this.timerReloj = new System.Windows.Forms.Timer(this.components);
            this.pnlQR.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picQR)).BeginInit();
            this.pnlEstado.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblTitulo
            // 
            this.lblTitulo.BackColor = System.Drawing.Color.Transparent;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI Semibold", 15.75F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.lblTitulo.Location = new System.Drawing.Point(20, 16);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(380, 34);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "Escanee para pagar";
            this.lblTitulo.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblPaciente
            // 
            this.lblPaciente.BackColor = System.Drawing.Color.Transparent;
            this.lblPaciente.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.lblPaciente.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(122)))), ((int)(((byte)(131)))));
            this.lblPaciente.Location = new System.Drawing.Point(20, 50);
            this.lblPaciente.Name = "lblPaciente";
            this.lblPaciente.Size = new System.Drawing.Size(380, 22);
            this.lblPaciente.TabIndex = 1;
            this.lblPaciente.Text = "Nombre del paciente";
            this.lblPaciente.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblMonto
            // 
            this.lblMonto.BackColor = System.Drawing.Color.Transparent;
            this.lblMonto.Font = new System.Drawing.Font("Segoe UI", 21.75F, System.Drawing.FontStyle.Bold);
            this.lblMonto.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(124)))), ((int)(((byte)(128)))));
            this.lblMonto.Location = new System.Drawing.Point(20, 74);
            this.lblMonto.Name = "lblMonto";
            this.lblMonto.Size = new System.Drawing.Size(380, 46);
            this.lblMonto.TabIndex = 2;
            this.lblMonto.Text = "S/ 0.00";
            this.lblMonto.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // pnlQR
            // 
            this.pnlQR.BackColor = System.Drawing.Color.Transparent;
            this.pnlQR.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(227)))), ((int)(((byte)(233)))), ((int)(((byte)(236)))));
            this.pnlQR.BorderRadius = 10;
            this.pnlQR.BorderThickness = 1;
            this.pnlQR.Controls.Add(this.picQR);
            this.pnlQR.FillColor = System.Drawing.Color.White;
            this.pnlQR.Location = new System.Drawing.Point(60, 126);
            this.pnlQR.Name = "pnlQR";
            this.pnlQR.Size = new System.Drawing.Size(300, 300);
            this.pnlQR.TabIndex = 3;
            // 
            // picQR
            // 
            this.picQR.BackColor = System.Drawing.Color.White;
            this.picQR.Location = new System.Drawing.Point(10, 10);
            this.picQR.Name = "picQR";
            this.picQR.Size = new System.Drawing.Size(280, 280);
            this.picQR.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picQR.TabIndex = 0;
            this.picQR.TabStop = false;
            // 
            // lblMedios
            // 
            this.lblMedios.BackColor = System.Drawing.Color.Transparent;
            this.lblMedios.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblMedios.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(122)))), ((int)(((byte)(131)))));
            this.lblMedios.Location = new System.Drawing.Point(20, 432);
            this.lblMedios.Name = "lblMedios";
            this.lblMedios.Size = new System.Drawing.Size(380, 20);
            this.lblMedios.TabIndex = 4;
            this.lblMedios.Text = "Yape · Tarjeta de débito o crédito · Mercado Pago";
            this.lblMedios.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // pnlEstado
            // 
            this.pnlEstado.BackColor = System.Drawing.Color.Transparent;
            this.pnlEstado.BorderRadius = 8;
            this.pnlEstado.Controls.Add(this.lblEstado);
            this.pnlEstado.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(234)))), ((int)(((byte)(240)))), ((int)(((byte)(251)))));
            this.pnlEstado.Location = new System.Drawing.Point(20, 458);
            this.pnlEstado.Name = "pnlEstado";
            this.pnlEstado.Size = new System.Drawing.Size(380, 58);
            this.pnlEstado.TabIndex = 5;
            // 
            // lblEstado
            // 
            this.lblEstado.BackColor = System.Drawing.Color.Transparent;
            this.lblEstado.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEstado.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.lblEstado.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(53)))), ((int)(((byte)(103)))), ((int)(((byte)(196)))));
            this.lblEstado.Location = new System.Drawing.Point(0, 0);
            this.lblEstado.Name = "lblEstado";
            this.lblEstado.Padding = new System.Windows.Forms.Padding(8, 0, 8, 0);
            this.lblEstado.Size = new System.Drawing.Size(380, 58);
            this.lblEstado.TabIndex = 0;
            this.lblEstado.Text = "Esperando que el paciente escanee y pague…";
            this.lblEstado.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblTiempo
            // 
            this.lblTiempo.BackColor = System.Drawing.Color.Transparent;
            this.lblTiempo.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lblTiempo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(122)))), ((int)(((byte)(131)))));
            this.lblTiempo.Location = new System.Drawing.Point(20, 520);
            this.lblTiempo.Name = "lblTiempo";
            this.lblTiempo.Size = new System.Drawing.Size(380, 20);
            this.lblTiempo.TabIndex = 6;
            this.lblTiempo.Text = "El QR vence en 15:00";
            this.lblTiempo.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lnkAbrirLink
            // 
            this.lnkAbrirLink.ActiveLinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(11)))), ((int)(((byte)(100)))), ((int)(((byte)(104)))));
            this.lnkAbrirLink.AutoSize = true;
            this.lnkAbrirLink.BackColor = System.Drawing.Color.Transparent;
            this.lnkAbrirLink.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lnkAbrirLink.LinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(124)))), ((int)(((byte)(128)))));
            this.lnkAbrirLink.Location = new System.Drawing.Point(20, 546);
            this.lnkAbrirLink.Name = "lnkAbrirLink";
            this.lnkAbrirLink.Size = new System.Drawing.Size(150, 13);
            this.lnkAbrirLink.TabIndex = 7;
            this.lnkAbrirLink.TabStop = true;
            this.lnkAbrirLink.Text = "Abrir el link en este equipo";
            this.lnkAbrirLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkAbrirLink_LinkClicked);
            // 
            // lnkCopiarLink
            // 
            this.lnkCopiarLink.ActiveLinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(11)))), ((int)(((byte)(100)))), ((int)(((byte)(104)))));
            this.lnkCopiarLink.AutoSize = true;
            this.lnkCopiarLink.BackColor = System.Drawing.Color.Transparent;
            this.lnkCopiarLink.Font = new System.Drawing.Font("Segoe UI", 8.25F);
            this.lnkCopiarLink.LinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(15)))), ((int)(((byte)(124)))), ((int)(((byte)(128)))));
            this.lnkCopiarLink.Location = new System.Drawing.Point(338, 546);
            this.lnkCopiarLink.Name = "lnkCopiarLink";
            this.lnkCopiarLink.Size = new System.Drawing.Size(62, 13);
            this.lnkCopiarLink.TabIndex = 8;
            this.lnkCopiarLink.TabStop = true;
            this.lnkCopiarLink.Text = "Copiar link";
            this.lnkCopiarLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lnkCopiarLink_LinkClicked);
            // 
            // btnCancelar
            // 
            this.btnCancelar.BackColor = System.Drawing.Color.Transparent;
            this.btnCancelar.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(202)))), ((int)(((byte)(213)))), ((int)(((byte)(218)))));
            this.btnCancelar.BorderRadius = 6;
            this.btnCancelar.BorderThickness = 1;
            this.btnCancelar.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCancelar.FillColor = System.Drawing.Color.White;
            this.btnCancelar.Font = new System.Drawing.Font("Segoe UI", 9.75F, System.Drawing.FontStyle.Bold);
            this.btnCancelar.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(42)))), ((int)(((byte)(48)))));
            this.btnCancelar.HoverState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(247)))), ((int)(((byte)(247)))));
            this.btnCancelar.Location = new System.Drawing.Point(130, 574);
            this.btnCancelar.Name = "btnCancelar";
            this.btnCancelar.Size = new System.Drawing.Size(160, 38);
            this.btnCancelar.TabIndex = 9;
            this.btnCancelar.Text = "Cancelar cobro";
            this.btnCancelar.Click += new System.EventHandler(this.btnCancelar_Click);
            // 
            // timerConsulta
            // 
            this.timerConsulta.Interval = 3000;
            this.timerConsulta.Tick += new System.EventHandler(this.timerConsulta_Tick);
            // 
            // timerReloj
            // 
            this.timerReloj.Interval = 1000;
            this.timerReloj.Tick += new System.EventHandler(this.timerReloj_Tick);
            // 
            // frmCobroQR
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 17F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(420, 628);
            this.Controls.Add(this.btnCancelar);
            this.Controls.Add(this.lnkCopiarLink);
            this.Controls.Add(this.lnkAbrirLink);
            this.Controls.Add(this.lblTiempo);
            this.Controls.Add(this.pnlEstado);
            this.Controls.Add(this.lblMedios);
            this.Controls.Add(this.pnlQR);
            this.Controls.Add(this.lblMonto);
            this.Controls.Add(this.lblPaciente);
            this.Controls.Add(this.lblTitulo);
            this.Font = new System.Drawing.Font("Segoe UI", 9.75F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "frmCobroQR";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "DentoTacna — Cobro con QR";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmCobroQR_FormClosing);
            this.Load += new System.EventHandler(this.frmCobroQR_Load);
            this.pnlQR.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.picQR)).EndInit();
            this.pnlEstado.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblTitulo;
        private System.Windows.Forms.Label lblPaciente;
        private System.Windows.Forms.Label lblMonto;
        private Guna.UI2.WinForms.Guna2Panel pnlQR;
        private System.Windows.Forms.PictureBox picQR;
        private System.Windows.Forms.Label lblMedios;
        private Guna.UI2.WinForms.Guna2Panel pnlEstado;
        private System.Windows.Forms.Label lblEstado;
        private System.Windows.Forms.Label lblTiempo;
        private System.Windows.Forms.LinkLabel lnkAbrirLink;
        private System.Windows.Forms.LinkLabel lnkCopiarLink;
        private Guna.UI2.WinForms.Guna2Button btnCancelar;
        private System.Windows.Forms.Timer timerConsulta;
        private System.Windows.Forms.Timer timerReloj;
    }
}
