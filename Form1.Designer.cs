 namespace YOUTUBE {
partial class Form1 {
private System.ComponentModel.IContainer components = null;
private System.Windows.Forms.Panel panelTop;
private System.Windows.Forms.Label lblTitulo;
private System.Windows.Forms.FlowLayoutPanel flowLista;
private System.Windows.Forms.Panel panelBottom;
private System.Windows.Forms.Label lblEstadoGlobal;
private System.Windows.Forms.Button btnFinalizado;
protected override void Dispose (bool disposing) { if (disposing && (components != null)) components.Dispose (); base.Dispose (disposing); }
private void InitializeComponent () {            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.panelTop = new System.Windows.Forms.Panel();
            this.lblTitulo = new System.Windows.Forms.Label();
            this.panelAcciones = new System.Windows.Forms.FlowLayoutPanel();
            this.btnPegar = new System.Windows.Forms.Button();
            this.btnLimpiar = new System.Windows.Forms.Button();
            this.btnDescargados = new System.Windows.Forms.Button();
            this.btnConfiguracion = new System.Windows.Forms.Button();
            this.btnBorrarRegistro = new System.Windows.Forms.Button();
            this.btnResetearPaths = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.flowLista = new System.Windows.Forms.FlowLayoutPanel();
            this.panelBottom = new System.Windows.Forms.Panel();
            this.lblEstadoGlobal = new System.Windows.Forms.Label();
            this.panelTop.SuspendLayout();
            this.panelAcciones.SuspendLayout();
            this.panelBottom.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelTop
            // 
            this.panelTop.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(32)))), ((int)(((byte)(40)))));
            this.panelTop.Controls.Add(this.lblTitulo);
            this.panelTop.Controls.Add(this.panelAcciones);
            this.panelTop.Controls.Add(this.label1);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Padding = new System.Windows.Forms.Padding(12, 7, 12, 7);
            this.panelTop.Size = new System.Drawing.Size(1000, 98);
            this.panelTop.TabIndex = 0;
            this.panelTop.MouseDown += new System.Windows.Forms.MouseEventHandler(this.panelTop_MouseDown);
            // 
            // lblTitulo
            // 
            this.lblTitulo.AutoSize = true;
            this.lblTitulo.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold);
            this.lblTitulo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(235)))), ((int)(((byte)(240)))));
            this.lblTitulo.Location = new System.Drawing.Point(20, 8);
            this.lblTitulo.Name = "lblTitulo";
            this.lblTitulo.Size = new System.Drawing.Size(236, 25);
            this.lblTitulo.TabIndex = 0;
            this.lblTitulo.Text = "PizzaEX - Video Universal";
            // 
            // panelAcciones
            // 
            this.panelAcciones.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panelAcciones.BackColor = System.Drawing.Color.Transparent;
            this.panelAcciones.Controls.Add(this.btnPegar);
            this.panelAcciones.Controls.Add(this.btnLimpiar);
            this.panelAcciones.Controls.Add(this.btnDescargados);
            this.panelAcciones.Controls.Add(this.btnConfiguracion);
            this.panelAcciones.Controls.Add(this.btnBorrarRegistro);
            this.panelAcciones.Controls.Add(this.btnResetearPaths);
            this.panelAcciones.Location = new System.Drawing.Point(10, 40);
            this.panelAcciones.Name = "panelAcciones";
            this.panelAcciones.Padding = new System.Windows.Forms.Padding(0, 2, 0, 2);
            this.panelAcciones.Size = new System.Drawing.Size(980, 54);
            this.panelAcciones.TabIndex = 1;
            this.panelAcciones.MouseDown += new System.Windows.Forms.MouseEventHandler(this.panelTop_MouseDown);
            // 
            // btnPegar
            // 
            this.btnPegar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnPegar.BackColor = System.Drawing.Color.Red;
            this.btnPegar.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.btnPegar.FlatAppearance.BorderSize = 0;
            this.btnPegar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPegar.ForeColor = System.Drawing.Color.White;
            this.btnPegar.Location = new System.Drawing.Point(3, 5);
            this.btnPegar.Name = "btnPegar";
            this.btnPegar.Size = new System.Drawing.Size(103, 31);
            this.btnPegar.TabIndex = 0;
            this.btnPegar.Text = "url";
            this.btnPegar.UseVisualStyleBackColor = false;
            // 
            // btnLimpiar
            // 
            this.btnLimpiar.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnLimpiar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(128)))), ((int)(((byte)(0)))));
            this.btnLimpiar.FlatAppearance.BorderSize = 0;
            this.btnLimpiar.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLimpiar.Location = new System.Drawing.Point(112, 5);
            this.btnLimpiar.Name = "btnLimpiar";
            this.btnLimpiar.Size = new System.Drawing.Size(103, 31);
            this.btnLimpiar.TabIndex = 1;
            this.btnLimpiar.Text = "limpiar";
            this.btnLimpiar.UseVisualStyleBackColor = false;
            // 
            // btnDescargados
            // 
            this.btnDescargados.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnDescargados.BackColor = System.Drawing.Color.Green;
            this.btnDescargados.FlatAppearance.BorderSize = 0;
            this.btnDescargados.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnDescargados.Location = new System.Drawing.Point(221, 5);
            this.btnDescargados.Name = "btnDescargados";
            this.btnDescargados.Size = new System.Drawing.Size(103, 31);
            this.btnDescargados.TabIndex = 2;
            this.btnDescargados.Text = "FINALIZADO";
            this.btnDescargados.UseVisualStyleBackColor = false;
            // 
            // btnConfiguracion
            // 
            this.btnConfiguracion.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnConfiguracion.BackColor = System.Drawing.Color.Blue;
            this.btnConfiguracion.FlatAppearance.BorderSize = 0;
            this.btnConfiguracion.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnConfiguracion.ForeColor = System.Drawing.Color.Yellow;
            this.btnConfiguracion.Location = new System.Drawing.Point(330, 5);
            this.btnConfiguracion.Name = "btnConfiguracion";
            this.btnConfiguracion.Size = new System.Drawing.Size(103, 31);
            this.btnConfiguracion.TabIndex = 5;
            this.btnConfiguracion.Text = "Configuración";
            this.btnConfiguracion.UseVisualStyleBackColor = false;
            // 
            // btnBorrarRegistro
            // 
            this.btnBorrarRegistro.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBorrarRegistro.BackColor = System.Drawing.Color.IndianRed;
            this.btnBorrarRegistro.FlatAppearance.BorderSize = 0;
            this.btnBorrarRegistro.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBorrarRegistro.Location = new System.Drawing.Point(439, 5);
            this.btnBorrarRegistro.Name = "btnBorrarRegistro";
            this.btnBorrarRegistro.Size = new System.Drawing.Size(103, 31);
            this.btnBorrarRegistro.TabIndex = 4;
            this.btnBorrarRegistro.Text = "Borrar Registro";
            this.btnBorrarRegistro.UseVisualStyleBackColor = false;
            this.btnBorrarRegistro.Visible = false;
            // 
            // btnResetearPaths
            // 
            this.btnResetearPaths.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.btnResetearPaths.BackColor = System.Drawing.Color.DarkGray;
            this.btnResetearPaths.FlatAppearance.BorderSize = 0;
            this.btnResetearPaths.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnResetearPaths.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(128)))));
            this.btnResetearPaths.Location = new System.Drawing.Point(548, 5);
            this.btnResetearPaths.Name = "btnResetearPaths";
            this.btnResetearPaths.Size = new System.Drawing.Size(103, 31);
            this.btnResetearPaths.TabIndex = 3;
            this.btnResetearPaths.Text = "Rutas Reset";
            this.btnResetearPaths.UseVisualStyleBackColor = false;
            this.btnResetearPaths.Visible = false;
            // 
            // label1
            // 
            this.label1.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(224)))), ((int)(((byte)(224)))), ((int)(((byte)(224)))));
            this.label1.Location = new System.Drawing.Point(951, 5);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(48, 32);
            this.label1.TabIndex = 6;
            this.label1.Text = "❌";
            this.label1.Click += new System.EventHandler(this.label1_Click);
            this.label1.MouseEnter += new System.EventHandler(this.label1_MouseEnter);
            this.label1.MouseLeave += new System.EventHandler(this.label1_MouseLeave);
            // 
            // flowLista
            // 
            this.flowLista.AutoScroll = true;
            this.flowLista.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(32)))), ((int)(((byte)(40)))));
            this.flowLista.Dock = System.Windows.Forms.DockStyle.Fill;
            this.flowLista.FlowDirection = System.Windows.Forms.FlowDirection.TopDown;
            this.flowLista.Location = new System.Drawing.Point(0, 98);
            this.flowLista.Name = "flowLista";
            this.flowLista.Padding = new System.Windows.Forms.Padding(14);
            this.flowLista.Size = new System.Drawing.Size(1000, 548);
            this.flowLista.TabIndex = 1;
            this.flowLista.WrapContents = false;
            this.flowLista.MouseDown += new System.Windows.Forms.MouseEventHandler(this.flowLista_MouseDown);
            // 
            // panelBottom
            // 
            this.panelBottom.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(45)))), ((int)(((byte)(56)))));
            this.panelBottom.Controls.Add(this.lblEstadoGlobal);
            this.panelBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelBottom.Location = new System.Drawing.Point(0, 646);
            this.panelBottom.Name = "panelBottom";
            this.panelBottom.Padding = new System.Windows.Forms.Padding(12, 0, 12, 0);
            this.panelBottom.Size = new System.Drawing.Size(1000, 42);
            this.panelBottom.TabIndex = 2;
            this.panelBottom.MouseDown += new System.Windows.Forms.MouseEventHandler(this.panelBottom_MouseDown);
            // 
            // lblEstadoGlobal
            // 
            this.lblEstadoGlobal.AutoEllipsis = true;
            this.lblEstadoGlobal.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblEstadoGlobal.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblEstadoGlobal.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(180)))), ((int)(((byte)(185)))), ((int)(((byte)(198)))));
            this.lblEstadoGlobal.Location = new System.Drawing.Point(12, 0);
            this.lblEstadoGlobal.Name = "lblEstadoGlobal";
            this.lblEstadoGlobal.Size = new System.Drawing.Size(976, 42);
            this.lblEstadoGlobal.TabIndex = 0;
            this.lblEstadoGlobal.Text = "Listo.";
            this.lblEstadoGlobal.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblEstadoGlobal.Visible = false;
            this.lblEstadoGlobal.MouseDown += new System.Windows.Forms.MouseEventHandler(this.flowLista_MouseDown);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(32)))), ((int)(((byte)(40)))));
            this.ClientSize = new System.Drawing.Size(1000, 688);
            this.Controls.Add(this.flowLista);
            this.Controls.Add(this.panelBottom);
            this.Controls.Add(this.panelTop);
            this.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(235)))), ((int)(((byte)(240)))));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MinimumSize = new System.Drawing.Size(820, 560);
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Load += new System.EventHandler(this.Form1_Load);
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            this.panelAcciones.ResumeLayout(false);
            this.panelBottom.ResumeLayout(false);
            this.ResumeLayout(false);
            //
}
private void ConfigurarBoton (System.Windows.Forms.Button boton, string nombre, string texto, System.Drawing.Color fondo, System.Drawing.Color textoColor, int ancho) { boton = boton ?? new System.Windows.Forms.Button (); boton.BackColor = fondo; boton.FlatAppearance.BorderSize = 0; boton.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb (75, 80, 98); boton.FlatStyle = System.Windows.Forms.FlatStyle.Flat; boton.ForeColor = textoColor; boton.Margin = new System.Windows.Forms.Padding (0, 3, 9, 3); boton.Name = nombre; boton.Size = new System.Drawing.Size (ancho, 36); boton.MinimumSize = new System.Drawing.Size (ancho, 36); boton.MaximumSize = new System.Drawing.Size (ancho, 36); boton.Text = texto; boton.Cursor = System.Windows.Forms.Cursors.Hand; switch (nombre) { case "btnPegar": this.btnPegar = boton; break; case "btnLimpiar": this.btnLimpiar = boton; break; case "btnDescargados": this.btnDescargados = boton; break; case "btnResetearPaths": this.btnResetearPaths = boton; break; case "btnBorrarRegistro": this.btnBorrarRegistro = boton; break; case "btnConfiguracion": this.btnConfiguracion = boton; break; }}

        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.FlowLayoutPanel panelAcciones;
        private System.Windows.Forms.Button btnPegar;
        private System.Windows.Forms.Button btnLimpiar;
        private System.Windows.Forms.Button btnDescargados;
        private System.Windows.Forms.Button btnResetearPaths;
        private System.Windows.Forms.Button btnBorrarRegistro;
        private System.Windows.Forms.Button btnConfiguracion;
    }
}
