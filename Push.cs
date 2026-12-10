using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace YOUTUBE
{
    public partial class Push : Form
    {
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect,
                                                       int nRightRect, int nBottomRect,
                                                       int nWidthEllipse, int nHeightEllipse);
        [DllImport("Gdi32.dll", SetLastError = true)]
        private static extern bool DeleteObject(IntPtr hObject);

        private const int RadioPush = 18;
        private const int AnchoPush = 340;
        private const int AltoPush = 110;
        private const int DuracionEntradaMs = 420;
        private const int DuracionSalidaMs = 420;
        private const int TiempoVisibleMs = 4200;
        private const int PasosAnimacion = 22;

        private readonly string _titulo;
        private readonly string _pngPath;
        private bool _cerrando = false;
        //private bool _cerradoPorUsuario = false;
        private System.Windows.Forms.Timer _timerVida;

        public Push() : this("Notificación", null) { }

        public Push(string titulo, string pngPath)
        {
            _titulo = string.IsNullOrWhiteSpace(titulo) ? "Descarga completada" : titulo;
            _pngPath = pngPath;

            InitializeComponent();
            ConstruirUI();
        }

        private void ConstruirUI()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.Width = AnchoPush;
            this.Height = AltoPush;
            this.BackColor = Color.FromArgb(38, 42, 52);
            this.DoubleBuffered = true;
            this.Opacity = 0.0;

            // Miniatura (PictureBox)
            var pic = new PictureBox
            {
                Name = "PicNotificacion",
                Left = 10,
                Top = 10,
                Width = 90,
                Height = 90,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(28, 30, 38)
            };
            try
            {
                if (!string.IsNullOrEmpty(_pngPath) && File.Exists(_pngPath))
                {
                    byte[] bytes = File.ReadAllBytes(_pngPath);
                    using (var ms = new MemoryStream(bytes))
                    {
                        pic.Image = Image.FromStream(ms);
                    }
                }
            }
            catch { }
            this.Controls.Add(pic);

            // Título
            var lbl = new Label
            {
                Name = "LblTituloPush",
                Text = _titulo,
                Left = 112,
                Top = 28,
                Width = AnchoPush - 122,
                Height = 58,
                ForeColor = Color.FromArgb(235, 235, 240),
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            this.Controls.Add(lbl);

            // Barra decorativa inferior
            var barra = new Panel
            {
                BackColor = Color.FromArgb(220, 40, 40),
                Height = 3,
                Left = 0,
                Top = AltoPush - 3,
                Width = AnchoPush
            };
            this.Controls.Add(barra);

            AplicarRegionRedondeada(this, RadioPush);
            AplicarRegionRedondeada(pic, 12);
        }

        private static void AplicarRegionRedondeada(Control ctrl, int radio)
        {
            if (ctrl == null || ctrl.Width <= radio || ctrl.Height <= radio) return;
            IntPtr hRgn = CreateRoundRectRgn(0, 0, ctrl.Width + 1, ctrl.Height + 1, radio, radio);
            if (hRgn != IntPtr.Zero)
            {
                var old = ctrl.Region;
                ctrl.Region = Region.FromHrgn(hRgn);
                old?.Dispose();
                DeleteObject(hRgn);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            var wa = Screen.PrimaryScreen.WorkingArea;
            this.Left = wa.Right - AnchoPush - 16;
            this.Top = wa.Bottom - AltoPush + 10; // empieza abajo oculto
            _ = AnimarEntradaAsync();
        }

        private async Task AnimarEntradaAsync()
        {
            try
            {
                int xFinal = Screen.PrimaryScreen.WorkingArea.Right - AnchoPush - 16;
                int yFinal = Screen.PrimaryScreen.WorkingArea.Bottom - AltoPush - 16;
                int yInicio = Screen.PrimaryScreen.WorkingArea.Bottom + 4;

                for (int i = 0; i <= PasosAnimacion; i++)
                {
                    double t = (double)i / PasosAnimacion;
                    double ease = 1 - Math.Pow(1 - t, 3); // ease-out cúbico
                    this.Left = xFinal;
                    this.Top = (int)(yInicio + (yFinal - yInicio) * ease);
                    this.Opacity = ease;
                    await Task.Delay(DuracionEntradaMs / PasosAnimacion);
                }
                this.Opacity = 1.0;
                this.Top = yFinal;

                // timer de vida
                _timerVida = new System.Windows.Forms.Timer { Interval = TiempoVisibleMs };
                _timerVida.Tick += async (s, ev) =>
                {
                    _timerVida.Stop();
                    _timerVida.Dispose();
                    await AnimarSalidaAsync();
                };
                _timerVida.Start();
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Push.Entrada] " + ex.Message); }
        }

        private async Task AnimarSalidaAsync()
        {
            if (_cerrando) return;
            _cerrando = true;
            try
            {
                int xFinal = Screen.PrimaryScreen.WorkingArea.Right - AnchoPush - 16;
                int yInicio = this.Top;
                int yFinal = Screen.PrimaryScreen.WorkingArea.Bottom + 4;

                for (int i = 0; i <= PasosAnimacion; i++)
                {
                    double t = (double)i / PasosAnimacion;
                    double ease = t * t; // ease-in cuadrático
                    this.Left = xFinal;
                    this.Top = (int)(yInicio + (yFinal - yInicio) * ease);
                    this.Opacity = 1.0 - ease;
                    await Task.Delay(DuracionSalidaMs / PasosAnimacion);
                }
                this.Opacity = 0;
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[Push.Salida] " + ex.Message); }
            finally
            {
                try
                {
                    if (!IsDisposed && !Disposing)
                    {
                        if (InvokeRequired) BeginInvoke(new Action(() => { try { Close(); } catch { } }));
                        else { try { Close(); } catch { } }
                    }
                }
                catch { }
            }
        }

        private async void Push_Click(object sender, EventArgs e)
        {
            if (_cerrando) return;
            //_cerradoPorUsuario = true;
            if (_timerVida != null) { try { _timerVida.Stop(); _timerVida.Dispose(); } catch { } }
            await AnimarSalidaAsync();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
        }

     
    }
}