using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace YOUTUBE
{
    public partial class Form3 : UserControl
    {
        public static readonly Color BgCard = Color.FromArgb(42, 45, 56);
        public static readonly Color BgCardHover = Color.FromArgb(50, 54, 68);

        // ═══ HOVER AMARILLO SEMITRANSPARENTE ═══
        private static readonly Color AmarilloHover = Color.FromArgb(70, 220, 210, 60);
        private bool _hoverActivo = false;

        public event EventHandler BotonAbrirCarpetaClick;
        public event EventHandler BotonAbrirArchivoClick;
        public event EventHandler BotonEliminarClick;
        public event EventHandler<UrlDroppedEventArgs> UrlDropped;

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect,
                                                        int nRightRect, int nBottomRect,
                                                        int nWidthEllipse, int nHeightEllipse);

        // ═══════════════════════════════════════════════════════════════════════
        // ═══ NUEVO: Base64 de imagen de respaldo (placeholder manual) ═══
        // ═══════════════════════════════════════════════════════════════════════
        // Propiedad para asignar el Base64 PNG/JPG que se usará cuando el archivo
        // PNG no exista (perdido o extraviado). El usuario lo llena manualmente.
        // NO incluir texto Base64 aquí: solo la lógica de decodificación.
        public string ImagenBase64 { get; set; }
        private Image _imgBase64Cache;
        private bool _imgBase64Intentada = false;
        // ═══════════════════════════════════════════════════════════════════════

        public Form3()
        {
            InitializeComponent();
            this.btnAbrirArchivo.Region = System.Drawing.Region.FromHrgn(
                CreateRoundRectRgn(0, 0, this.btnAbrirArchivo.Width, this.btnAbrirArchivo.Height, 15, 15));
            this.BackColor = BgCard;

            SuscribirHoverRecursivo(this);
            this.ControlAdded += (s, e) => SuscribirHoverRecursivo(this);

            btnCarpeta.Click += (s, e) => BotonAbrirCarpetaClick?.Invoke(this, e);
            btnAbrirArchivo.Click += (s, e) => BotonAbrirArchivoClick?.Invoke(this, e);
            btnEliminar.Click += (s, e) => BotonEliminarClick?.Invoke(this, e);

            this.AllowDrop = true;
            this.DragEnter += Form3_DragEnter;
            this.DragDrop += Form3_DragDrop;
            foreach (Control c in this.Controls)
            {
                c.AllowDrop = true;
                c.DragEnter += Form3_DragEnter;
                c.DragDrop += Form3_DragDrop;
            }

            this.SetStyle(ControlStyles.UserPaint
                        | ControlStyles.AllPaintingInWmPaint
                        | ControlStyles.OptimizedDoubleBuffer
                        | ControlStyles.ResizeRedraw
                        | ControlStyles.SupportsTransparentBackColor, true);
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ═══ NUEVO: intenta cargar la imagen Base64 al PictureBox si no hay PNG ═══
        // ═══════════════════════════════════════════════════════════════════════
        public void AplicarImagenBase64SiFalta()
        {
            if (_imgBase64Intentada) return;
            _imgBase64Intentada = true;

            if (string.IsNullOrWhiteSpace(ImagenBase64)) return;
            try
            {
                string limpio = ImagenBase64.Trim();
                // Quitar prefijo "data:image/png;base64," si lo hubiera
                int coma = limpio.IndexOf(',');
                if (limpio.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && coma > 0)
                    limpio = limpio.Substring(coma + 1);

                byte[] bytes = Convert.FromBase64String(limpio);
                using (var ms = new MemoryStream(bytes))
                {
                    _imgBase64Cache = Image.FromStream(ms);
                }
                if (picMiniatura != null && !picMiniatura.IsDisposed)
                {
                    picMiniatura.Image?.Dispose();
                    picMiniatura.Image = _imgBase64Cache;
                    picMiniatura.SizeMode = PictureBoxSizeMode.Zoom;
                    picMiniatura.Refresh();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("[Form3.ImagenBase64] " + ex.Message);
            }
        }

        // ═══════════════════════════════════════════════════════════════════════
        // HOVER AMARILLO
        // ═══════════════════════════════════════════════════════════════════════
        private void SuscribirHoverRecursivo(Control raiz)
        {
            if (raiz == null) return;
            if (EsControlExcluido(raiz)) return;

            raiz.MouseEnter -= ControlHover_Enter;
            raiz.MouseLeave -= ControlHover_Leave;
            raiz.MouseEnter += ControlHover_Enter;
            raiz.MouseLeave += ControlHover_Leave;

            foreach (Control hijo in raiz.Controls)
                SuscribirHoverRecursivo(hijo);
        }

        private static bool EsControlExcluido(Control c)
        {
            if (c == null) return true;
            if (c is Button) return true;
            if (c is PictureBox) return false;
            if (c.Name == "btnEliminar") return true;
            return false;
        }

        private void ControlHover_Enter(object sender, EventArgs e)
        {
            if (_hoverActivo) return;
            _hoverActivo = true;
            AplicarHover(true);
        }

        private void ControlHover_Leave(object sender, EventArgs e)
        {
            if (this.ClientRectangle.Contains(this.PointToClient(Cursor.Position)))
                return;
            if (!_hoverActivo) return;
            _hoverActivo = false;
            AplicarHover(false);
        }

        private void AplicarHover(bool activo)
        {
            try
            {
                this.BackColor = activo ? MezclarConAmarillo(BgCard) : BgCard;
                this.Invalidate();
            }
            catch { }
        }

        private static Color MezclarConAmarillo(Color baseColor)
        {
            int a = AmarilloHover.A;
            int r = (AmarilloHover.R * a + baseColor.R * (255 - a)) / 255;
            int g = (AmarilloHover.G * a + baseColor.G * (255 - a)) / 255;
            int b = (AmarilloHover.B * a + baseColor.B * (255 - a)) / 255;
            return Color.FromArgb(baseColor.A, r, g, b);
        }

        private void Form3_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.UnicodeText) || e.Data.GetDataPresent(DataFormats.Text))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void Form3_DragDrop(object sender, DragEventArgs e)
        {
            string txt = null;
            if (e.Data.GetDataPresent(DataFormats.UnicodeText))
                txt = e.Data.GetData(DataFormats.UnicodeText) as string;
            else if (e.Data.GetDataPresent(DataFormats.Text))
                txt = e.Data.GetData(DataFormats.Text) as string;
            if (!string.IsNullOrWhiteSpace(txt))
                UrlDropped?.Invoke(this, new UrlDroppedEventArgs(txt.Trim()));
        }

        public PictureBox PicMiniatura => picMiniatura;
        public Label LblTitulo => lblTitulo;
        public Label LblCalidad => lblCalidad;
        public Label LblRuta => lblRuta;
        public Label LblFecha => lblFecha;
        public Label LblTamano => lblTamano;
        public TextBox TxtRuta => txtRuta;
        public Button BtnCarpeta => btnCarpeta;
        public Button BtnAbrirArchivo => btnAbrirArchivo;
        public Label BtnEliminar => btnEliminar;

        public string ArchivoPath { get; set; }
        public string CarpetaDestino { get; set; }
        public string NombreBase { get; set; }
        public string PngPathGuardado { get; set; }

        public bool ExisteArchivo()
        {
            if (string.IsNullOrEmpty(ArchivoPath)) return false;
            if (File.Exists(ArchivoPath)) return true;

            if (string.IsNullOrEmpty(CarpetaDestino) || !Directory.Exists(CarpetaDestino)) return false;
            if (string.IsNullOrEmpty(NombreBase)) return false;

            try
            {
                var encontrados = Directory.GetFiles(CarpetaDestino, NombreBase + ".*", SearchOption.AllDirectories);
                foreach (var f in encontrados)
                {
                    string ext = Path.GetExtension(f).ToLowerInvariant();
                    if (ext == ".mp4" || ext == ".mkv" || ext == ".webm" || ext == ".mov")
                    { ArchivoPath = f; return true; }
                }
            }
            catch { }
            return false;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            Color colorPadre = this.Parent?.BackColor ?? Color.FromArgb(30, 32, 40);
            using (var brush = new SolidBrush(colorPadre))
                g.FillRectangle(brush, ClientRectangle);

            var rect = new Rectangle(0, 0, Width, Height);
            if (rect.Width <= 0 || rect.Height <= 0) return;

            using (var path = RoundRect(rect, 12))
            using (var fill = new SolidBrush(this.BackColor))
                g.FillPath(fill, path);
        }

        private static GraphicsPath RoundRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0) { path.AddRectangle(rect); return path; }

            int d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void btnEliminar_MouseEnter(object sender, EventArgs e)
        {
            btnEliminar.ForeColor = Color.Yellow;
        }

        private void btnEliminar_MouseLeave(object sender, EventArgs e)
        {
            btnEliminar.ForeColor = System.Drawing.SystemColors.ControlDark;
        }

        private void btnAbrirArchivo_MouseEnter(object sender, EventArgs e)
        {
            btnAbrirArchivo.BackColor = Color.Red;
        }

        private void btnAbrirArchivo_MouseLeave(object sender, EventArgs e)
        {
            btnAbrirArchivo.BackColor = Color.FromArgb(60, 110, 70);
        }
    }
}