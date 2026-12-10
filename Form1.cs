using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace YOUTUBE
{
    public partial class Form1 : Form
    {
        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect,
                                                       int nRightRect, int nBottomRect,
                                                       int nWidthEllipse, int nHeightEllipse);
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private static extern void ReleaseCapture();

        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private static extern void SendMessage(System.IntPtr hwnd, int wMsg, int wParam, int lParam);
[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
private static extern int SetWindowTheme(IntPtr hWnd, string pszSubAppName, string pszSubIdList);

        private static readonly Color FgPrincipal = Color.FromArgb(235, 235, 240);
        private static readonly Color FgSec = Color.FromArgb(165, 170, 185);
        private static readonly Color Accent = Color.FromArgb(220, 40, 40);
        private static readonly Color BgButton = Color.FromArgb(55, 58, 72);
        private static readonly Color BgVerde = Color.FromArgb(60, 110, 70);
        private static readonly object PngDedupLock = new object();

        public const string DefaultDbHost = "localhost";
        public const int DefaultDbPort = 3306;
        public const string DefaultDbUser = "root";
        public const string DefaultDbPass = "";
        public const string DefaultDbName = "contains";

        private const int INSTAGRAM_MAX_POR_DIA = 4;
        private const string REG_KEY = @"Software\YOUTUBEDownloader";
        private const string REG_DATE = "InstagramDate";
        private const string REG_COUNT = "InstagramCount";
        private const string REG_HIST_KEY = @"Software\YOUTUBEDownloader\Historial";
        private const string REG_PROCESO = @"Software\YOUTUBEDownloader\EnProceso";
        private const string REG_PARCIALES = @"Software\YOUTUBEDownloader\Parciales";
        private const string REG_SHUT = @"Software\YOUTUBEDownloader\Shutdown";
        private const string REG_WEB_URL = "SitioColaWebUrl";

        private const string URL_SITIO_WEB_PHP = "http://localhost/index.php";
        private const int INTERVALO_COLA_MS = 4000;

        private string _carpetaDestino;
        private string _carpetaPngBase;
        private bool _modoHistorial = false;
        private bool _usuarioCambioModoManual = false;
        private bool _huboDescargasEnSesion = false;
        private bool _shutdownEjecutadoEnSesion = false;

        private readonly List<Form3> _historial = new List<Form3>();
        private readonly Dictionary<DescargaItem, Form2> _enProceso = new Dictionary<DescargaItem, Form2>();
        private readonly Dictionary<string, string> _urlANombreBase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private Form4.ShutdownModo _shutdownModo = Form4.ShutdownModo.Ninguno;
        private DateTime _shutdownTimestamp = DateTime.MinValue;
        private System.Windows.Forms.Timer _shutdownTimer;
        private System.Windows.Forms.Timer _timerReintentoYouTube;

        private System.Windows.Forms.Timer _timerColaWeb;
        private string _urlSitioWeb = URL_SITIO_WEB_PHP;
        private bool _consultandoColaWeb = false;
        private bool _conexionInicialMySqlEjecutada = false;
        private string _ultimoCierreWebProcesado = "";
        private readonly HashSet<int> _idsTomadosEnSesion = new HashSet<int>();
        private Panel _panelTaparScroll;
        // ── CONTADOR "FINALIZADO" + NOTIFICACIONES PUSH ──
private int _contadorFinalizados = 0;
private readonly List<Push> _pushActivas = new List<Push>();
private const int MAX_PUSH_SIMULTANEAS = 4;
private const int SEPARACION_PUSH_PX = 12;

[DllImport("Gdi32.dll", SetLastError = true)]
private static extern bool DeleteObject(IntPtr hObject);

private const int RadioVentana = 25;
private const int RadioBoton = 15;
private const int MargenBordeMouse = 8;
private bool _actualizandoRegionVentana = false;
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int size);

        private void AplicarEsquinasWin11()
        {
            if (Environment.OSVersion.Version.Major < 10) return;
            int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
            int DWMWCP_ROUND = 2;
            int val = DWMWCP_ROUND;
            try { DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref val, sizeof(int)); }
            catch { }
        }
        // PARTE 1: Maximizado rectangular (conserva ranura/borde), Minimizado sin tocar región, Normal redondeado
        private void AplicarRegionVentana()
{
    if (_actualizandoRegionVentana || IsDisposed || Disposing) return;
    _actualizandoRegionVentana = true;
    try
    {
        if (WindowState == FormWindowState.Minimized)
            return;

        if (WindowState == FormWindowState.Maximized)
        {
            var rgnAnterior = this.Region;
            this.Region = null;
            rgnAnterior?.Dispose();
            return;
        }

        if (Width <= RadioVentana || Height <= RadioVentana)
            return;

        IntPtr hRgn = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, RadioVentana, RadioVentana);
        if (hRgn != IntPtr.Zero)
        {
            var rgnAnterior = this.Region;
            this.Region = Region.FromHrgn(hRgn);
            rgnAnterior?.Dispose();
            DeleteObject(hRgn);
        }
    }
    finally
    {
        _actualizandoRegionVentana = false;
    }
}
// Método auxiliar privado en Form1 (o DescargaItem) para procesos yt-dlp
private static void AplicarEntornoUtf8(ProcessStartInfo psi)
{
    if (psi == null) return;
    psi.StandardOutputEncoding = Encoding.UTF8;
    psi.StandardErrorEncoding = Encoding.UTF8;
    psi.EnvironmentVariables["PYTHONUTF8"] = "1";
    psi.EnvironmentVariables["PYTHONIOENCODING"] = "utf-8";
    psi.EnvironmentVariables["LC_ALL"] = "es_MX.UTF-8";
    psi.EnvironmentVariables["LANG"] = "es_MX.UTF-8";
}

// Método auxiliar privado para conservar tildes, ñ y caracteres del idioma en el nombre del .mp4
private static string SanitizarNombreArchivoConservandoIdioma(string nombre)
{
    if (string.IsNullOrWhiteSpace(nombre)) return "video";

    string limpio = nombre.Normalize(NormalizationForm.FormC).Trim();
    foreach (char c in Path.GetInvalidFileNameChars())
    {
        limpio = limpio.Replace(c, ' ');
    }

    limpio = System.Text.RegularExpressions.Regex.Replace(limpio, @"\s+", " ").Trim();
    return string.IsNullOrWhiteSpace(limpio) ? "video" : limpio;
}
private void AplicarRegionBotones()
{
    Button[] botones = { btnPegar, btnLimpiar, btnDescargados, btnConfiguracion };
    foreach (var btn in botones)
    {
        if (btn == null || btn.IsDisposed || btn.Width <= RadioBoton || btn.Height <= RadioBoton)
            continue;

        IntPtr hRgn = CreateRoundRectRgn(0, 0, btn.Width + 1, btn.Height + 1, RadioBoton, RadioBoton);
        if (hRgn != IntPtr.Zero)
        {
            var rgnAnterior = btn.Region;
            btn.Region = Region.FromHrgn(hRgn);
            rgnAnterior?.Dispose();
            DeleteObject(hRgn);
        }
    }
}
private void AplicarRadioBotonIndividual(Button btn, int radio)
{
    if (btn == null || btn.IsDisposed || btn.Width <= radio || btn.Height <= radio) return;
    IntPtr hRgn = CreateRoundRectRgn(0, 0, btn.Width + 1, btn.Height + 1, radio, radio);
    if (hRgn != IntPtr.Zero)
    {
        var old = btn.Region;
        btn.Region = Region.FromHrgn(hRgn);
        old?.Dispose();
        DeleteObject(hRgn);
    }
}
// PARTE 2: Escalas con el mouse en orillas + compatibilidad con Win + Flecha Arriba/Abajo
protected override void OnResize(EventArgs e)
{
     base.OnResize(e);
    if (WindowState == FormWindowState.Normal)
        AplicarRegionVentanaSuave();
    AplicarRegionVentana();
    AjustarAnchoTarjetas();
    ProtegerScrollYMargenes();
    OcultarScrollbarFeoFlowLista();
}
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            AplicarRegionVentanaSuave();
        }

        private void AplicarRegionVentanaSuave()
        {
            if (Width <= 0 || Height <= 0 || !IsHandleCreated) return;

            using (var path = RoundedPanel.RoundRect(
                new Rectangle(0, 0, Width, Height), RadioVentana))
            {
                var rgn = new Region(path);
                var vieja = Region;
                Region = rgn;
                vieja?.Dispose();
            }
        }
        protected override void WndProc(ref Message m)
{
    const int WM_NCHITTEST = 0x0084;
    const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;
    const int HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

    if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
    {
        base.WndProc(ref m);
        Point pos = PointToClient(new Point((int)m.LParam & 0xFFFF, ((int)m.LParam >> 16) & 0xFFFF));

        bool izq = pos.X <= MargenBordeMouse;
        bool der = pos.X >= ClientSize.Width - MargenBordeMouse;
        bool arr = pos.Y <= MargenBordeMouse;
        bool abj = pos.Y >= ClientSize.Height - MargenBordeMouse;

        if (arr && izq) { m.Result = (IntPtr)HTTOPLEFT; return; }
        if (arr && der) { m.Result = (IntPtr)HTTOPRIGHT; return; }
        if (abj && izq) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
        if (abj && der) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
        if (arr) { m.Result = (IntPtr)HTTOP; return; }
        if (abj) { m.Result = (IntPtr)HTBOTTOM; return; }
        if (izq) { m.Result = (IntPtr)HTLEFT; return; }
        if (der) { m.Result = (IntPtr)HTRIGHT; return; }
        return;
    }

    base.WndProc(ref m);
}
private void OcultarScrollbarFeoFlowLista()
{
    try
    {
        if (flowLista == null || flowLista.IsDisposed) return;

        // 1) Crear el panel tapón si no existe
        if (_panelTaparScroll == null || _panelTaparScroll.IsDisposed)
        {
            _panelTaparScroll = new Panel
            {
                BackColor = flowLista.BackColor,
                Width = 18,
                Dock = DockStyle.Right,
                Visible = true
            };
            _panelTaparScroll.BringToFront();
        }

        // 2) Insertarlo en el mismo contenedor del flowLista, a su derecha
        var contenedor = flowLista.Parent;
        if (contenedor != null && !contenedor.Controls.Contains(_panelTaparScroll))
        {
            contenedor.Controls.Add(_panelTaparScroll);
            _panelTaparScroll.BringToFront();
        }

        // 3) Ajustar padding derecho del flowLista para que el contenido no quede debajo del panel
        flowLista.Padding = new Padding(
            flowLista.Padding.Left,
            flowLista.Padding.Top,
            18 + flowLista.Padding.Right,
            flowLista.Padding.Bottom);

        // 4) Forzar que el scrollbar nativo quede fuera del área visible
        flowLista.AutoScroll = true;
        flowLista.HorizontalScroll.Enabled = false;
        flowLista.HorizontalScroll.Visible = false;
        flowLista.VerticalScroll.Visible = true;

        // 5) Ocultar la barra nativa de WinForms: dejar el scroll pero sin pintarla
        //    (se consigue con SetWindowTheme y con el panel encima)
        try
        {
            IntPtr hFlow = flowLista.Handle;
            IntPtr hCont = contenedor?.Handle ?? IntPtr.Zero;
            // El scroll vertical nativo se llama "ScrollBar" / "VerticalScrollBar"
            foreach (Control c in flowLista.Controls)
            {
                // En algunos casos el scrollbar es un hijo interno; no accesible por Controls,
                // pero el panel tapón ya cubre visualmente.
            }
            // Aplicar tema oscuro al scrollbar interno
            SetWindowTheme(flowLista.Handle, "DarkMode_Explorer", null);
        }
        catch { }

        // 6) Reposicionar el panel cuando cambie el tamaño
        flowLista.SizeChanged -= FlowLista_SizeChangedTapar;
        flowLista.SizeChanged += FlowLista_SizeChangedTapar;
    }
    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("[OcultarScrollbar] " + ex.Message); }
}

private void FlowLista_SizeChangedTapar(object sender, EventArgs e)
{
    if (_panelTaparScroll == null || _panelTaparScroll.IsDisposed) return;
    if (flowLista == null || flowLista.IsDisposed) return;
    _panelTaparScroll.Width = 18;
    _panelTaparScroll.Height = flowLista.Height;
    _panelTaparScroll.Left = flowLista.Right;
    _panelTaparScroll.Top = flowLista.Top;
    _panelTaparScroll.BringToFront();
}
// PARTE 3 y 4: Sin scroll horizontal, scroll vertical solo si hay lista larga, y márgenes conservados
private void ProtegerScrollYMargenes()
{
    if (WindowState == FormWindowState.Maximized)
        this.Padding = new Padding(0);
    else if (WindowState == FormWindowState.Normal)
        this.Padding = new Padding(Math.Max(this.Padding.Left, 4), Math.Max(this.Padding.Top, 4),
                                  Math.Max(this.Padding.Right, 4), Math.Max(this.Padding.Bottom, 4));

    if (flowLista != null && !flowLista.IsDisposed)
    {
        flowLista.HorizontalScroll.Enabled = false;
        flowLista.HorizontalScroll.Visible = false;
        flowLista.HorizontalScroll.Value = 0;
        flowLista.AutoScroll = true;
    }
}
        private class ItemColaWeb
        {
            public int Id { get; set; }
            public string Url { get; set; }
            public string AutoDescargar { get; set; }
        }

        public Form1()
        {
            InitializeComponent();
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

          try
{
    string carpetaExe = Path.GetDirectoryName(Application.ExecutablePath);
    string marker = Path.Combine(carpetaExe, "_extraido.marker");
    string ytDlp = Path.Combine(carpetaExe, "yt-dlp.exe");
    string ffmpeg = Path.Combine(carpetaExe, "ffmpeg.exe");
    string deno = Path.Combine(carpetaExe, "deno.exe");
    string webp = Path.Combine(carpetaExe, "libwebp_x64.dll");
    bool todosPresentes = File.Exists(ytDlp) && File.Exists(ffmpeg) && File.Exists(deno) && File.Exists(webp);
    bool extraer = false;
    if (!todosPresentes) extraer = true;
    else if (File.Exists(marker))
    {
        try
        {
            for (int a = 0; a < ListaRecursos.Archivos.Length; a++)
            {
                var arch = ListaRecursos.Archivos[a];
                string p = Path.Combine(carpetaExe, arch.RutaRelativa);
                if (!File.Exists(p) || new FileInfo(p).Length != arch.TamanoOriginal)
                {
                    extraer = true;
                    break;
                }
            }
        }
        catch { extraer = true; }
    }
    else extraer = true;

    if (extraer && ListaRecursos.Archivos != null && ListaRecursos.Archivos.Length > 0)
    {
                // ── FASE 1: extraer a %LOCALAPPDATA%\YOUTUBE\_tmp y mover al lado del EXE ──
        string tempExtraccion = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YOUTUBE", "_tmp");
        Directory.CreateDirectory(tempExtraccion);

        for (int a = 0; a < ListaRecursos.Archivos.Length; a++)
        {
            var arch = ListaRecursos.Archivos[a];

            // 1) Extraer a la carpeta temporal del usuario actual
            string rutaTemp = Path.Combine(tempExtraccion, arch.RutaRelativa);
            string dirTemp = Path.GetDirectoryName(rutaTemp);
            if (!string.IsNullOrEmpty(dirTemp) && !Directory.Exists(dirTemp)) Directory.CreateDirectory(dirTemp);

            try
            {
                if (File.Exists(rutaTemp))
                    File.SetAttributes(rutaTemp, FileAttributes.Normal);
            }
            catch { }

            using (var fs = new FileStream(rutaTemp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                for (int f = 0; f < arch.NumeroFragmentos; f++)
                {
                    Type tipo = ListaRecursos.Fragmentos[arch.IndicePrimerFragmento + f];
                    var campo = tipo.GetField("Base64Data");
                    if (campo == null) continue;
                    string frag = campo.GetValue(null) as string;
                    if (string.IsNullOrEmpty(frag)) continue;
                    int usable = frag.Length - (frag.Length % 4);
                    if (usable <= 0) continue;
                    byte[] bloque = Convert.FromBase64String(frag.Substring(0, usable));
                    fs.Write(bloque, 0, bloque.Length);
                }
                fs.Flush(true);
            }

            // 2) Mover desde %LOCALAPPDATA% al lado del YOUTUBE.exe
            string rutaFinal = Path.Combine(carpetaExe, arch.RutaRelativa);
            string dirFinal = Path.GetDirectoryName(rutaFinal);
            if (!string.IsNullOrEmpty(dirFinal) && !Directory.Exists(dirFinal)) Directory.CreateDirectory(dirFinal);

            try
            {
                if (File.Exists(rutaFinal))
                {
                    File.SetAttributes(rutaFinal, FileAttributes.Normal);
                    File.Delete(rutaFinal);
                }
                try { File.Move(rutaTemp, rutaFinal); }
                catch
                {
                    File.Copy(rutaTemp, rutaFinal, true);
                    try { File.Delete(rutaTemp); } catch { }
                }
            }
            catch (Exception exMove)
            {
                Debug.WriteLine("[Init] No se pudo mover " + arch.RutaRelativa + ": " + exMove.Message);
            }
        }

        // Limpiar carpeta temporal si quedó vacía
        try { if (Directory.Exists(tempExtraccion) && Directory.GetFiles(tempExtraccion, "*", SearchOption.AllDirectories).Length == 0) Directory.Delete(tempExtraccion, true); } catch { }
        // ── FASE 2: eliminar _extraido.marker ──
        try
        {
            if (File.Exists(marker))
            {
                File.SetAttributes(marker, FileAttributes.Normal);
                File.Delete(marker);
            }
        }
        catch (Exception exDel) { Debug.WriteLine("[Init] No se pudo eliminar marker: " + exDel.Message); }

        // ── FASE 3: aplicar S+H a CADA archivo extraído (con reintentos + fallback attrib.exe) ──
        for (int a = 0; a < ListaRecursos.Archivos.Length; a++)
        {
            var arch = ListaRecursos.Archivos[a];
            string rutaFinal = Path.Combine(carpetaExe, arch.RutaRelativa);
            if (!File.Exists(rutaFinal)) continue;

            bool aplicado = false;
            for (int intento = 0; intento < 5 && !aplicado; intento++)
            {
                try
                {
                    // Limpiar primero cualquier ReadOnly residual
                    var attrsActuales = File.GetAttributes(rutaFinal);
                    if ((attrsActuales & FileAttributes.ReadOnly) != 0)
                        File.SetAttributes(rutaFinal, attrsActuales & ~FileAttributes.ReadOnly);

                    File.SetAttributes(rutaFinal, FileAttributes.System | FileAttributes.Hidden);

                    // Verificar que realmente quedó
                    var verificacion = File.GetAttributes(rutaFinal);
                    bool okS = (verificacion & FileAttributes.System) != 0;
                    bool okH = (verificacion & FileAttributes.Hidden) != 0;
                    bool okR = (verificacion & FileAttributes.ReadOnly) == 0;
                    if (okS && okH && okR) { aplicado = true; break; }
                }
                catch (Exception exAttr) { Debug.WriteLine("[Init] Attr intento " + intento + " " + rutaFinal + ": " + exAttr.Message); }
                System.Threading.Thread.Sleep(50);
            }

            // Fallback final con attrib.exe si File.SetAttributes falló
            if (!aplicado)
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "attrib.exe",
                        Arguments = "+S +H \"" + rutaFinal + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using (var p = Process.Start(psi))
                    {
                        try { p.StandardOutput.ReadToEnd(); } catch { }
                        try { p.StandardError.ReadToEnd(); } catch { }
                        try { p.WaitForExit(5000); } catch { }
                    }
                    var v2 = File.GetAttributes(rutaFinal);
                    bool ok2 = (v2 & FileAttributes.System) != 0 && (v2 & FileAttributes.Hidden) != 0;
                    Debug.WriteLine("[Init] attrib.exe " + (ok2 ? "OK" : "FALLÓ") + " -> " + rutaFinal);
                }
                catch (Exception exAttrib) { Debug.WriteLine("[Init] attrib.exe EX " + rutaFinal + ": " + exAttrib.Message); }
            }
        }
    }

    try { PathManager.ConfigurarCarpetaHerramientas(carpetaExe); } catch { }
    try { string diag = WebP.Diagnose(); Debug.WriteLine("[WebP-Diag] " + diag); } catch (Exception ex) { Debug.WriteLine("[WebP-Diag] EX: " + ex); }
}
catch (Exception exInit) { Debug.WriteLine("[Init] EX: " + exInit); }

            var ctx = new ContextMenuStrip();
            ctx.Items.Add("📋 Pegar URL", null, (s, e) => PegarUrlDelPortapapeles());
            ctx.Items.Add("🌐 Cambiar URL del sitio web", null, (s, e) => CambiarUrlSitioWeb());
            ctx.Items.Add("🔄 Sincronizar cola web ahora", null, async (s, e) => await ConsultarColaWebAsync());
            ctx.Items.Add("🧹 Limpiar todo", null, (s, e) => LimpiarTodo());
            flowLista.ContextMenuStrip = ctx;
            this.ContextMenuStrip = ctx;

            PathManager.Cargar();
            _carpetaDestino = Path.Combine(PathManager.CarpetaDescargas, "Descargas");
            _carpetaPngBase = Path.Combine(PathManager.CarpetaDescargas, "png");
            Directory.CreateDirectory(_carpetaDestino);
            Directory.CreateDirectory(_carpetaPngBase);

            if (btnPegar != null) btnPegar.Click += (s, e) => PegarUrlDelPortapapeles();
            if (btnLimpiar != null) btnLimpiar.Click += (s, e) => LimpiarTodo();
            btnDescargados.Click += (s, e) =>
            {
                _usuarioCambioModoManual = true;
                _modoHistorial = !_modoHistorial;
                ActualizarVisibilidadPaneles();
                lblEstadoGlobal.Text = _modoHistorial
                    ? $"  ✅ Mostrando {_historial.Count} descarga(s) completada(s)."
                    : "  ⬇ Mostrando descargas en proceso.";
                AjustarAnchoTarjetas();
            };
            btnConfiguracion.Click += (s, e) => AbrirConfiguracion();
// ── Botón FINALIZADO (contador de descargas completadas) ──
if (btnFinalizado == null)
{
    btnFinalizado = new Button
    {
        Text = "FINALIZADO 0",
        Size = new Size(150, 34),
        BackColor = BgButton,
        ForeColor = FgPrincipal,
        FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
        Cursor = Cursors.Hand,
        Anchor = AnchorStyles.Top | AnchorStyles.Left
    };
    btnFinalizado.FlatAppearance.BorderSize = 0;
    btnFinalizado.FlatAppearance.MouseOverBackColor = Color.FromArgb(75, 80, 98);

    // Posicionar a la derecha de btnDescargados dentro de panelAcciones
    if (btnDescargados != null && panelAcciones != null)
    {
        btnFinalizado.Left = btnDescargados.Left + btnDescargados.Width + 8;
        btnFinalizado.Top = btnDescargados.Top;
        btnFinalizado.Height = btnDescargados.Height;
        panelAcciones.Controls.Add(btnFinalizado);
        btnFinalizado.BringToFront();
    }
    else
    {
        this.Controls.Add(btnFinalizado);
        btnFinalizado.Left = 120;
        btnFinalizado.Top = 60;
    }
}
btnFinalizado.Click += (s, e) =>
{
    _usuarioCambioModoManual = true;
    _modoHistorial = !_modoHistorial;
    ActualizarVisibilidadPaneles();
    lblEstadoGlobal.Text = _modoHistorial
        ? $"  ✅ Mostrando {_historial.Count} descarga(s) completada(s)."
        : "  ⬇ Mostrando descargas en proceso.";
    AjustarAnchoTarjetas();
};
            var btnBorrarRegistroCtrl = this.Controls.Find("btnBorrarRegistro", true).FirstOrDefault() as Button;
            if (btnBorrarRegistroCtrl != null) btnBorrarRegistroCtrl.Click += (s, e) => BorrarTodoElRegistro();

            flowLista.Resize += (s, e) => AjustarAnchoTarjetas();
            flowLista.ControlAdded += (s, e) => AjustarAnchoTarjetas();
            AjustarAnchoTarjetas();

            this.AllowDrop = true;
            this.DragEnter += Form1_DragEnter;
            this.DragDrop += Form1_DragDrop;
            flowLista.AllowDrop = true;
            flowLista.DragEnter += Form1_DragEnter;
            flowLista.DragDrop += Form1_DragDrop;

            var timerValidador = new System.Windows.Forms.Timer { Interval = 5000 };
            timerValidador.Tick += (s, e) => ValidarHistorial();
            timerValidador.Start();

            _shutdownTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _shutdownTimer.Tick += (s, e) => ComprobarShutdown();

            _timerReintentoYouTube = new System.Windows.Forms.Timer { Interval = 15000 };
            _timerReintentoYouTube.Tick += (s, e) => ReintentarYouTubeFallidos();
            _timerReintentoYouTube.Start();

            CargarHistorialDesdeDisco();
            CargarProcesosDesdeDisco();
            CargarParcialesDesdeDisco();
            DetectarParcialesHuerfanos();
            CargarShutdownGuardado();

            ConectarMySqlUnaVezAlArranque();

            if (!PathManager.HerramientasValidas())
                lblEstadoGlobal.Text = "  ⚠ No se encontró yt-dlp.exe. Abre ⚙ Configuración o arrastra los EXEs.";

            CargarUrlSitioWebGuardada();
            IniciarArranqueAutomaticoColaWeb();
        }

        private void ConectarMySqlUnaVezAlArranque()
        {
            if (_conexionInicialMySqlEjecutada) return;
            _conexionInicialMySqlEjecutada = true;
            try
            {
                var cfg = MySqlConfiguracion.Cargar();
                if (cfg != null && cfg.Habilitado)
                {
                    bool ok = Form4.ProbarConexionConfiguracion(cfg, out string detalle);
                    lblEstadoGlobal.Text = ok
                        ? $"  ✅ MySQL conectado al arranque ({cfg.Host}:{cfg.Puerto})"
                        : $"  ⚠ MySQL activo pero sin conexión al arranque: {detalle}";
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[MySql-Arranque] " + ex.Message);
            }
        }

        private bool ExisteUrlDuplicadaActiva(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            string objetivo = url.Trim();
            foreach (var desc in _enProceso.Keys)
            {
                if (desc != null && string.Equals(desc.Url?.Trim(), objetivo, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void CargarUrlSitioWebGuardada()
        {
            _urlSitioWeb = URL_SITIO_WEB_PHP;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(REG_KEY))
                {
                    if (key == null) return;
                    string guardada = key.GetValue(REG_WEB_URL, "")?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(guardada))
                        _urlSitioWeb = guardada;
                }
            }
            catch { }
        }

        private void GuardarUrlSitioWeb()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_KEY))
                {
                    if (key == null) return;
                    key.SetValue(REG_WEB_URL, _urlSitioWeb ?? URL_SITIO_WEB_PHP);
                }
            }
            catch { }
        }

        private void CambiarUrlSitioWeb()
        {
            using (var dlg = new Form
            {
                Text = "URL del sitio web (Default BD: contains)",
                Size = new Size(500, 155),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.FromArgb(32, 34, 42),
                ForeColor = FgPrincipal
            })
            {
                var txt = new TextBox
                {
                    Text = _urlSitioWeb,
                    Left = 14,
                    Top = 18,
                    Width = 456,
                    BackColor = Color.FromArgb(46, 50, 62),
                    ForeColor = FgPrincipal,
                    BorderStyle = BorderStyle.FixedSingle
                };
                var btnOk = new Button
                {
                    Text = "Guardar",
                    Left = 370,
                    Top = 62,
                    Width = 100,
                    Height = 32,
                    BackColor = BgVerde,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.OK
                };
                dlg.Controls.AddRange(new Control[] { txt, btnOk });
                dlg.AcceptButton = btnOk;
                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txt.Text))
                {
                    _urlSitioWeb = txt.Text.Trim();
                    GuardarUrlSitioWeb();
                    lblEstadoGlobal.Text = "  🌐 Sitio web configurado: " + _urlSitioWeb;
                    _ = ConsultarColaWebAsync();
                }
            }
        }

        private void IniciarArranqueAutomaticoColaWeb()
        {
            if (_timerColaWeb != null) return;
            _timerColaWeb = new System.Windows.Forms.Timer { Interval = INTERVALO_COLA_MS };
            _timerColaWeb.Tick += async (s, e) =>
            {
                await ConsultarColaWebAsync();
                await ReportarActivosTiempoRealAsync();
                await ComprobarSenalCierreWebAsync();
            };
            _timerColaWeb.Start();
            _ = ConsultarColaWebAsync();
            _ = ReportarActivosTiempoRealAsync();
            _ = ComprobarSenalCierreWebAsync();
        }

        private bool TieneDescargasActivasOEnLista()
        {
            if (_enProceso.Count > 0) return true;
            foreach (Control c in flowLista.Controls)
            {
                if (c is Form2 f2 && !f2.IsDisposed) return true;
            }
            return false;
        }

        private async Task ComprobarSenalCierreWebAsync()
        {
            if (_shutdownEjecutadoEnSesion || !_huboDescargasEnSesion) return;
            if (IsDisposed || Disposing || string.IsNullOrWhiteSpace(_urlSitioWeb)) return;
            try
            {
                string endpoint = ArmarUrlQuery(_urlSitioWeb, "cierre_web=1");
                string json = await HttpGetTextoAsync(endpoint);
                if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"shutdown\":true")) return;

                var mTs = Regex.Match(json, "\"timestamp\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase);
                string ts = mTs.Success ? mTs.Groups[1].Value : "";
                if (string.IsNullOrWhiteSpace(ts) || string.Equals(ts, _ultimoCierreWebProcesado, StringComparison.Ordinal))
                    return;

                _ultimoCierreWebProcesado = ts;
                if (!TieneDescargasActivasOEnLista())
                {
                    this.Invoke(new Action(() => ApagarSistema()));
                }
            }
            catch { }
        }

        private async Task ReportarActivosTiempoRealAsync()
        {
            if (IsDisposed || Disposing || string.IsNullOrWhiteSpace(_urlSitioWeb)) return;
            try
            {
                var activos = new List<string>();
                foreach (var kv in _enProceso)
                {
                    var desc = kv.Key;
                    var card = kv.Value;
                    if (desc == null || card == null || card.IsDisposed) continue;
                    if (!desc.Iniciada || desc.EnPausa) continue;
                    string urlEsc = EscaparJson(desc.Url ?? "");
                    string titEsc = EscaparJson(card.LblTitulo?.Text ?? desc.Url ?? "");
                    string pctEsc = EscaparJson(card.LblPorcentaje?.Text ?? "0%");
                    string velEsc = EscaparJson(card.LblVel?.Text ?? "-- /s");
                    activos.Add($"{{\"url\":\"{urlEsc}\",\"titulo\":\"{titEsc}\",\"progreso\":\"{pctEsc}\",\"velocidad\":\"{velEsc}\",\"estado\":\"Descargando\"}}");
                }

                var unicos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var entry in activos)
                {
                    var mUrl = Regex.Match(entry, "\"url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"");
                    string u = mUrl.Success ? mUrl.Groups[1].Value : entry;
                    if (!unicos.ContainsKey(u)) unicos[u] = entry;
                }

                string endpoint = ArmarUrlQuery(_urlSitioWeb, "activos=1");
                string payload = "{\"items\":[" + string.Join(",", unicos.Values) + "]}";
                await Task.Run(() =>
                {
                    using (var wc = new WebClient { Encoding = Encoding.UTF8 })
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                        wc.UploadString(endpoint, "POST", payload);
                    }
                });
            }
            catch { }
        }

        private static string ArmarUrlQuery(string baseUrl, string query)
        {
            string limpio = (baseUrl ?? "").Trim();
            if (string.IsNullOrEmpty(limpio)) return "";
            string sep = limpio.Contains("?") ? "&" : "?";
            return limpio + sep + query;
        }

        private static List<ItemColaWeb> ParsearItemsPendientesSinDll(string json)
        {
            var lista = new List<ItemColaWeb>();
            if (string.IsNullOrWhiteSpace(json) || !json.Contains("\"success\":true"))
                return lista;

            int idxItems = json.IndexOf("\"items\"", StringComparison.OrdinalIgnoreCase);
            if (idxItems < 0) return lista;
            int idxArrStart = json.IndexOf('[', idxItems);
            if (idxArrStart < 0) return lista;

            var objetos = new List<string>();
            int depth = 0;
            int objStart = -1;
            bool inString = false;
            bool escape = false;

            for (int i = idxArrStart; i < json.Length; i++)
            {
                char ch = json[i];
                if (escape) { escape = false; continue; }
                if (ch == '\\' && inString) { escape = true; continue; }
                if (ch == '"') { inString = !inString; continue; }
                if (inString) continue;

                if (ch == '{')
                {
                    if (depth == 0) objStart = i;
                    depth++;
                }
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0 && objStart >= 0)
                    {
                        objetos.Add(json.Substring(objStart, i - objStart + 1));
                        objStart = -1;
                    }
                }
                else if (ch == ']' && depth == 0)
                {
                    break;
                }
            }

            foreach (string rawObj in objetos)
            {
                var mId = Regex.Match(rawObj, "\"id\"\\s*:\\s*\"?(\\d+)\"?", RegexOptions.IgnoreCase);
                var mUrl = Regex.Match(rawObj, "\"url\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.IgnoreCase);
                var mAuto = Regex.Match(rawObj, "\"autodescargar\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"", RegexOptions.IgnoreCase);

                if (!mId.Success || !mUrl.Success) continue;
                if (!int.TryParse(mId.Groups[1].Value, out int id) || id <= 0) continue;

                string urlUnescaped = Regex.Unescape(mUrl.Groups[1].Value).Trim();
                string autoDesc = mAuto.Success ? Regex.Unescape(mAuto.Groups[1].Value).Trim() : "si";

                if (!string.IsNullOrWhiteSpace(urlUnescaped))
                {
                    lista.Add(new ItemColaWeb
                    {
                        Id = id,
                        Url = urlUnescaped,
                        AutoDescargar = autoDesc
                    });
                }
            }

            return lista;
        }

        private static string EscaparJson(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            return texto
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private async Task<string> HttpGetTextoAsync(string url)
        {
            return await Task.Run(() =>
            {
                using (var wc = new WebClient { Encoding = Encoding.UTF8 })
                {
                    return wc.DownloadString(url);
                }
            });
        }

        private async Task<bool> HttpPostEstadoAsync(string url, string mensaje)
        {
            return await Task.Run(() =>
            {
                try
                {
                    using (var wc = new WebClient { Encoding = Encoding.UTF8 })
                    {
                        wc.Headers[HttpRequestHeader.ContentType] = "application/json; charset=utf-8";
                        string body = "{\"mensaje\":\"" + EscaparJson(mensaje) + "\"}";
                        wc.UploadString(url, "POST", body);
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[ColaWeb-Post] " + ex.Message);
                    return false;
                }
            });
        }

        private async Task ConsultarColaWebAsync()
        {
            if (_consultandoColaWeb || IsDisposed || Disposing) return;
            if (string.IsNullOrWhiteSpace(_urlSitioWeb)) return;
            if (!PathManager.HerramientasValidas()) return;

            _consultandoColaWeb = true;
            try
            {
                string endpointPendientes = ArmarUrlQuery(_urlSitioWeb, "pendientes=1");
                string json = await HttpGetTextoAsync(endpointPendientes);
                var items = ParsearItemsPendientesSinDll(json);
                if (items.Count == 0) return;

                foreach (var item in items)
                {
                    if (!EsUrlSoportada(item.Url))
                    {
                        string errUrl = ArmarUrlQuery(_urlSitioWeb, $"estado=1&id={item.Id}&estado_val=error");
                        await HttpPostEstadoAsync(errUrl, "URL no soportada");
                        continue;
                    }

                    if (EsUrlInstagram(item.Url))
                    {
                        int usadas;
                        if (!PuedeDescargarInstagram(out usadas))
                        {
                            string errIg = ArmarUrlQuery(_urlSitioWeb, $"estado=1&id={item.Id}&estado_val=error");
                            await HttpPostEstadoAsync(errIg, $"Límite diario Instagram ({usadas}/{INSTAGRAM_MAX_POR_DIA})");
                            continue;
                        }
                    }

                    bool yaTomado;
                    lock (_idsTomadosEnSesion)
                    {
                        yaTomado = !_idsTomadosEnSesion.Add(item.Id);
                    }
                    if (yaTomado) continue;

                    bool duplicadoEnProceso = false;
                    this.Invoke(new Action(() => duplicadoEnProceso = ExisteUrlDuplicadaActiva(item.Url)));
                    if (duplicadoEnProceso)
                    {
                        string errDup = ArmarUrlQuery(_urlSitioWeb, $"estado=1&id={item.Id}&estado_val=error");
                        await HttpPostEstadoAsync(errDup, "Duplicado omitido en C#");
                        continue;
                    }

                    string urlTomado = ArmarUrlQuery(_urlSitioWeb, $"estado=1&id={item.Id}&estado_val=tomado");
                    bool marcado = await HttpPostEstadoAsync(urlTomado, "Tomado por C# Form1");
                    if (!marcado)
                    {
                        lock (_idsTomadosEnSesion) { _idsTomadosEnSesion.Remove(item.Id); }
                        continue;
                    }

                    DescargaItem descarga = null;
                    this.Invoke(new Action(() =>
                    {
                        _usuarioCambioModoManual = false;
                        if (_modoHistorial)
                        {
                            _modoHistorial = false;
                            ActualizarVisibilidadPaneles();
                        }
                        CrearPanelDescarga(item.Url);
                        lblEstadoGlobal.Text = $"  🌐 Cola web (#{item.Id}): {item.Url}";
                        descarga = _enProceso.Keys.FirstOrDefault(k =>
                            string.Equals(k.Url, item.Url, StringComparison.OrdinalIgnoreCase));
                    }));

                    if (descarga != null)
                    {
                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                await Task.Delay(1500);
                                while (descarga.Iniciada || descarga.EnPausa)
                                    await Task.Delay(1500);

                                bool completada = false;
                                this.Invoke(new Action(() =>
                                {
                                    completada = !_enProceso.ContainsKey(descarga);
                                    ComprobarAutoRedirect();
                                }));

                                string estadoFinal = completada ? "completado" : "error";
                                string msgFinal = completada ? "Descarga completada" : "No completó o quedó pendiente";
                                string urlEstadoFinal = ArmarUrlQuery(_urlSitioWeb, $"estado=1&id={item.Id}&estado_val={estadoFinal}");
                                await HttpPostEstadoAsync(urlEstadoFinal, msgFinal);
                            }
                            catch (Exception exMon) { Debug.WriteLine("[ColaWeb-Mon] " + exMon.Message); }
                            finally
                            {
                                lock (_idsTomadosEnSesion) { _idsTomadosEnSesion.Remove(item.Id); }
                            }
                        });
                    }
                    else
                    {
                        lock (_idsTomadosEnSesion) { _idsTomadosEnSesion.Remove(item.Id); }
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[ColaWeb] " + ex.Message); }
            finally { _consultandoColaWeb = false; }
        }

        public void CancelarApagadoRemoto()
        {
            _shutdownModo = Form4.ShutdownModo.Ninguno;
            _shutdownTimestamp = DateTime.MinValue;
            try { _shutdownTimer?.Stop(); } catch { }
            GuardarShutdown();
            lblEstadoGlobal.Text = "  🔕 Apagado remoto cancelado.";
        }

        public void EjecutarApagadoRemoto(string tipo, int valorSegundos)
        {
            if (_shutdownEjecutadoEnSesion) return;
            if (tipo == "tiempo" && valorSegundos > 0)
            {
                _shutdownModo = Form4.ShutdownModo.Tiempo;
                _shutdownTimestamp = DateTime.Now.AddSeconds(valorSegundos);
                _shutdownTimer.Start();
                lblEstadoGlobal.Text = $"  ⏱ Apagado remoto en {valorSegundos}s.";
            }
            else if (tipo == "al_terminar")
            {
                _shutdownModo = Form4.ShutdownModo.AlTerminarLista;
                _shutdownTimestamp = DateTime.MinValue;
                _shutdownTimer.Stop();
                lblEstadoGlobal.Text = "  ⏱ Apagado remoto al terminar la lista.";
                IntentarShutdownAlTerminarLista();
            }
            else
            {
                lblEstadoGlobal.Text = "  🔴 Apagado remoto inmediato.";
                ApagarSistema();
            }
        }

        private void ReintentarYouTubeFallidos()
        {
            if (!PathManager.HerramientasValidas()) return;
            int activas = 0;
            Form2 pendiente = null;
            foreach (Control c in flowLista.Controls)
            {
                if (c is Form2 f2 && !f2.IsDisposed)
                {
                    var desc = f2.Tag as DescargaItem;
                    if (desc == null) continue;
                    if (desc.Iniciada && !desc.EnPausa) activas++;
                    else if (f2.BtnDescargar.Text.Contains("Reintentar") && f2.BtnDescargar.Enabled && EsUrlYouTubeValida(desc.Url))
                    {
                        if (pendiente == null) pendiente = f2;
                    }
                }
            }
            if (activas > 0 || pendiente == null) return;
            var descarga = pendiente.Tag as DescargaItem;
            if (descarga == null) return;
            try
            {
                pendiente.SetEstadoOcupado();
                lblEstadoGlobal.Text = "  🔄 Reintentando YouTube automáticamente…";
                _ = descarga.IniciarAsync(pendiente.TxtDestino.Text, pendiente.ChkSub.Checked).ContinueWith(t =>
                {
                    try
                    {
                        if (t.Result) pendiente.BeginInvoke(new Action(() => pendiente.SetEstadoListo()));
                        else if (!descarga.EnPausa) pendiente.BeginInvoke(new Action(() => pendiente.SetEstadoReintentar()));
                    }
                    catch { }
                });
            }
            catch (Exception ex) { Debug.WriteLine("[AutoRetryYouTube] " + ex.Message); }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try { _timerColaWeb?.Stop(); _timerColaWeb?.Dispose(); } catch { }
            try { GuardarParcialesEnDisco(); } catch { }
            try { GuardarProcesosEnDisco(); } catch { }
            try { GuardarHistorialEnDisco(); } catch { }
            try { GuardarShutdown(); } catch { }
              try
    {
        foreach (var p in _pushActivas.ToArray())
        {
            try { if (p != null && !p.IsDisposed) p.Close(); } catch { }
        }
        _pushActivas.Clear();
    }
    catch { }
            base.OnFormClosing(e);
        }

        private Image CargarPngConFallback(string pngPathGuardado, string nombreBase)
        {
            if (string.IsNullOrWhiteSpace(pngPathGuardado) || !File.Exists(pngPathGuardado)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(pngPathGuardado);
                using (var ms = new MemoryStream(bytes))
                using (var original = Image.FromStream(ms))
                    return new Bitmap(original);
            }
            catch (Exception ex) { Debug.WriteLine("[CargarPng] " + ex.Message); return null; }
        }

        private static string GuardarPngUnicoPorContenido(string pngOriginal, string carpetaPng)
        {
            if (string.IsNullOrWhiteSpace(pngOriginal) || !File.Exists(pngOriginal)) return null;
            Directory.CreateDirectory(carpetaPng);
            string hash;
            using (var sha = System.Security.Cryptography.SHA256.Create())
            using (var fs = new FileStream(pngOriginal, FileMode.Open, FileAccess.Read, FileShare.Read))
                hash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
            string destino = Path.Combine(carpetaPng, hash + ".png");
            string origenFull = Path.GetFullPath(pngOriginal);
            string destinoFull = Path.GetFullPath(destino);
            lock (PngDedupLock)
            {
                if (string.Equals(origenFull, destinoFull, StringComparison.OrdinalIgnoreCase)) return destino;
                if (File.Exists(destino))
                {
                    try { File.Delete(pngOriginal); } catch { }
                    return destino;
                }
                string temporal = destino + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.Move(pngOriginal, temporal);
                    if (File.Exists(destino)) { try { File.Delete(temporal); } catch { } }
                    else File.Move(temporal, destino);
                }
                catch
                {
                    try { if (File.Exists(temporal)) File.Delete(temporal); } catch { }
                    if (!File.Exists(destino) && File.Exists(pngOriginal)) return pngOriginal;
                }
            }
            return File.Exists(destino) ? destino : (File.Exists(pngOriginal) ? pngOriginal : null);
        }

        private static string SanitizarNombre(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "video";
            var sb = new StringBuilder(nombre.Length);
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in nombre)
                if (Array.IndexOf(invalid, c) < 0) sb.Append(c);
                else sb.Append('_');
            string s = sb.ToString().Trim();
            if (s.Length > 180) s = s.Substring(0, 180).Trim();
            return s.Length == 0 ? "video" : s;
        }

        private void AbrirConfiguracion()
        {
            using (var f4 = new Form4())
            {
                f4.PrecargarShutdown(_shutdownModo, _shutdownTimestamp);
                var dr = f4.ShowDialog(this);
                if (dr == DialogResult.OK)
                {
                    PathManager.Guardar(f4.CarpetaDescargas, f4.CarpetaHerramientas);
                    _carpetaDestino = Path.Combine(PathManager.CarpetaDescargas, "Descargas");
                    _carpetaPngBase = Path.Combine(PathManager.CarpetaDescargas, "png");
                    Directory.CreateDirectory(_carpetaDestino);
                    Directory.CreateDirectory(_carpetaPngBase);
                    _shutdownModo = f4.ShutdownElegido;
                    if (_shutdownModo == Form4.ShutdownModo.Tiempo)
                    {
                        _shutdownTimestamp = DateTime.Now + f4.ShutdownTiempo;
                        _shutdownTimer.Start();
                        lblEstadoGlobal.Text = $"  ⏱ Cierre programado en {f4.ShutdownTiempo:hh\\:mm\\:ss}.";
                    }
                    else if (_shutdownModo == Form4.ShutdownModo.AlTerminarLista)
                    {
                        _shutdownTimestamp = DateTime.MinValue;
                        _shutdownTimer.Stop();
                        lblEstadoGlobal.Text = "  ⏱ Cierre al terminar la lista activo.";
                        IntentarShutdownAlTerminarLista();
                    }
                    else
                    {
                        _shutdownTimestamp = DateTime.MinValue;
                        _shutdownTimer.Stop();
                        lblEstadoGlobal.Text = "  🔕 Cierre automático desactivado.";
                    }
                    GuardarShutdown();
                    if (!PathManager.HerramientasValidas())
                        lblEstadoGlobal.Text = "  ⚠ Configuración guardada pero yt-dlp.exe no se encontró.";
                }
            }
        }

        private void CargarShutdownGuardado()
        {
            _shutdownModo = Form4.ShutdownModo.Ninguno;
            _shutdownTimestamp = DateTime.MinValue;
            try { _shutdownTimer?.Stop(); } catch { }
        }

        private void GuardarShutdown()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_SHUT))
                {
                    if (key == null) return;
                    string modo = _shutdownModo == Form4.ShutdownModo.Tiempo ? "Tiempo" :
                                  _shutdownModo == Form4.ShutdownModo.AlTerminarLista ? "AlTerminarLista" : "Ninguno";
                    key.SetValue("Modo", modo);
                    long unix = _shutdownTimestamp == DateTime.MinValue ? 0 : new DateTimeOffset(_shutdownTimestamp).ToUnixTimeSeconds();
                    key.SetValue("Timestamp", unix);
                }
            }
            catch { }
        }

        private void ComprobarShutdown()
        {
            if (_shutdownEjecutadoEnSesion) return;
            if (_shutdownModo != Form4.ShutdownModo.Tiempo) return;
            if (_shutdownTimestamp == DateTime.MinValue) return;
            if (DateTime.Now >= _shutdownTimestamp)
            {
                _shutdownTimer.Stop();
                ApagarSistema();
            }
        }

        private void IntentarShutdownAlTerminarLista()
        {
            if (_shutdownEjecutadoEnSesion) return;
            if (_shutdownModo != Form4.ShutdownModo.AlTerminarLista) return;
            if (!_huboDescargasEnSesion) return;
            if (TieneDescargasActivasOEnLista()) return;
            _shutdownTimer.Stop();
            ApagarSistema();
        }

        private void ApagarSistema()
        {
            if (_shutdownEjecutadoEnSesion) return;
            if (!_huboDescargasEnSesion) return;
            _shutdownEjecutadoEnSesion = true;
            _shutdownModo = Form4.ShutdownModo.Ninguno;
            _shutdownTimestamp = DateTime.MinValue;
            try { _shutdownTimer?.Stop(); } catch { }
            try { _timerColaWeb?.Stop(); } catch { }
            GuardarShutdown();
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    Arguments = "/s /t 0 /f",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                Process.Start(psi);
            }
            catch (Exception ex) { Debug.WriteLine("[Shutdown] Error: " + ex.Message); }
            try { Application.Exit(); } catch { }
        }

        private void Form1_DragEnter(object sender, DragEventArgs e) => e.Effect = WindowDrag.EfectoParaDrop(e);

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            if (WindowDrag.DetectarTipoDrop(e) == WindowDrag.TipoDrop.Archivos)
            {
                var items = WindowDrag.ObtenerArchivos(e);
                foreach (var path in items)
                {
                    if (Directory.Exists(path) && PathManager.IntentarDescubrirHerramientas(path))
                    {
                        lblEstadoGlobal.Text = "  ✅ Carpeta de herramientas actualizada: " + path;
                        return;
                    }
                }
                foreach (var path in items)
                {
                    if (File.Exists(path))
                    {
                        string dir = Path.GetDirectoryName(path);
                        if (PathManager.IntentarDescubrirHerramientas(dir))
                        {
                            lblEstadoGlobal.Text = "  ✅ Carpeta de herramientas actualizada: " + dir;
                            return;
                        }
                    }
                }
                lblEstadoGlobal.Text = "  ⚠ No se detectó yt-dlp.exe en lo arrastrado.";
                return;
            }
            string txt = WindowDrag.ObtenerTexto(e);
            if (string.IsNullOrWhiteSpace(txt)) return;
            txt = txt.Trim();
            foreach (var linea in txt.Split('\n'))
            {
                string cand = linea.Trim();
                if (EsUrlSoportada(cand)) { ProcesarUrlSoltada(cand); return; }
            }
            if (EsUrlSoportada(txt)) { ProcesarUrlSoltada(txt); return; }
            lblEstadoGlobal.Text = "  ❌ Texto soltado no es una URL soportada.";
        }

        private void ProcesarUrlSoltada(string url)
        {
            if (ExisteUrlDuplicadaActiva(url))
            {
                lblEstadoGlobal.Text = "  ⚠ URL duplicada: ya está en descarga activa.";
                return;
            }
            if (!PathManager.HerramientasValidas())
            {
                lblEstadoGlobal.Text = "  ⚠ No se encontró yt-dlp.exe. Configura la carpeta de herramientas.";
                return;
            }
            if (EsUrlInstagram(url))
            {
                int usadas;
                if (!PuedeDescargarInstagram(out usadas))
                {
                    lblEstadoGlobal.Text = $"  ⛔ Límite diario de Instagram alcanzado ({usadas}/{INSTAGRAM_MAX_POR_DIA}).";
                    return;
                }
            }
            _usuarioCambioModoManual = false;
            if (_modoHistorial) { _modoHistorial = false; ActualizarVisibilidadPaneles(); }
            CrearPanelDescarga(url);
            lblEstadoGlobal.Text = "  ⏳ URL soltada. Iniciando descarga...";
        }

      private void AjustarAnchoTarjetas()
{
    if (flowLista == null || flowLista.IsDisposed) return;
    if (flowLista.Controls.Count == 0) return;

    // Reserva para el scrollbar vertical nativo si está visible.
    // Ajusta el valor según el ancho real de tu scroll (18 está bien en Win10/11).
    const int anchoScrollbarReserva = 18;

    int paddingHorizontal = flowLista.Padding.Left + flowLista.Padding.Right;

    // Ancho que el primer control realmente ocupa contando su Margin
    int margenHorizontalControl = 0;
    Control primero = flowLista.Controls.Count > 0 ? flowLista.Controls[0] : null;
    if (primero != null)
        margenHorizontalControl = primero.Margin.Left + primero.Margin.Right;

    bool hayScrollVertical = flowLista.VerticalScroll.Visible;

    int anchoDisponible = flowLista.ClientSize.Width
                          - paddingHorizontal
                          - margenHorizontalControl
                          - (hayScrollVertical ? anchoScrollbarReserva : 0);

    // Mínimo de seguridad para que no colapse en ventanas muy pequeñas
    if (anchoDisponible < 200) anchoDisponible = 200;

    flowLista.SuspendLayout();
    foreach (Control c in flowLista.Controls)
    {
        if (c is Form2 || c is Form3)
        {
            if (c.Width != anchoDisponible)
                c.Width = anchoDisponible;
            // Altura se respeta (195 para ambos)
            if (c is Form2 && c.Height != 195) c.Height = 195;
            if (c is Form3 && c.Height != 195) c.Height = 195;
        }
    }
    flowLista.ResumeLayout();
}
        private void ActualizarVisibilidadPaneles()
        {
            flowLista.SuspendLayout();
            foreach (Control c in flowLista.Controls)
            {
                if (c is Form2 f2) f2.Visible = !_modoHistorial;
                else if (c is Form3 f3) f3.Visible = _modoHistorial;
            }
            flowLista.ResumeLayout();
            if (btnDescargados != null) btnDescargados.Text = _modoHistorial ? "EN PROCESO" : "FINALIZADO";
        }

        private void ComprobarAutoRedirect()
        {
            int activos = 0;
            foreach (Control c in flowLista.Controls) if (c is Form2 f2 && !f2.IsDisposed) activos++;
            if (activos == 0 && !_usuarioCambioModoManual && !_modoHistorial && _historial.Count > 0)
            {
                _modoHistorial = true;
                ActualizarVisibilidadPaneles();
                AjustarAnchoTarjetas();
                lblEstadoGlobal.Text = $"  ✅ Lista completada. Mostrando {_historial.Count} descarga(s) completada(s).";
            }
            IntentarAutoReintentarUltimo();
            IntentarShutdownAlTerminarLista();
        }

        private void IntentarAutoReintentarUltimo()
        {
            if (_enProceso.Count == 0) return;
            if (!PathManager.HerramientasValidas()) return;
            Form2 ultimoEnReintentar = null;
            DescargaItem ultimaDescarga = null;
            int totalProcesando = 0;
            var controles = new List<Form2>();
            foreach (Control c in flowLista.Controls) if (c is Form2 f2 && !f2.IsDisposed) controles.Add(f2);
            for (int i = controles.Count - 1; i >= 0; i--)
            {
                var f2 = controles[i];
                var desc = f2.Tag as DescargaItem;
                if (desc == null) continue;
                bool activa = desc.Iniciada && !desc.EnPausa;
                if (activa) totalProcesando++;
                if (!activa && f2.Visible && f2.BtnDescargar.Text.Contains("Reintentar") && f2.BtnDescargar.Enabled)
                {
                    if (ultimoEnReintentar == null) { ultimoEnReintentar = f2; ultimaDescarga = desc; }
                }
            }
            if (totalProcesando > 0) return;
            if (ultimoEnReintentar == null || ultimaDescarga == null) return;
            try
            {
                if (!ultimaDescarga.Iniciada && ultimaDescarga.HayDescargaCompletaPendienteDeCaratula)
                {
                    _ = ultimaDescarga.ReintentarIncrustacionAsync(ultimoEnReintentar.TxtDestino.Text);
                }
                else
                {
                    ultimoEnReintentar.SetEstadoOcupado();
                    _ = ultimaDescarga.IniciarAsync(ultimoEnReintentar.TxtDestino.Text, ultimoEnReintentar.ChkSub.Checked).ContinueWith(t =>
                    {
                        try
                        {
                            if (t.Result) ultimoEnReintentar.BeginInvoke(new Action(() => ultimoEnReintentar.SetEstadoListo()));
                            else if (!ultimaDescarga.EnPausa) ultimoEnReintentar.BeginInvoke(new Action(() => ultimoEnReintentar.SetEstadoReintentar()));
                        }
                        catch { }
                    });
                }
                lblEstadoGlobal.Text = "  🔄 Reintentando automáticamente el último pendiente…";
            }
            catch (Exception ex) { Debug.WriteLine("[AutoRetry] " + ex.Message); }
        }

        private void ValidarHistorial()
        {
            bool cambio = false;
            for (int i = _historial.Count - 1; i >= 0; i--)
            {
                var f3 = _historial[i];
                if (f3 == null || f3.IsDisposed) { _historial.RemoveAt(i); cambio = true; continue; }
                if (!f3.ExisteArchivo())
                {
                    try { flowLista.Controls.Remove(f3); } catch { }
                    try { f3.PicMiniatura.Image?.Dispose(); } catch { }
                    f3.Dispose();
                    _historial.RemoveAt(i);
                    cambio = true;
                }
            }
            if (cambio)
            {
                GuardarHistorialEnDisco();
                AjustarAnchoTarjetas();
                if (_modoHistorial) lblEstadoGlobal.Text = $"  ✅ Mostrando {_historial.Count} descarga(s) completada(s).";
            }
        }

        private void GuardarHistorialEnDisco()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_HIST_KEY))
                {
                    if (key == null) return;
                    foreach (var name in key.GetValueNames()) try { key.DeleteValue(name, false); } catch { }
                    foreach (var sub in key.GetSubKeyNames()) try { key.DeleteSubKeyTree(sub, false); } catch { }
                    int i = 0;
                    foreach (var f3 in _historial)
                    {
                        if (f3 == null || f3.IsDisposed) continue;
                        if (!f3.ExisteArchivo()) continue;
                        using (var sub = key.CreateSubKey(i.ToString()))
                        {
                            if (sub == null) continue;
                            sub.SetValue("ArchivoPath", f3.ArchivoPath ?? "");
                            sub.SetValue("CarpetaDestino", f3.CarpetaDestino ?? "");
                            sub.SetValue("NombreBase", f3.NombreBase ?? "");
                            sub.SetValue("Titulo", f3.LblTitulo.Text ?? "");
                            sub.SetValue("Fecha", f3.LblFecha.Text ?? "");
                            sub.SetValue("Tamano", f3.LblTamano.Text ?? "");
                            sub.SetValue("PngPath", f3.PngPathGuardado ?? "");
                        }
                        i++;
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Historial] Error guardando: " + ex.Message); }
        }

        private void CargarHistorialDesdeDisco()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(REG_HIST_KEY))
                {
                    if (key == null) return;
                    foreach (var subName in key.GetSubKeyNames())
                    {
                        using (var sub = key.OpenSubKey(subName))
                        {
                            if (sub == null) continue;
                            string archivoPath = sub.GetValue("ArchivoPath", "")?.ToString() ?? "";
                            string carpeta = sub.GetValue("CarpetaDestino", "")?.ToString() ?? "";
                            string nombreBase = sub.GetValue("NombreBase", "")?.ToString() ?? "";
                            string titulo = sub.GetValue("Titulo", "")?.ToString() ?? "";
                            string fecha = sub.GetValue("Fecha", "")?.ToString() ?? "";
                            string tamano = sub.GetValue("Tamano", "")?.ToString() ?? "";
                            string pngPath = sub.GetValue("PngPath", "")?.ToString() ?? "";
                            string archivoReal = archivoPath;
                            bool existe = !string.IsNullOrEmpty(archivoReal) && File.Exists(archivoReal);
                            if (!existe && !string.IsNullOrEmpty(carpeta) && Directory.Exists(carpeta) && !string.IsNullOrEmpty(nombreBase))
                            {
                                try
                                {
                                    string[] exts = { ".mp4", ".mkv", ".webm", ".mov" };
                                    foreach (var ext in exts)
                                    {
                                        string cand = Path.Combine(carpeta, nombreBase + ext);
                                        if (File.Exists(cand)) { archivoReal = cand; existe = true; break; }
                                    }
                                    if (!existe)
                                    {
                                        var encontrados = Directory.GetFiles(carpeta, nombreBase + ".*", SearchOption.AllDirectories);
                                        foreach (var f in encontrados)
                                        {
                                            string ex = Path.GetExtension(f).ToLowerInvariant();
                                            if (ex == ".mp4" || ex == ".mkv" || ex == ".webm" || ex == ".mov")
                                            {
                                                archivoReal = f;
                                                existe = true;
                                                break;
                                            }
                                        }
                                    }
                                }
                                catch { }
                            }
                            if (!existe) continue;
                            AgregarForm3AlHistorial(
                                archivoReal,
                                carpeta,
                                string.IsNullOrEmpty(nombreBase) ? Path.GetFileNameWithoutExtension(archivoReal) : nombreBase,
                                string.IsNullOrEmpty(titulo) ? Path.GetFileNameWithoutExtension(archivoReal) : titulo,
                                string.IsNullOrEmpty(fecha) ? "Completado: --" : fecha,
                                tamano,
                                pngPath,
                                persistir: false
                            );
                        }
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Historial] Error cargando: " + ex.Message); }
        }

        private void GuardarProcesosEnDisco()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_PROCESO))
                {
                    if (key == null) return;
                    foreach (var name in key.GetValueNames()) try { key.DeleteValue(name, false); } catch { }
                    foreach (var sub in key.GetSubKeyNames()) try { key.DeleteSubKeyTree(sub, false); } catch { }
                    int i = 0;
                    foreach (var kv in _enProceso)
                    {
                        var desc = kv.Key;
                        var card = kv.Value;
                        if (desc == null || card == null || card.IsDisposed) continue;
                        using (var sub = key.CreateSubKey(i.ToString()))
                        {
                            if (sub == null) continue;
                            sub.SetValue("Url", desc.Url ?? "");
                            sub.SetValue("Destino", card.TxtDestino?.Text ?? "");
                            sub.SetValue("Titulo", card.LblTitulo?.Text ?? "");
                            sub.SetValue("PngPath", card.PngPathActual ?? "");
                            sub.SetValue("Calidad", card.LblCalidad?.Text ?? "");
                        }
                        i++;
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Procesos] Error guardando: " + ex.Message); }
        }

        private void CargarProcesosDesdeDisco()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(REG_PROCESO))
                {
                    if (key == null) return;
                    foreach (var subName in key.GetSubKeyNames())
                    {
                        using (var sub = key.OpenSubKey(subName))
                        {
                            if (sub == null) continue;
                            string url = sub.GetValue("Url", "")?.ToString() ?? "";
                            if (string.IsNullOrWhiteSpace(url) || ExisteUrlDuplicadaActiva(url)) continue;
                            string destino = sub.GetValue("Destino", "")?.ToString() ?? "";
                            string titulo = sub.GetValue("Titulo", "")?.ToString() ?? "";
                            string png = sub.GetValue("PngPath", "")?.ToString() ?? "";
                            string calidad = sub.GetValue("Calidad", "")?.ToString() ?? "";
                            RecrearForm2DesdeDisco(url, destino, titulo, png, calidad);
                        }
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Procesos] Error cargando: " + ex.Message); }
        }

        private void RecrearForm2DesdeDisco(string url, string destino, string titulo, string pngPath, string calidad)
        {
            var card = new Form2 { Width = 730, Height = 195, Margin = new Padding(0, 0, 0, 10) };
            card.SetUrl(url);
            card.SetDestino(string.IsNullOrWhiteSpace(destino) ? _carpetaDestino : destino);
            card.SetTitulo(string.IsNullOrWhiteSpace(titulo) ? "Video" : titulo);
            card.SetCalidad(string.IsNullOrWhiteSpace(calidad) ? "Restaurado" : calidad);
            var descarga = new DescargaItem(url, card);
            card.Tag = descarga;
            ConectarEventosForm2(card, descarga);
            _enProceso[descarga] = card;
            flowLista.SuspendLayout();
            flowLista.Controls.Add(card);
            flowLista.Controls.SetChildIndex(card, 0);
            flowLista.ResumeLayout();
            AjustarAnchoTarjetas();
            string nombreBase = !string.IsNullOrWhiteSpace(pngPath) ? Path.GetFileNameWithoutExtension(pngPath) :
                                (!string.IsNullOrWhiteSpace(titulo) ? SanitizarNombre(titulo) : null);
            Image img = CargarPngConFallback(pngPath, nombreBase);
            if (img != null)
            {
                try
                {
                    card.PicMiniatura.Image?.Dispose();
                    card.PicMiniatura.Image = img;
                    card.PicMiniatura.SizeMode = PictureBoxSizeMode.Zoom;
                    card.PicMiniatura.Refresh();
                    card.PngPathActual = File.Exists(pngPath) ? pngPath : null;
                }
                catch { }
            }
            card.SetEstadoReintentar();
        }

        private void GuardarParcialesEnDisco()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_PARCIALES))
                {
                    if (key == null) return;
                    foreach (var name in key.GetValueNames()) try { key.DeleteValue(name, false); } catch { }
                    int i = 0;
                    foreach (var kv in _urlANombreBase)
                    {
                        if (string.IsNullOrEmpty(kv.Key) || string.IsNullOrEmpty(kv.Value)) continue;
                        key.SetValue(i.ToString(), kv.Key + "|||" + kv.Value);
                        i++;
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Parciales] Error guardando: " + ex.Message); }
        }

        private void CargarParcialesDesdeDisco()
        {
            _urlANombreBase.Clear();
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(REG_PARCIALES))
                {
                    if (key == null) return;
                    foreach (var name in key.GetValueNames())
                    {
                        string v = key.GetValue(name, "")?.ToString() ?? "";
                        int sep = v.IndexOf("|||", StringComparison.Ordinal);
                        if (sep <= 0) continue;
                        string url = v.Substring(0, sep);
                        string nom = v.Substring(sep + 3);
                        if (!string.IsNullOrEmpty(url) && !string.IsNullOrEmpty(nom)) _urlANombreBase[url] = nom;
                    }
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Parciales] Error cargando: " + ex.Message); }
        }

        public void RegistrarParcial(string url, string nombreBase)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(nombreBase)) return;
            _urlANombreBase[url] = nombreBase;
            GuardarParcialesEnDisco();
        }

        public void OlvidarParcial(string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            if (_urlANombreBase.Remove(url)) GuardarParcialesEnDisco();
        }

        private void DetectarParcialesHuerfanos()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_carpetaDestino) || !Directory.Exists(_carpetaDestino)) return;
                var parts = Directory.GetFiles(_carpetaDestino, "*.part", SearchOption.AllDirectories);
                if (parts.Length == 0) return;
                foreach (var partPath in parts)
                {
                    string nombreArchivo = Path.GetFileNameWithoutExtension(partPath);
                    string nombreBaseLimpio = nombreArchivo;
                    string[] exts = { ".mp4", ".mkv", ".webm", ".mov", ".ts", ".f137", ".f140", ".f251", ".f248", ".f247", ".f136", ".f135" };
                    foreach (var ex in exts)
                    {
                        if (nombreBaseLimpio.EndsWith(ex, StringComparison.OrdinalIgnoreCase))
                        {
                            nombreBaseLimpio = nombreBaseLimpio.Substring(0, nombreBaseLimpio.Length - ex.Length);
                            break;
                        }
                    }
                    string urlEncontrada = null;
                    foreach (var kv in _urlANombreBase)
                    {
                        if (string.Equals(kv.Value, nombreBaseLimpio, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(kv.Value, nombreArchivo, StringComparison.OrdinalIgnoreCase))
                        {
                            urlEncontrada = kv.Key;
                            break;
                        }
                    }
                    if (string.IsNullOrEmpty(urlEncontrada))
                    {
                        Debug.WriteLine("[Parciales] .part sin URL asociada: " + partPath);
                        continue;
                    }
                    if (ExisteUrlDuplicadaActiva(urlEncontrada)) continue;
                    RecrearForm2DesdeParcial(urlEncontrada, nombreBaseLimpio, partPath);
                }
            }
            catch (Exception ex) { Debug.WriteLine("[Parciales] Detectar: " + ex.Message); }
        }

        private void RecrearForm2DesdeParcial(string url, string nombreBase, string partPath)
        {
            var card = new Form2 { Width = 730, Height = 195, Margin = new Padding(0, 0, 0, 10) };
            card.SetUrl(url);
            card.SetDestino(_carpetaDestino);
            card.SetTitulo(nombreBase);
            card.SetCalidad("Parcial (reanudar)");
            var descarga = new DescargaItem(url, card);
            card.Tag = descarga;
            ConectarEventosForm2(card, descarga);
            _enProceso[descarga] = card;
            flowLista.SuspendLayout();
            flowLista.Controls.Add(card);
            flowLista.Controls.SetChildIndex(card, 0);
            flowLista.ResumeLayout();
            AjustarAnchoTarjetas();
            Image img = CargarPngConFallback(null, nombreBase);
            if (img != null)
            {
                try
                {
                    card.PicMiniatura.Image?.Dispose();
                    card.PicMiniatura.Image = img;
                    card.PicMiniatura.SizeMode = PictureBoxSizeMode.Zoom;
                    card.PicMiniatura.Refresh();
                }
                catch { }
            }
            card.SetEstadoReintentar();
            lblEstadoGlobal.Text = $"  🔄 Parcial detectado: {nombreBase}. Pulsa Reintentar para continuar.";
        }

        private void ConectarEventosForm2(Form2 card, DescargaItem descarga)
        {
            string url = descarga.Url;
            card.UrlDropped += (s, ev) => ProcesarUrlSoltada(ev.Url);
            card.BotonCarpetaClick += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog())
                {
                    if (Directory.Exists(card.TxtDestino.Text)) fbd.SelectedPath = card.TxtDestino.Text;
                    if (fbd.ShowDialog() == DialogResult.OK) card.TxtDestino.Text = fbd.SelectedPath;
                }
            };
            card.AbrirUrlEnNavegador += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); }
                catch (Exception ex) { lblEstadoGlobal.Text = "  ❌ No se pudo abrir el navegador: " + ex.Message; }
            };
            card.AbrirCarpetaDescargador += (s, e) =>
            {
                try
                {
                    string destino = card.TxtDestino.Text?.Trim();
                    if (string.IsNullOrWhiteSpace(destino) || !Directory.Exists(destino))
                    {
                        destino = _carpetaDestino;
                        Directory.CreateDirectory(destino);
                    }
                    Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{destino}\"", UseShellExecute = true });
                    lblEstadoGlobal.Text = "  📂 Carpeta abierta: " + destino;
                }
                catch (Exception ex) { lblEstadoGlobal.Text = "  ❌ No se pudo abrir la carpeta: " + ex.Message; }
            };
            card.BotonEliminarClick += (s, e) =>
            {
                descarga.Cancelar();
                descarga.Dispose();
                if (card.PicMiniatura.Image != null) { card.PicMiniatura.Image.Dispose(); card.PicMiniatura.Image = null; }
                _enProceso.Remove(descarga);
                flowLista.Controls.Remove(card);
                card.Dispose();
                OlvidarParcial(descarga.Url);
                GuardarProcesosEnDisco();
                lblEstadoGlobal.Text = "  🗑 Panel eliminado.";
                ComprobarAutoRedirect();
            };
            card.BotonPausaClick += async (s, e) =>
            {
                if (!descarga.Iniciada && !descarga.EnPausa)
                {
                    lblEstadoGlobal.Text = "  ℹ️ Pulsa primero Descargar.";
                    return;
                }
                if (!descarga.EnPausa)
                {
                    card.BtnPausa.Text = "⏳ Pausando...";
                    card.BtnPausa.Enabled = false;
                    await descarga.PausarAsync();
                    card.BtnPausa.Text = "▶ Continuar";
                    card.BtnPausa.BackColor = BgVerde;
                    card.BtnPausa.Enabled = true;
                    card.SetEstadoDescargando();
                    card.BtnDescargar.Text = "▶ Reanudar";
                    card.BtnDescargar.BackColor = BgVerde;
                }
                else
                {
                    descarga.EnPausa = false;
                    card.BtnPausa.Text = "⏸ Pausar";
                    card.BtnPausa.BackColor = BgButton;
                    card.SetEstadoOcupado();
                    await descarga.ReanudarAsync(card.TxtDestino.Text, card.ChkSub.Checked);
                    if (!descarga.EnPausa && !descarga.Iniciada) card.SetEstadoListo();
                    else card.SetEstadoReintentar();
                }
            };
            card.BotonDescargarClick += async (s, e) => { await EjecutarBotonDescargar(descarga, card); };
        }

        private static bool PuedeDescargarInstagram(out int usadasHoy)
        {
            usadasHoy = 0;
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_KEY))
                {
                    if (key == null) return true;
                    string fechaGuardada = key.GetValue(REG_DATE, "").ToString();
                    string hoy = DateTime.Now.ToString("yyyyMMdd");
                    if (fechaGuardada != hoy)
                    {
                        key.SetValue(REG_DATE, hoy);
                        key.SetValue(REG_COUNT, 0);
                        usadasHoy = 0;
                        return true;
                    }
                    int count = 0;
                    int.TryParse(key.GetValue(REG_COUNT, "0").ToString(), out count);
                    usadasHoy = count;
                    return count < INSTAGRAM_MAX_POR_DIA;
                }
            }
            catch { return true; }
        }

        private static void IncrementarContadorInstagram()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_KEY))
                {
                    if (key == null) return;
                    string hoy = DateTime.Now.ToString("yyyyMMdd");
                    string fechaGuardada = key.GetValue(REG_DATE, "").ToString();
                    int count = 0;
                    if (fechaGuardada == hoy) int.TryParse(key.GetValue(REG_COUNT, "0").ToString(), out count);
                    key.SetValue(REG_DATE, hoy);
                    key.SetValue(REG_COUNT, count + 1);
                }
            }
            catch { }
        }

        private void PegarUrlDelPortapapeles()
        {
            if (!Clipboard.ContainsText()) { lblEstadoGlobal.Text = "  ❌ El portapapeles no contiene texto."; return; }
            string url = Clipboard.GetText().Trim();
            if (!EsUrlSoportada(url)) { lblEstadoGlobal.Text = "  ❌ URL no soportada."; return; }
            if (ExisteUrlDuplicadaActiva(url)) { lblEstadoGlobal.Text = "  ⚠ URL duplicada: ya está en descarga activa."; return; }
            if (!PathManager.HerramientasValidas()) { lblEstadoGlobal.Text = "  ⚠ No se encontró yt-dlp.exe. Configura la carpeta de herramientas."; return; }
            if (EsUrlInstagram(url))
            {
                int usadas;
                if (!PuedeDescargarInstagram(out usadas))
                {
                    lblEstadoGlobal.Text = $"  ⛔ Límite diario de Instagram alcanzado ({usadas}/{INSTAGRAM_MAX_POR_DIA}). Intenta mañana.";
                    return;
                }
            }
            _usuarioCambioModoManual = false;
            if (_modoHistorial) { _modoHistorial = false; ActualizarVisibilidadPaneles(); }
            CrearPanelDescarga(url);
            lblEstadoGlobal.Text = "  ⏳ Panel creado. Iniciando descarga automática...";
        }

        private static bool EsUrlYouTubeValida(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("youtube.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("youtu.be", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlFacebook(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("facebook.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("fb.watch", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlInstagram(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("instagram.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("ig.me", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlThreads(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("threads.net", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("threads.com", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlOkRu(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("ok.ru", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("odnoklassniki.ru", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlTwitch(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;
            return url.IndexOf("twitch.tv", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   url.IndexOf("clips.twitch.tv", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool EsUrlSoportada(string url)
        {
            return EsUrlYouTubeValida(url) || EsUrlFacebook(url) || EsUrlInstagram(url) ||
                   EsUrlThreads(url) || EsUrlOkRu(url) || EsUrlTwitch(url);
        }

        private void LimpiarTodo()
        {
            var paneles = new List<Control>();
            foreach (Control c in flowLista.Controls) if (c is Form2) paneles.Add(c);
            foreach (var c in paneles) { try { flowLista.Controls.Remove(c); } catch { } c.Dispose(); }
            _enProceso.Clear();
            GuardarProcesosEnDisco();
            lblEstadoGlobal.Text = "  🧹 Lista de descargas en proceso limpiada.";
            ComprobarAutoRedirect();
        }

        private void BorrarTodoElRegistro()
        {
            var dr = MessageBox.Show(
                "¿Borrar TODA la configuración guardada?\n\n" +
                "· Historial de descargas\n· Descargas en proceso\n· Parciales (.part) recordados\n" +
                "· Cierre automático programado\n· Contador de Instagram\n· Carpetas configuradas\n\n" +
                "Los archivos descargados NO se borran, solo el registro de la app.\n\n¿Continuar?",
                "Borrar registro",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2
            );
            if (dr != DialogResult.Yes) return;
            _shutdownModo = Form4.ShutdownModo.Ninguno;
            _shutdownTimestamp = DateTime.MinValue;
            try { _shutdownTimer?.Stop(); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\YOUTUBEDownloader", false); } catch (Exception ex) { Debug.WriteLine("[Registro] Error borrando: " + ex.Message); }
            _huboDescargasEnSesion = false;
            _shutdownEjecutadoEnSesion = false;
            _usuarioCambioModoManual = false;
            _modoHistorial = false;
            try
            {
                flowLista.SuspendLayout();
                var copia = new List<Control>();
                foreach (Control c in flowLista.Controls) copia.Add(c);
                foreach (var c in copia) { try { flowLista.Controls.Remove(c); } catch { } try { c.Dispose(); } catch { } }
                flowLista.ResumeLayout();
            }
            catch { }
            _historial.Clear();
            _enProceso.Clear();
            _urlANombreBase.Clear();
            try
            {
                PathManager.Cargar();
                _carpetaDestino = Path.Combine(PathManager.CarpetaDescargas, "Descargas");
                _carpetaPngBase = Path.Combine(PathManager.CarpetaDescargas, "png");
                Directory.CreateDirectory(_carpetaDestino);
                Directory.CreateDirectory(_carpetaPngBase);
            }
            catch { }
            CargarUrlSitioWebGuardada();
            ActualizarVisibilidadPaneles();
            AjustarAnchoTarjetas();
            lblEstadoGlobal.Text = "  🧹 Registro borrado. Se volverá a guardar automáticamente al usar la app.";
        }

        private void CrearPanelDescarga(string url)
        {
            if (ExisteUrlDuplicadaActiva(url)) return;
            _huboDescargasEnSesion = true;
            var card = new Form2 { Width = 730, Height = 195, Margin = new Padding(0, 0, 0, 10) };
            card.SetUrl(url);
            card.SetDestino(_carpetaDestino);
            string etiquetaCalidad = "HD 1080p";
            if (EsUrlFacebook(url)) etiquetaCalidad = "FB Reel";
            else if (EsUrlInstagram(url)) etiquetaCalidad = "Instagram";
            else if (EsUrlThreads(url)) etiquetaCalidad = "Threads";
            else if (EsUrlOkRu(url)) etiquetaCalidad = "OK.ru";
            else if (EsUrlTwitch(url)) etiquetaCalidad = "Twitch";
            card.SetCalidad(etiquetaCalidad);
            var descarga = new DescargaItem(url, card);
            card.Tag = descarga;
            ConectarEventosForm2(card, descarga);
            _enProceso[descarga] = card;
            flowLista.SuspendLayout();
            flowLista.Controls.Add(card);
            flowLista.Controls.SetChildIndex(card, 0);
            flowLista.ResumeLayout();
            flowLista.ScrollControlIntoView(card);
            AjustarAnchoTarjetas();
            _ = descarga.CargarMetadatosAsync();
            _ = AutoIniciarDescargaAsync(descarga, card);
        }

        private async Task EjecutarBotonDescargar(DescargaItem descarga, Form2 card)
        {
            if (descarga.Iniciada && !descarga.EnPausa && !descarga.HayDescargaCompletaPendienteDeCaratula)
            {
                descarga.EnPausa = true;
                card.BtnDescargar.Text = "⏳...";
                card.BtnDescargar.Enabled = false;
                await descarga.PausarAsync();
                card.BtnDescargar.Text = "▶ Reanudar";
                card.BtnDescargar.BackColor = BgVerde;
                card.BtnDescargar.Enabled = true;
                card.BtnPausa.Text = "▶ Continuar";
                card.BtnPausa.BackColor = BgVerde;
                return;
            }
            if (descarga.EnPausa)
            {
                _huboDescargasEnSesion = true;
                descarga.EnPausa = false;
                card.SetEstadoOcupado();
                await descarga.ReanudarAsync(card.TxtDestino.Text, card.ChkSub.Checked);
                if (!descarga.EnPausa && !descarga.Iniciada) card.SetEstadoListo();
                else card.SetEstadoReintentar();
                return;
            }
            string destino = card.TxtDestino.Text?.Trim();
            if (string.IsNullOrWhiteSpace(destino)) { lblEstadoGlobal.Text = "  ❌ Carpeta destino inválida."; return; }
            try { Directory.CreateDirectory(destino); } catch { lblEstadoGlobal.Text = "  ❌ No se pudo crear la carpeta."; return; }
            if (EsUrlInstagram(descarga.Url) && !descarga.Iniciada && !descarga.HayDescargaCompletaPendienteDeCaratula)
            {
                int usadas;
                if (!PuedeDescargarInstagram(out usadas))
                {
                    lblEstadoGlobal.Text = $"  ⛔ Límite diario de Instagram alcanzado ({usadas}/{INSTAGRAM_MAX_POR_DIA}). Intenta mañana.";
                    return;
                }
            }
            if (!descarga.Iniciada && descarga.HayDescargaCompletaPendienteDeCaratula)
            {
                _huboDescargasEnSesion = true;
                card.SetEstadoOcupado();
                bool okRetry = await descarga.ReintentarIncrustacionAsync(destino);
                if (okRetry) card.SetEstadoListo();
                else card.SetEstadoReintentar();
                return;
            }
            if (descarga.Iniciada) { lblEstadoGlobal.Text = "  ℹ️ La descarga ya está en curso."; return; }
            _huboDescargasEnSesion = true;
            card.SetEstadoOcupado();
            bool ok = await descarga.IniciarAsync(destino, card.ChkSub.Checked);
            if (ok) card.SetEstadoListo();
            else if (!descarga.EnPausa) card.SetEstadoReintentar();
            if (ok && EsUrlInstagram(descarga.Url) && !descarga.InstagramContado)
            {
                IncrementarContadorInstagram();
                descarga.InstagramContado = true;
            }
        }

        private async Task AutoIniciarDescargaAsync(DescargaItem descarga, Form2 card)
        {
            await Task.Delay(200);
            if (descarga.Iniciada) return;
            string destino = card.TxtDestino.Text?.Trim();
            if (string.IsNullOrWhiteSpace(destino)) { lblEstadoGlobal.Text = "  ❌ Carpeta destino inválida."; return; }
            try { Directory.CreateDirectory(destino); } catch { lblEstadoGlobal.Text = "  ❌ No se pudo crear la carpeta."; return; }
            _huboDescargasEnSesion = true;
            card.SetEstadoOcupado();
            bool ok = await descarga.IniciarAsync(destino, card.ChkSub.Checked);
            if (ok) card.SetEstadoListo();
            else if (!descarga.EnPausa) card.SetEstadoReintentar();
            if (ok && EsUrlInstagram(descarga.Url) && !descarga.InstagramContado)
            {
                IncrementarContadorInstagram();
                descarga.InstagramContado = true;
            }
        }
private void NotificarDescargaCompletada(string titulo, string pngPath)
{
    try
    {
        // Incrementar el contador del botón FINALIZADO
        _contadorFinalizados++;
        if (btnFinalizado != null && !btnFinalizado.IsDisposed)
        {
            void Actualizar()
            {
                if (btnFinalizado.IsDisposed) return;
                btnFinalizado.Text = "FINALIZADO " + _contadorFinalizados;
                btnFinalizado.Refresh();
            }
            if (btnFinalizado.InvokeRequired) btnFinalizado.BeginInvoke((Action)Actualizar);
            else Actualizar();
        }

        // Lanzar notificación push (limitando simultáneas)
        void LanzarPush()
        {
            try
            {
                // Limpiar push cerradas
                _pushActivas.RemoveAll(p => p == null || p.IsDisposed);
                if (_pushActivas.Count >= MAX_PUSH_SIMULTANEAS)
                {
                    try
                    {
                        var primera = _pushActivas[0];
                        _pushActivas.RemoveAt(0);
                        if (primera != null && !primera.IsDisposed)
                        {
                            try { primera.Close(); } catch { }
                        }
                    }
                    catch { }
                }
                var push = new Push(titulo, pngPath);
                push.FormClosed += (s, e) =>
                {
                    try
                    {
                        _pushActivas.Remove(push);
                        ReposicionarPushActivas();
                    }
                    catch { }
                };
                _pushActivas.Add(push);
                push.Show();
                ReposicionarPushActivas();
            }
            catch (Exception ex) { Debug.WriteLine("[Push] " + ex.Message); }
        }

        if (IsHandleCreated && !IsDisposed)
        {
            try { BeginInvoke(new Action(LanzarPush)); }
            catch { LanzarPush(); }
        }
        else LanzarPush();
    }
    catch (Exception ex)
    {
        Debug.WriteLine("[NotificarDescargaCompletada] " + ex.Message);
    }
}

private void ReposicionarPushActivas()
{
    try
    {
        var wa = Screen.PrimaryScreen.WorkingArea;
        int xFinal = wa.Right - 340 - 16;
        int yBase = wa.Bottom - 110 - 16;
        for (int i = _pushActivas.Count - 1; i >= 0; i--)
        {
            var p = _pushActivas[i];
            if (p == null || p.IsDisposed) continue;
            int destinoTop = yBase - (i * (110 + SEPARACION_PUSH_PX));
            // Nota: Push gestiona su propia animación en OnLoad; aquí solo ajustamos
            // el destino final para las ya visibles (las nuevas lo aplicarán en OnLoad).
            if (p.Opacity >= 1.0)
            {
                try { p.Top = destinoTop; p.Left = xFinal; } catch { }
            }
        }
    }
    catch { }
}

        private void MoverAHistorial(DescargaItem descarga, string mp4Path, string pngPath)
        {
            if (descarga == null) return;
            if (!_enProceso.TryGetValue(descarga, out var card2)) return;
            flowLista.SuspendLayout();
            flowLista.Controls.Remove(card2);
            flowLista.ResumeLayout();
            _enProceso.Remove(descarga);
            if (card2.PicMiniatura.Image != null) { card2.PicMiniatura.Image.Dispose(); card2.PicMiniatura.Image = null; }
            card2.Dispose();
            GuardarProcesosEnDisco();
            OlvidarParcial(descarga.Url);
            string carpeta = Path.GetDirectoryName(mp4Path);
            if (string.IsNullOrEmpty(carpeta)) carpeta = _carpetaDestino;
            string nombreBase = Path.GetFileNameWithoutExtension(mp4Path);
            string titulo = nombreBase;
            string fecha = "Completado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            string tamano = null;
            try { if (File.Exists(mp4Path)) tamano = (new FileInfo(mp4Path).Length / (1024.0 * 1024.0)).ToString("0.00") + " MB"; } catch { }
            AgregarForm3AlHistorial(mp4Path, carpeta, nombreBase, titulo, fecha, tamano, pngPath, persistir: true);
            lblEstadoGlobal.Text = "  ✅ Descarga completada y movida al historial.";
                // ── NUEVO: contador FINALIZADO + push ──
    NotificarDescargaCompletada(titulo, pngPath);
            ComprobarAutoRedirect();
        }

        private void AgregarForm3AlHistorial(string archivoPath, string carpetaDestino, string nombreBase, string titulo, string fecha, string tamano, string pngPath = null, bool persistir = true)
{
    var f3 = new Form3
    {
        Width = 730,
        Height = 195,
        Margin = new Padding(0, 0, 0, 10),
        ArchivoPath = archivoPath,
        CarpetaDestino = carpetaDestino,
        NombreBase = nombreBase,
        PngPathGuardado = pngPath,
        Visible = _modoHistorial
    };
    f3.LblTitulo.Text = titulo ?? nombreBase;
    f3.LblRuta.Text = archivoPath;
    f3.LblFecha.Text = fecha ?? "Completado: --";
    f3.TxtRuta.Text = archivoPath;
    if (!string.IsNullOrEmpty(tamano)) f3.LblTamano.Text = tamano;

    string nombreBasePng = !string.IsNullOrWhiteSpace(nombreBase) ? nombreBase : Path.GetFileNameWithoutExtension(archivoPath);
    Image imgCargada = CargarPngConFallback(pngPath, nombreBasePng);

    // ═══════════════════════════════════════════════════════════════════════
    // ═══ RESPALDO: imagen estática Player.png cuando no hay PNG del video ═══
    // ═══════════════════════════════════════════════════════════════════════
    if (imgCargada == null)
    {
        try
        {
            // Ruta fija al placeholder (ajústala si mueves la carpeta ims)
            string rutaPlaceholder = @"D:\YOU EXE\ims\Player.png";

            // Fallback: si no existe en D:, intentar junto al EXE en \ims\Player.png
            if (!File.Exists(rutaPlaceholder))
            {
                string carpetaExe = Path.GetDirectoryName(Application.ExecutablePath) ?? "";
                string rutaAlt = Path.Combine(carpetaExe, "ims", "Player.png");
                if (File.Exists(rutaAlt)) rutaPlaceholder = rutaAlt;
            }

            if (File.Exists(rutaPlaceholder))
            {
                // Importante: clonar el stream para que el archivo no quede bloqueado
                byte[] bytes = File.ReadAllBytes(rutaPlaceholder);
                using (var ms = new MemoryStream(bytes))
                {
                    imgCargada = Image.FromStream(ms);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine("[AgregarForm3] Placeholder Player.png: " + ex.Message);
        }
    }
    // ═══════════════════════════════════════════════════════════════════════

    f3.BotonAbrirCarpetaClick += (s, e) =>
    {
        try
        {
            string dir = Path.GetDirectoryName(f3.ArchivoPath);
            if (!Directory.Exists(dir)) dir = f3.CarpetaDestino;
            if (Directory.Exists(dir)) Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = $"\"{dir}\"", UseShellExecute = true });
        }
        catch { }
    };
    f3.BotonAbrirArchivoClick += (s, e) =>
    {
        try
        {
            if (File.Exists(f3.ArchivoPath)) Process.Start(new ProcessStartInfo { FileName = f3.ArchivoPath, UseShellExecute = true });
            else lblEstadoGlobal.Text = "  ❌ El archivo ya no existe.";
        }
        catch (Exception ex) { lblEstadoGlobal.Text = "  ❌ " + ex.Message; }
    };
    f3.BotonEliminarClick += (s, e) =>
    {
        _historial.Remove(f3);
        flowLista.Controls.Remove(f3);
        f3.Dispose();
        GuardarHistorialEnDisco();
        AjustarAnchoTarjetas();
    };
    f3.UrlDropped += (s, ev) => ProcesarUrlSoltada(ev.Url);

    _historial.Add(f3);
    flowLista.SuspendLayout();
    flowLista.Controls.Add(f3);
    flowLista.Controls.SetChildIndex(f3, 0);
    flowLista.ResumeLayout();
    AjustarAnchoTarjetas();

    if (imgCargada != null)
    {
        try
        {
            f3.PicMiniatura.Image = imgCargada;
            f3.PicMiniatura.SizeMode = PictureBoxSizeMode.Zoom;
            f3.PicMiniatura.Refresh();
        }
        catch { }
    }

    if (persistir) GuardarHistorialEnDisco();
}

        private class DescargaItem : IDisposable
        {
            public string Url { get; }
            public Form2 Card { get; }
            public bool EnPausa { get; set; }
            public bool Iniciada { get; private set; }
            public bool HayDescargaCompletaPendienteDeCaratula { get; private set; }
            public bool InstagramContado { get; set; }

            private Process _proceso;
            private CancellationTokenSource _cts;
            private readonly SemaphoreSlim _lockEjecucion = new SemaphoreSlim(1, 1);
            private double _totalMb = -1;
            private double _descargadoMb = 0;
            private double _ultimaVelocidad = 0;
            private int _segundosObservados = 0;
            private bool _canceladoPorUsuario = false;
            private DateTime _ultimaActividad = DateTime.UtcNow;
            private bool _enFaseMerging = false;
            private string _videoId = null;
            private string _titulo = null;
            private string _webpPath = null;
            private string _pngPath = null;
            private string _mp4PathFinal = null;
            private string _carpetaPngActual = null;
            private int _intentosDescarga = 0;

            private const int MAX_REINTENTOS_DESCARGA = 10;
            private const int TIMEOUT_INACTIVIDAD_DESCARGA_SEG = 90;
            private const int TIMEOUT_INACTIVIDAD_MERGING_SEG = 180;
            private const int TIMEOUT_DURO_DESCARGA_MIN = 20;
            private const int TIMEOUT_FFMPEG_SEG = 120;

            public DescargaItem(string url, Form2 card) { Url = url; Card = card; }

            private static string ObtenerArgsCookies(string carpetaHerr)
            {
                string cookiesPath = Path.Combine(carpetaHerr, "cookies.txt");
                if (File.Exists(cookiesPath)) return $"--cookies \"{cookiesPath}\" ";
                return "";
            }

            private string NombreBaseArchivo()
            {
                if ((EsUrlFacebook(Url) || EsUrlInstagram(Url) || EsUrlTwitch(Url)) && !string.IsNullOrEmpty(_videoId) && !_videoId.StartsWith("fb_"))
                    return _videoId;
                string t = _titulo;
                if (string.IsNullOrEmpty(t) || t == _videoId) return SanitizarNombre(_videoId ?? "video");
                return SanitizarNombre(t);
            }

            private static ProcessStartInfo CrearPsi(string exe, string args)
            {
                return new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
            }

            private static async Task<string> LeerSalidaAsync(ProcessStartInfo psi)
            {
                try
                {
                    using (var p = new Process { StartInfo = psi })
                    {
                        var sb = new StringBuilder();
                        p.OutputDataReceived += (s, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) sb.AppendLine(e.Data); };
                        p.Start();
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        await Task.Run(() => { try { p.WaitForExit(30000); } catch { } });
                        return sb.ToString();
                    }
                }
                catch (Exception ex) { Debug.WriteLine("[LeerSalidaAsync] " + ex.Message); return ""; }
            }
            private void LimpiarWebpInnecesarios()
            {
                try
                {
                    if (!string.IsNullOrEmpty(_webpPath))
                    {
                        try
                        {
                            if (File.Exists(_webpPath))
                                File.Delete(_webpPath);
                        }
                        catch { }
                        _webpPath = null;
                    }

                    string destinoActual = (Card?.TxtDestino?.Text ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(destinoActual))
                        destinoActual = Path.Combine(PathManager.CarpetaDescargas, "Descargas");

                    string[] candidatosCarpeta =
                    {
            _carpetaPngActual,
            Path.Combine(PathManager.CarpetaDescargas, "png"),
            Path.Combine(destinoActual, "png"),
            Path.Combine(PathManager.CarpetaHerramientas, "png")
        };

                    string idFiltro = !string.IsNullOrWhiteSpace(_videoId) ? _videoId : null;
                    string baseFiltro = !string.IsNullOrWhiteSpace(NombreBaseArchivo()) ? NombreBaseArchivo() : null;

                    foreach (string carpeta in candidatosCarpeta.Where(c => !string.IsNullOrWhiteSpace(c)).Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        if (!Directory.Exists(carpeta))
                            continue;

                        string[] archivosWebp = Directory.GetFiles(carpeta, "*.webp", SearchOption.TopDirectoryOnly);
                        foreach (string webp in archivosWebp)
                        {
                            try
                            {
                                string nombreSinExt = Path.GetFileNameWithoutExtension(webp);
                                bool coincideConEsteItem =
                                    (!string.IsNullOrEmpty(idFiltro) && nombreSinExt.IndexOf(idFiltro, StringComparison.OrdinalIgnoreCase) >= 0) ||
                                    (!string.IsNullOrEmpty(baseFiltro) && nombreSinExt.Equals(baseFiltro, StringComparison.OrdinalIgnoreCase));

                                string pngEquivalente = Path.ChangeExtension(webp, ".png");
                                bool tienePngListo = File.Exists(pngEquivalente) || (!string.IsNullOrEmpty(_pngPath) && File.Exists(_pngPath));

                                if (coincideConEsteItem || tienePngListo)
                                {
                                    if (File.Exists(webp))
                                        File.Delete(webp);
                                }
                            }
                            catch { }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[LimpiarWebpInnecesarios] " + ex.Message);
                }
            }
            private static void MatarArbolProceso(Process p)
            {
                if (p == null) return;
                try { if (p.HasExited) return; } catch { return; }
                int pid = -1;
                try { pid = p.Id; } catch { }
                if (pid > 0)
                {
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "taskkill.exe",
                            Arguments = $"/T /F /PID {pid}",
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true
                        };
                        using (var k = Process.Start(psi))
                        {
                            try { k.StandardOutput.ReadToEnd(); } catch { }
                            try { k.StandardError.ReadToEnd(); } catch { }
                            try { k.WaitForExit(5000); } catch { }
                        }
                    }
                    catch { }
                }
                try { p.Kill(); } catch { }
                try { p.WaitForExit(3000); } catch { }
            }

            public async Task CargarMetadatosAsync()
            {
                try
                {
                    string herr = PathManager.CarpetaHerramientas;
                    string ytDlp = Path.Combine(herr, "yt-dlp.exe");
                    if (!File.Exists(ytDlp)) { SetEstadoGlobal("❌ Falta yt-dlp.exe en " + herr); return; }
                    string destino = (Card.TxtDestino?.Text ?? "").Trim();
                    if (string.IsNullOrWhiteSpace(destino)) destino = Path.Combine(PathManager.CarpetaDescargas, "Descargas");
                    Directory.CreateDirectory(destino);
                    _carpetaPngActual = Path.Combine(PathManager.CarpetaDescargas, "png");
                    Directory.CreateDirectory(_carpetaPngActual);

                    bool esFacebook = EsUrlFacebook(Url);
                    bool esInstagram = EsUrlInstagram(Url);
                    bool esThreads = EsUrlThreads(Url);
                    bool esTwitch = EsUrlTwitch(Url);
                    bool necesitaCookies = esFacebook || esInstagram || esThreads || esTwitch;
                    string preArgs = necesitaCookies ? ObtenerArgsCookies(herr) + "--impersonate Chrome " : "";

                    if (string.IsNullOrEmpty(_videoId))
                    {
                        var psiId = CrearPsi(ytDlp, preArgs + $"--no-playlist --no-warnings --skip-download --print \"%(id)s\" \"{Url}\"");
                        string idRaw = await LeerSalidaAsync(psiId);
                        _videoId = (idRaw ?? "").Trim();
                        if (_videoId.Contains("\n")) _videoId = _videoId.Split('\n').Last(l => !string.IsNullOrWhiteSpace(l)).Trim();
                        if (string.IsNullOrWhiteSpace(_videoId) || _videoId.StartsWith("ERROR"))
                            _videoId = "vid_" + Math.Abs(Url.GetHashCode()).ToString("X8");
                    }

                    if (string.IsNullOrEmpty(_titulo) || _titulo == _videoId)
                    {
                        var psiTitulo = CrearPsi(ytDlp, preArgs + $"--no-playlist --no-warnings --skip-download --print \"%(title)s\" \"{Url}\"");
                        string tituloRaw = await LeerSalidaAsync(psiTitulo);
                        _titulo = (tituloRaw ?? "").Trim();
                        if (_titulo.Contains("\n")) _titulo = _titulo.Split('\n').Last(l => !string.IsNullOrWhiteSpace(l)).Trim();
                        bool tituloValido = !string.IsNullOrWhiteSpace(_titulo) && !_titulo.StartsWith("ERROR") && _titulo != _videoId;
                        if (!tituloValido)
                        {
                            _titulo = null;
                            SetEstadoGlobal("⚠ No se pudo leer el título. yt-dlp usará %(title)s al descargar.");
                        }
                        else
                        {
                            if (Card.LblTitulo != null && !Card.LblTitulo.IsDisposed)
                            {
                                void SetTitulo() { if (!Card.LblTitulo.IsDisposed) Card.LblTitulo.Text = _titulo; }
                                if (Card.LblTitulo.InvokeRequired) Card.LblTitulo.BeginInvoke((Action)SetTitulo);
                                else SetTitulo();
                            }
                        }
                    }

                    if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                    {
                        string idSeguro = SanitizarNombre(_videoId ?? Guid.NewGuid().ToString("N"));
                        string prefijoThumb = "thumb_" + idSeguro + "_" + Guid.NewGuid().ToString("N");
                        string plantillaThumb = Path.Combine(_carpetaPngActual, prefijoThumb + ".%(ext)s");
                        var psiThumb = CrearPsi(ytDlp, preArgs + "--no-playlist --no-warnings --skip-download --write-thumbnail " +
                                                (necesitaCookies ? "" : "--convert-thumbnails webp ") +
                                                $"-o \"{plantillaThumb}\" \"{Url}\"");
                        await EjecutarSinSalidaAsync(psiThumb);
                        string[] candidatos = Directory.GetFiles(_carpetaPngActual, prefijoThumb + ".*", SearchOption.TopDirectoryOnly);
                        if (candidatos.Length > 0)
                        {
                            _webpPath = candidatos.OrderByDescending(f => File.GetLastWriteTimeUtc(f)).First();
                            try
                            {
                                string pngGenerado = ImageLoader.PrepararMiniatura(_webpPath, _carpetaPngActual, prefijoThumb + "_converted");
                                _pngPath = GuardarPngUnicoPorContenido(pngGenerado, _carpetaPngActual);
                            }
                            catch (Exception ex) { Debug.WriteLine("[Metadatos] PrepararMiniatura EX: " + ex); }
                        }
                        if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                        {
                            SetEstadoGlobal("⚠ Sin miniatura. Intentando extraer un frame del MP4 propio…");
                            _pngPath = ExtraerFrameComoCaratula(herr, destino, NombreBaseArchivo(), usarSubcarpeta: Card.ChkSub != null && Card.ChkSub.Checked);
                        }
                        if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                        {
                            SetEstadoGlobal("❌ Sin miniatura ni frame disponible.");
                            return;
                        }
                        try { Card.BeginInvoke(new Action(() => { if (!Card.IsDisposed) Card.PngPathActual = _pngPath; })); } catch { }
                    }

                    PintarMiniatura();
                    SetEstadoGlobal("🖼 Miniatura lista: " + _pngPath);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[Metadatos] EX: " + ex);
                    SetEstadoGlobal("❌ Metadatos: " + ex.Message);
                }
            }

            private string ExtraerFrameComoCaratula(string herr, string destino, string nombreBase, bool usarSubcarpeta)
            {
                try
                {
                    string ffmpeg = Path.Combine(herr, "ffmpeg.exe");
                    if (!File.Exists(ffmpeg)) return null;
                    string videoPath = !string.IsNullOrWhiteSpace(_mp4PathFinal) && File.Exists(_mp4PathFinal) ? _mp4PathFinal : null;
                    if (videoPath == null)
                    {
                        string carpetaSub = _videoId ?? nombreBase;
                        string baseDir = usarSubcarpeta ? Path.Combine(destino, carpetaSub) : destino;
                        foreach (var ext in new[] { ".mp4", ".mkv", ".webm", ".mov" })
                        {
                            string candidato = Path.Combine(baseDir, nombreBase + ext);
                            if (File.Exists(candidato)) { videoPath = candidato; break; }
                            if (!usarSubcarpeta && !string.IsNullOrWhiteSpace(_videoId))
                            {
                                var porId = Directory.GetFiles(baseDir, "* [" + _videoId + "]" + ext, SearchOption.TopDirectoryOnly);
                                if (porId.Length == 1) { videoPath = porId[0]; break; }
                            }
                        }
                        if (videoPath == null && usarSubcarpeta && Directory.Exists(baseDir))
                        {
                            var extensiones = new[] { ".mp4", ".mkv", ".webm", ".mov" };
                            var unicos = extensiones.SelectMany(ext => Directory.GetFiles(baseDir, "*" + ext, SearchOption.TopDirectoryOnly)).ToArray();
                            if (unicos.Length == 1) videoPath = unicos[0];
                        }
                    }
                    if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath)) return null;
                    string pngTemporal = Path.Combine(_carpetaPngActual, "frame_" + Guid.NewGuid().ToString("N") + ".png");
                    string args = $"-y -hide_banner -loglevel error -ss 3 -i \"{videoPath}\" -frames:v 1 -q:v 2 \"{pngTemporal}\"";
                    var psi = new ProcessStartInfo { FileName = ffmpeg, Arguments = args, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    using (var p = Process.Start(psi))
                    {
                        string stdout = p.StandardOutput.ReadToEnd();
                        string stderr = p.StandardError.ReadToEnd();
                        if (!p.WaitForExit(30000) || p.ExitCode != 0)
                        {
                            Debug.WriteLine("[FrameFallback] FFmpeg: " + stderr);
                            try { p.Kill(); } catch { }
                            try { if (File.Exists(pngTemporal)) File.Delete(pngTemporal); } catch { }
                            return null;
                        }
                    }
                    if (!File.Exists(pngTemporal) || new FileInfo(pngTemporal).Length == 0) return null;
                    string pngFinal = GuardarPngUnicoPorContenido(pngTemporal, _carpetaPngActual);
                    Debug.WriteLine("[FrameFallback] Frame extraído: " + pngFinal);
                    return pngFinal;
                }
                catch (Exception ex) { Debug.WriteLine("[FrameFallback] EX: " + ex); return null; }
            }

            private async Task EjecutarSinSalidaAsync(ProcessStartInfo psi)
            {
                try
                {
                    using (var p = Process.Start(psi))
                    {
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        await Task.Run(() => { try { p.WaitForExit(60000); } catch { } });
                    }
                }
                catch (Exception ex) { Debug.WriteLine("[EjecutarSinSalida] " + ex.Message); }
            }

            private void PintarMiniatura()
            {
                if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath)) return;
                if (Card.PicMiniatura == null || Card.PicMiniatura.IsDisposed) return;
                Image img;
                try
                {
                    byte[] bytes = File.ReadAllBytes(_pngPath);
                    using (var ms = new MemoryStream(bytes)) img = Image.FromStream(ms);
                }
                catch (Exception ex) { Debug.WriteLine("[PintarMiniatura] EX: " + ex); return; }
                void Pintar()
                {
                    if (Card.PicMiniatura.IsDisposed) { img.Dispose(); return; }
                    Card.PicMiniatura.Image?.Dispose();
                    Card.PicMiniatura.Image = img;
                    Card.PicMiniatura.SizeMode = PictureBoxSizeMode.Zoom;
                    Card.PicMiniatura.Refresh();
                }
                if (Card.PicMiniatura.InvokeRequired) Card.PicMiniatura.BeginInvoke((Action)Pintar);
                else Pintar();
            }

            private static async Task<bool> EsperarArchivoLibreAsync(string ruta, int intentos = 20, int msEntreIntentos = 400)
            {
                if (string.IsNullOrEmpty(ruta)) return false;
                for (int i = 0; i < intentos; i++)
                {
                    try
                    {
                        if (!File.Exists(ruta)) { await Task.Delay(msEntreIntentos); continue; }
                        using (var fs = new FileStream(ruta, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) return true;
                    }
                    catch { await Task.Delay(msEntreIntentos); }
                }
                return false;
            }

            public async Task<bool> IniciarAsync(string destino, bool usarSubcarpeta)
            {
                if (!await _lockEjecucion.WaitAsync(0))
                {
                    Debug.WriteLine("[IniciarAsync] Ya hay una ejecución en curso.");
                    return false;
                }
                try { return await IniciarInternoAsync(destino, usarSubcarpeta); }
                finally { try { _lockEjecucion.Release(); } catch { } }
            }

            private async Task<bool> IniciarInternoAsync(string destino, bool usarSubcarpeta)
            {
                Iniciada = true;
                _canceladoPorUsuario = false;
                _cts = new CancellationTokenSource();
                EnPausa = false;
                _mp4PathFinal = null;
                _enFaseMerging = false;
                _ultimaActividad = DateTime.UtcNow;
                _descargadoMb = 0.01;
                _totalMb = -1;
                _ultimaVelocidad = 0;

                ActualizarUISincrono(() =>
                {
                    if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = "0.01 MB / -- MB"; Card.LblMb.Refresh(); }
                    if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed) { Card.LblPorcentaje.Text = "0.0%"; Card.LblPorcentaje.Refresh(); }
                    if (Card.LblVel != null && !Card.LblVel.IsDisposed) { Card.LblVel.Text = "-- /s"; Card.LblVel.Refresh(); }
                    if (Card.LblEta != null && !Card.LblEta.IsDisposed) { Card.LblEta.Text = "Restante -- min"; Card.LblEta.Refresh(); }
                    if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = 0; Card.ProgressBar.State = ProgressState.Normal; Card.ProgressBar.Refresh(); }
                });

                string herr = PathManager.CarpetaHerramientas;
                string ytDlp = Path.Combine(herr, "yt-dlp.exe");
                string ffmpeg = Path.Combine(herr, "ffmpeg.exe");
                string deno = Path.Combine(herr, "deno.exe");
                if (!File.Exists(ytDlp)) { SetEstadoGlobal("❌ Falta yt-dlp.exe"); Iniciada = false; return false; }

                if (string.IsNullOrEmpty(_videoId) || string.IsNullOrEmpty(_titulo) || _titulo == _videoId || string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                {
                    SetEstadoGlobal("⏳ Preparando metadatos y miniatura…");
                    await CargarMetadatosAsync();
                }
                if (string.IsNullOrEmpty(_titulo) || _titulo == _videoId)
                {
                    SetEstadoGlobal("⏳ Esperando título real de YouTube…");
                    for (int i = 0; i < 30; i++)
                    {
                        await Task.Delay(500);
                        if (!string.IsNullOrEmpty(_titulo) && _titulo != _videoId) break;
                    }
                }
                if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                {
                    SetEstadoGlobal("⏳ Reintentando miniatura…");
                    await Task.Delay(1500);
                    await CargarMetadatosAsync();
                }
                if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                {
                    SetEstadoGlobal("❌ Sin miniatura tras reintento. Se descarga igual (sin carátula).");
                    HayDescargaCompletaPendienteDeCaratula = false;
                }

                bool esFacebook = EsUrlFacebook(Url);
                bool esInstagram = EsUrlInstagram(Url);
                bool esThreads = EsUrlThreads(Url);
                bool esTwitch = EsUrlTwitch(Url);
                bool necesitaCookies = esFacebook || esInstagram || esThreads || esTwitch;
                string nombreBase = NombreBaseArchivo();

                string plantilla = usarSubcarpeta
                    ? Path.Combine(destino, "%(id)s", "%(title)s.%(ext)s")
                    : Path.Combine(destino, "%(title)s [%(id)s].%(ext)s");

                try
                {
                    var form = Card?.FindForm() as Form1;
                    if (form != null && !form.IsDisposed)
                        form.BeginInvoke(new Action(() => form.RegistrarParcial(this.Url, nombreBase)));
                }
                catch { }

                var args = new StringBuilder();
                args.Append("--newline --no-playlist --windows-filenames ");
                args.Append("--merge-output-format mp4 ");
                args.Append("--file-access-retries 8 ");
                args.Append("--retries 10 --fragment-retries 10 ");
                args.Append("-i ");
                if (EsUrlYouTubeValida(Url))
                {
                    args.Append("-S \"res:1080,vcodec:h264,acodec:m4a,lang:es\" ");
                    args.Append("-f \"bv*[height<=1080][vcodec^=avc1]+ba[language^=es]/");
                    args.Append("bv*[height<=1080][vcodec^=avc1]+ba[ext=m4a]/");
                    args.Append("bv*[height<=1080]+ba[language^=es]/");
                    args.Append("bv*[height<=1080]+ba[ext=m4a]/");
                    args.Append("bv*+ba/b\" ");
                }
                else if (EsUrlFacebook(Url))
                {
                    args.Append("-S \"vcodec:h264,acodec:m4a,lang:es\" ");
                    args.Append("-f \"bv*+ba[language^=es]/bv*+ba/b\" ");
                }
                else
                {
                    args.Append("-f \"bv*+ba[language^=es]/bv*+ba/b\" ");
                }
                args.Append("--progress ");
                args.Append("--progress-template \"%(progress._percent_str)s|%(progress._total_bytes_str)s|%(progress._speed_str)s|%(progress._eta_str)s\" ");
                if (necesitaCookies)
                {
                    args.Append(ObtenerArgsCookies(herr));
                    args.Append("--impersonate Chrome ");
                }
                if (EsUrlYouTubeValida(Url))
                {
                    if (File.Exists(deno))
                    {
                        args.Append($"--js-runtimes \"deno:{deno}\" ");
                        args.Append("--remote-components ejs:github ");
                        args.Append("--no-check-certificates ");
                        args.Append("--no-warnings ");
                        Debug.WriteLine("[YouTube] Usando Deno: " + deno);
                    }
                    else
                    {
                        Debug.WriteLine("[YouTube] deno.exe no existe en " + deno);
                        SetEstadoGlobal("⚠ YouTube requiere Deno. Copia deno.exe junto al ejecutable.");
                    }
                    string cookiesFile = Path.Combine(herr, "cookies.txt");
                    if (File.Exists(cookiesFile)) args.Append($"--cookies \"{cookiesFile}\" ");
                }
                if (File.Exists(ffmpeg)) args.Append("--ffmpeg-location \"").Append(ffmpeg).Append("\" ");
                args.Append("-o \"").Append(plantilla).Append("\" ");
                args.Append("--print after_move:filepath ");
                args.Append("\"").Append(Url).Append("\"");

                Debug.WriteLine("[IniciarAsync] Argumentos: " + args.ToString());
                var psi = new ProcessStartInfo
                {
                    FileName = ytDlp,
                    Arguments = args.ToString(),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                _intentosDescarga = 0;
                bool ok = false;
                LimpiarWebpInnecesarios();
                while (!ok && !EnPausa && !_canceladoPorUsuario && _intentosDescarga < MAX_REINTENTOS_DESCARGA)
                {
                    _intentosDescarga++;
                    if (_intentosDescarga > 1)
                    {
                        int esperaMs = Math.Min(60000, 2000 * _intentosDescarga);
                        SetEstadoGlobal($"🔁 Reintento {_intentosDescarga}/{MAX_REINTENTOS_DESCARGA} en {esperaMs / 1000}s…");
                        ActualizarUISincrono(() =>
                        {
                            if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed)
                            {
                                Card.ProgressBar.State = ProgressState.Normal;
                                Card.ProgressBar.Text = $"REINTENTO {_intentosDescarga}/{MAX_REINTENTOS_DESCARGA}";
                                Card.ProgressBar.Refresh();
                            }
                        });
                        for (int i = 0; i < esperaMs / 100 && !EnPausa && !_canceladoPorUsuario; i++)
                            await Task.Delay(100);
                        if (EnPausa || _canceladoPorUsuario) break;
                    }

                    _ultimaActividad = DateTime.UtcNow;
                    _enFaseMerging = false;
                    var completado = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                    var ctsWatchdog = new CancellationTokenSource();

                    try
                    {
                        _proceso = new Process { StartInfo = psi, EnableRaisingEvents = true };
                        _proceso.OutputDataReceived += (s, e) => { if (e.Data != null) ProcesarLinea(e.Data); };
                        _proceso.ErrorDataReceived += (s, e) => { if (e.Data != null) ProcesarLinea(e.Data); };
                        _proceso.Exited += (s, e) =>
                        {
                            try { completado.TrySetResult(_proceso != null && _proceso.ExitCode == 0); }
                            catch { completado.TrySetResult(false); }
                        };
                        _proceso.Start();
                        _proceso.BeginOutputReadLine();
                        _proceso.BeginErrorReadLine();

                        _ = Task.Run(async () =>
                        {
                            try
                            {
                                while (!ctsWatchdog.IsCancellationRequested && !completado.Task.IsCompleted)
                                {
                                    await Task.Delay(5000, ctsWatchdog.Token);
                                    if (completado.Task.IsCompleted) break;
                                    int limite = _enFaseMerging ? TIMEOUT_INACTIVIDAD_MERGING_SEG : TIMEOUT_INACTIVIDAD_DESCARGA_SEG;
                                    double inactivo = (DateTime.UtcNow - _ultimaActividad).TotalSeconds;
                                    if (inactivo > limite)
                                    {
                                        Debug.WriteLine($"[Watchdog] Inactividad {inactivo:F0}s > {limite}s. Matando árbol de procesos.");
                                        MatarArbolProceso(_proceso);
                                        try { completado.TrySetResult(false); } catch { }
                                        break;
                                    }
                                }
                            }
                            catch (OperationCanceledException) { }
                            catch (Exception ex) { Debug.WriteLine("[Watchdog] " + ex.Message); }
                        }, ctsWatchdog.Token);

                        var timeoutTask = Task.Delay(TimeSpan.FromMinutes(TIMEOUT_DURO_DESCARGA_MIN), ctsWatchdog.Token);
                        var completedTask = await Task.WhenAny(completado.Task, timeoutTask);
                        if (completedTask == timeoutTask && !completado.Task.IsCompleted)
                        {
                            Debug.WriteLine("[IniciarAsync] Timeout duro alcanzado. Matando proceso.");
                            MatarArbolProceso(_proceso);
                            ok = false;
                        }
                        else
                        {
                            ok = await completado.Task;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("[IniciarAsync intento " + _intentosDescarga + "] " + ex.Message);
                        ok = false;
                    }
                    finally
                    {
                        try { ctsWatchdog.Cancel(); } catch { }
                        try { ctsWatchdog.Dispose(); } catch { }
                        try { MatarArbolProceso(_proceso); } catch { }
                        try { _proceso?.Dispose(); } catch { }
                        _proceso = null;
                    }

                    if (ok) break;
                    if (EnPausa || _canceladoPorUsuario) break;
                }

                if (ok)
                {
                    ActualizarUISincrono(() =>
                    {
                        if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = 100; Card.ProgressBar.State = ProgressState.Covering; Card.ProgressBar.Text = "CONVERTIENDO 0%"; Card.ProgressBar.Refresh(); }
                        if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = "Convirtiendo..."; Card.LblMb.Refresh(); }
                        if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed) { Card.LblPorcentaje.Text = "0.0%"; Card.LblPorcentaje.Refresh(); }
                        if (Card.LblVel != null && !Card.LblVel.IsDisposed) { Card.LblVel.Text = "⏳"; Card.LblVel.Refresh(); }
                        if (Card.LblEta != null && !Card.LblEta.IsDisposed) { Card.LblEta.Text = "Convirtiendo"; Card.LblEta.Refresh(); }
                    });

                    LocalizarMp4Final(destino, nombreBase, usarSubcarpeta);
                    if (!string.IsNullOrEmpty(_mp4PathFinal))
                    {
                        SetEstadoGlobal("⏳ Esperando cierre del archivo…");
                        await EsperarArchivoLibreAsync(_mp4PathFinal, 20, 400);
                    }
                    if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath))
                        await CargarMetadatosAsync();

                    var ctsConv = new CancellationTokenSource();
                    _ = Task.Run(async () =>
                    {
                        for (int p = 30; p <= 95 && !ctsConv.IsCancellationRequested; p += 5)
                        {
                            int pLocal = p;
                            ActualizarUISincrono(() =>
                            {
                                if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = pLocal; Card.ProgressBar.Text = $"CONVERTIENDO {pLocal}%"; Card.ProgressBar.Refresh(); }
                                if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed) { Card.LblPorcentaje.Text = pLocal.ToString("0.0") + "%"; Card.LblPorcentaje.Refresh(); }
                            });
                            try { await Task.Delay(200); } catch { break; }
                        }
                    }, ctsConv.Token);

                    string pngParaHistorial = _pngPath;
                    bool hayMiniatura = !string.IsNullOrEmpty(_pngPath) && File.Exists(_pngPath);
                    bool incrustado = false;
                    for (int intento = 1; intento <= 3 && !incrustado; intento++)
                    {
                        incrustado = IntentarIncrustarCaratula(ffmpeg, destino, usarSubcarpeta, nombreBase);
                        if (!incrustado) await Task.Delay(800);
                    }
                    ctsConv.Cancel();

                    if (incrustado)
                    {
                        HayDescargaCompletaPendienteDeCaratula = false;
                        SetEstadoGlobal("✅ Descarga + carátula incrustada.");
                        ActualizarUISincrono(() =>
                        {
                            if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = 100; Card.ProgressBar.Text = ""; Card.ProgressBar.State = ProgressState.Normal; Card.ProgressBar.Refresh(); }
                            if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = "Completado"; Card.LblMb.Refresh(); }
                            if (Card.LblVel != null && !Card.LblVel.IsDisposed) { Card.LblVel.Text = "✅"; Card.LblVel.Refresh(); }
                            if (Card.LblEta != null && !Card.LblEta.IsDisposed) { Card.LblEta.Text = "Restante 0 min"; Card.LblEta.Refresh(); }
                            if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed) { Card.LblPorcentaje.Text = "100.0%"; Card.LblPorcentaje.Refresh(); }
                        });
                        try
                        {
                            var form = Card?.FindForm() as Form1;
                            if (form != null && !form.IsDisposed)
                            {
                                string mp4 = _mp4PathFinal;
                                string png = pngParaHistorial;
                                form.BeginInvoke(new Action(() =>
                                {
                                    form.OlvidarParcial(this.Url);
                                    form.MoverAHistorial(this, mp4, png);
                                }));
                            }
                        }
                        catch { }
                        try { if (!string.IsNullOrEmpty(_webpPath) && File.Exists(_webpPath)) File.Delete(_webpPath); } catch { }
                        if (!EnPausa && !_canceladoPorUsuario) Iniciada = false;
                        return true;
                    }
                    else
                    {
                        HayDescargaCompletaPendienteDeCaratula = true;
                        SetEstadoGlobal("⚠ Descarga OK, carátula NO incrustada. Pulsa Reintentar.");
                        ActualizarUISincrono(() =>
                        {
                            if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = 100; Card.ProgressBar.State = ProgressState.Covering; Card.ProgressBar.Text = hayMiniatura ? "REINTENTAR CARÁTULA" : "SIN MINIATURA"; Card.ProgressBar.Refresh(); }
                            if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = "Completado"; Card.LblMb.Refresh(); }
                            if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed) { Card.LblPorcentaje.Text = "100.0%"; Card.LblPorcentaje.Refresh(); }
                        });
                        if (!EnPausa && !_canceladoPorUsuario) Iniciada = false;
                        return false;
                    }
                }
                else if (!EnPausa && !_canceladoPorUsuario)
                {
                    SetEstadoGlobal($"❌ Descarga falló tras {_intentosDescarga} intento(s).");
                    ActualizarUISincrono(() =>
                    {
                        if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.State = ProgressState.Merging; Card.ProgressBar.Text = "FALLÓ"; Card.ProgressBar.Refresh(); }
                    });
                }

                if (!EnPausa && !_canceladoPorUsuario) Iniciada = false;
                return false;
            }

            private void LocalizarMp4Final(string destino, string nombreBase, bool usarSubcarpeta)
            {
                if (!string.IsNullOrEmpty(_mp4PathFinal) && File.Exists(_mp4PathFinal)) return;
                string carpetaSub = _videoId ?? nombreBase;
                string baseDir = usarSubcarpeta ? Path.Combine(destino, carpetaSub) : destino;
                if (!Directory.Exists(baseDir)) return;
                string[] exts = { ".mp4", ".mkv", ".webm", ".mov" };
                foreach (var ext in exts)
                {
                    string candidato = Path.Combine(baseDir, nombreBase + ext);
                    if (File.Exists(candidato)) { _mp4PathFinal = candidato; return; }
                }
                if (!usarSubcarpeta && !string.IsNullOrWhiteSpace(_videoId))
                {
                    foreach (var ext in exts)
                    {
                        string[] candidatos = Directory.GetFiles(baseDir, "* [" + _videoId + "]" + ext, SearchOption.TopDirectoryOnly);
                        if (candidatos.Length == 1) { _mp4PathFinal = candidatos[0]; return; }
                    }
                }
                if (usarSubcarpeta)
                {
                    var archivos = exts.SelectMany(ext => Directory.GetFiles(baseDir, "*" + ext, SearchOption.TopDirectoryOnly)).ToArray();
                    if (archivos.Length == 1) _mp4PathFinal = archivos[0];
                }
            }

            private bool IntentarIncrustarCaratula(string ffmpeg, string destino, bool usarSubcarpeta, string nombreBase)
            {
                try
                {
                    LimpiarWebpInnecesarios();
                    LocalizarMp4Final(destino, nombreBase, usarSubcarpeta);
                    if (string.IsNullOrEmpty(_mp4PathFinal) || !File.Exists(_mp4PathFinal)) { SetEstadoGlobal("⚠ No se localizó el mp4."); return false; }
                    if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath)) { SetEstadoGlobal("⚠ Sin miniatura, se omite incrustación."); return false; }
                    if (!File.Exists(ffmpeg)) { SetEstadoGlobal("⚠ Falta ffmpeg.exe."); return false; }
                    if (!EsperarArchivoLibreAsync(_mp4PathFinal, 15, 400).GetAwaiter().GetResult()) { SetEstadoGlobal("⚠ El mp4 sigue bloqueado por el sistema."); return false; }

                    string jpgTemp = Path.ChangeExtension(_pngPath, ".cover.jpg");
                    try
                    {
                        string convArgs = $"-y -hide_banner -loglevel error -i \"{_pngPath}\" " +
                                          $"-vf \"scale=trunc(iw/2)*2:trunc(ih/2)*2\" -q:v 2 \"{jpgTemp}\"";
                        bool convOk = EjecutarFfmpegSync(ffmpeg, convArgs);
                        if (!convOk || !File.Exists(jpgTemp) || new FileInfo(jpgTemp).Length == 0)
                        {
                            SetEstadoGlobal("❌ No se pudo convertir PNG a JPG.");
                            return false;
                        }
                        return IncrustarJpgComoCaratula(_mp4PathFinal, jpgTemp, ffmpeg);
                    }
                    finally { try { if (File.Exists(jpgTemp)) File.Delete(jpgTemp); } catch { } }
                }
                catch (Exception ex) { SetEstadoGlobal("❌ Incrustar: " + ex.Message); return false; }
            }

            private static bool IncrustarJpgComoCaratula(string mp4Path, string jpgPath, string ffmpegPath)
            {
                try
                {
                    if (!File.Exists(mp4Path) || !File.Exists(jpgPath)) return false;
                    string tempOut = mp4Path + ".cover.tmp.mp4";
                    string backup = mp4Path + ".bak";
                    try { if (File.Exists(tempOut)) File.Delete(tempOut); } catch { }
                    try { if (File.Exists(backup)) File.Delete(backup); } catch { }

                    string args = $"-y -hide_banner -loglevel error " +
                                  $"-i \"{mp4Path}\" -i \"{jpgPath}\" " +
                                  $"-map 0 -map -0:v:disp:attached_pic -map 1:v:0 " +
                                  $"-c copy -c:v:1 mjpeg " +
                                  $"-disposition:v:1 attached_pic " +
                                  $"-metadata:s:v:1 title=\"Cover\" " +
                                  $"\"{tempOut}\"";
                    bool ok = EjecutarFfmpegSync(ffmpegPath, args);
                    if (!ok || !File.Exists(tempOut) || new FileInfo(tempOut).Length == 0)
                    {
                        try { File.Delete(tempOut); } catch { }
                        return false;
                    }
                    try { File.Move(mp4Path, backup); } catch { try { File.Delete(tempOut); } catch { } return false; }
                    try { File.Move(tempOut, mp4Path); try { File.Delete(backup); } catch { } return true; }
                    catch { try { File.Move(backup, mp4Path); } catch { } try { File.Delete(tempOut); } catch { } return false; }
                }
                catch { return false; }
            }

            private static bool EjecutarFfmpegSync(string ffmpegPath, string args)
            {
                try
                {
                    var psi = new ProcessStartInfo { FileName = ffmpegPath, Arguments = args, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    using (var p = Process.Start(psi))
                    {
                        var tOut = Task.Run(() => { try { return p.StandardOutput.ReadToEnd(); } catch { return ""; } });
                        var tErr = Task.Run(() => { try { return p.StandardError.ReadToEnd(); } catch { return ""; } });
                        bool exited = p.WaitForExit(TIMEOUT_FFMPEG_SEG * 1000);
                        if (!exited)
                        {
                            try
                            {
                                int pid = p.Id;
                                var killPsi = new ProcessStartInfo { FileName = "taskkill.exe", Arguments = $"/T /F /PID {pid}", UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                                using (var k = Process.Start(killPsi))
                                {
                                    try { k.StandardOutput.ReadToEnd(); } catch { }
                                    try { k.StandardError.ReadToEnd(); } catch { }
                                    try { k.WaitForExit(5000); } catch { }
                                }
                            }
                            catch { try { p.Kill(); } catch { } }
                            Debug.WriteLine("[FFMPEG TIMEOUT] " + TIMEOUT_FFMPEG_SEG + "s excedidos. Proceso terminado.");
                            try { Task.WaitAll(new[] { tOut, tErr }, 2000); } catch { }
                            return false;
                        }
                        try { Task.WaitAll(new[] { tOut, tErr }, 3000); } catch { }
                        string stderr = "";
                        try { stderr = tErr.Result ?? ""; } catch { }
                        if (p.ExitCode != 0) Debug.WriteLine("[FFMPEG ERROR] " + stderr.Trim());
                        return p.ExitCode == 0;
                    }
                }
                catch (Exception ex) { Debug.WriteLine("[FFMPEG EXCEPTION] " + ex.Message); return false; }
            }

            public async Task PausarAsync()
            {
                try { _canceladoPorUsuario = false; } catch { }
                await Task.Run(() =>
                {
                    try { MatarArbolProceso(_proceso); }
                    catch (Exception ex) { Debug.WriteLine("[Pausar] " + ex.Message); }
                });
                Iniciada = false;
                SetEstadoGlobal("⏸ Descarga pausada (se reanudará con .part).");
            }

            public async Task ReanudarAsync(string destino, bool usarSubcarpeta)
            {
                if (_canceladoPorUsuario) return;
                EnPausa = false;
                await Task.Delay(450);
                if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath)) await CargarMetadatosAsync();
                await IniciarAsync(destino, usarSubcarpeta);
            }

            public async Task<bool> ReintentarIncrustacionAsync(string destino)
            {
                LimpiarWebpInnecesarios();
                string ffmpeg = Path.Combine(PathManager.CarpetaHerramientas, "ffmpeg.exe");
                if (string.IsNullOrEmpty(_pngPath) || !File.Exists(_pngPath) || string.IsNullOrEmpty(_videoId) || string.IsNullOrEmpty(_titulo) || _titulo == _videoId)
                    await CargarMetadatosAsync();
                bool usarSub = Card.ChkSub != null && Card.ChkSub.Checked;
                string nombreBase = NombreBaseArchivo();
                ActualizarUISincrono(() =>
                {
                    if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.State = ProgressState.Covering; Card.ProgressBar.Refresh(); }
                });
                LocalizarMp4Final(destino, nombreBase, usarSub);
                if (!string.IsNullOrEmpty(_mp4PathFinal)) await EsperarArchivoLibreAsync(_mp4PathFinal, 20, 400);
                string pngParaHistorial = _pngPath;
                bool ok = false;
                for (int intento = 1; intento <= 3 && !ok; intento++)
                {
                    ok = IntentarIncrustarCaratula(ffmpeg, destino, usarSub, nombreBase);
                    if (!ok) await Task.Delay(800);
                }
                if (ok)
                {
                    HayDescargaCompletaPendienteDeCaratula = false;
                    SetEstadoGlobal("✅ Carátula incrustada.");
                    ActualizarUISincrono(() =>
                    {
                        if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.Value = 100; Card.ProgressBar.Text = ""; Card.ProgressBar.State = ProgressState.Normal; Card.ProgressBar.Refresh(); }
                    });
                    try
                    {
                        var form = Card?.FindForm() as Form1;
                        if (form != null && !form.IsDisposed)
                        {
                            string mp4 = _mp4PathFinal;
                            string png = pngParaHistorial;
                            form.BeginInvoke(new Action(() =>
                            {
                                form.OlvidarParcial(this.Url);
                                form.MoverAHistorial(this, mp4, png);
                            }));
                        }
                    }
                    catch { }
                    try { if (!string.IsNullOrEmpty(_webpPath) && File.Exists(_webpPath)) File.Delete(_webpPath); } catch { }
                }
                else
                {
                    ActualizarUISincrono(() =>
                    {
                        if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.State = ProgressState.Covering; Card.ProgressBar.Text = "REINTENTAR CARÁTULA"; Card.ProgressBar.Refresh(); }
                    });
                }
                return ok;
            }

            private static string FormatearRestante(string etaTemplate)
            {
                if (string.IsNullOrWhiteSpace(etaTemplate) || etaTemplate == "N/A" || etaTemplate == "--:--") return "Restante -- min";
                var partes = etaTemplate.Trim().Split(':');
                int segundos;
                try
                {
                    if (partes.Length == 2) segundos = int.Parse(partes[0]) * 60 + int.Parse(partes[1]);
                    else if (partes.Length == 3) segundos = int.Parse(partes[0]) * 3600 + int.Parse(partes[1]) * 60 + int.Parse(partes[2]);
                    else return "Restante -- min";
                }
                catch { return "Restante -- min"; }
                if (segundos < 30) return "Restante < 1 min";
                int minutos = (int)Math.Ceiling(segundos / 60.0);
                return $"Restante ~{minutos} min";
            }

            private void ProcesarLinea(string linea)
            {
                if (string.IsNullOrEmpty(linea)) return;
                if (Card == null || Card.IsDisposed) return;
                _ultimaActividad = DateTime.UtcNow;
                try
                {
                    string ltrim = linea.Trim();
                    if (ltrim.Length > 0 && (ltrim.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
                                              ltrim.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ||
                                              ltrim.EndsWith(".webm", StringComparison.OrdinalIgnoreCase) ||
                                              ltrim.EndsWith(".mov", StringComparison.OrdinalIgnoreCase)))
                    {
                        string candidato = ltrim.Trim('"', '\'', ' ');
                        if (candidato.Length > 2 && (candidato[1] == ':' || candidato.StartsWith("\\\\")))
                        {
                            try
                            {
                                if (File.Exists(candidato))
                                {
                                    _mp4PathFinal = candidato;
                                    try { _titulo = Path.GetFileNameWithoutExtension(_mp4PathFinal); } catch { }
                                }
                            }
                            catch { }
                        }
                    }

                    var mMerge = Regex.Match(linea, @"Merging formats into ""([^""]+)""");
                    if (mMerge.Success)
                    {
                        _enFaseMerging = true;
                        _ultimaActividad = DateTime.UtcNow;
                        string cand = mMerge.Groups[1].Value.Trim();
                        if (cand.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
                            cand.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ||
                            cand.EndsWith(".webm", StringComparison.OrdinalIgnoreCase))
                        {
                            _mp4PathFinal = cand;
                            try { _titulo = Path.GetFileNameWithoutExtension(_mp4PathFinal); } catch { }
                        }
                        ActualizarUISincrono(() =>
                        {
                            if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed) { Card.ProgressBar.State = ProgressState.Merging; Card.ProgressBar.Refresh(); }
                        });
                    }

                    int sep = linea.IndexOf('|');
                    if (sep > 0)
                    {
                        string[] partes = linea.Split('|');
                        if (partes.Length >= 4)
                        {
                            string pctStr = partes[0].Trim();
                            string totalStr = partes[1].Trim();
                            string speedStr = partes[2].Trim();
                            string etaTemplate = partes[3].Trim();
                            string pctLimpio = pctStr.Replace("%", "").Trim();
                            double pct = -1;
                            double.TryParse(pctLimpio, NumberStyles.Any, CultureInfo.InvariantCulture, out pct);
                            double totalMb = -1;
                            var mT = Regex.Match(totalStr, @"([\d\.]+)\s*([KMGT]i?B)", RegexOptions.IgnoreCase);
                            if (mT.Success)
                            {
                                double v = double.Parse(mT.Groups[1].Value, CultureInfo.InvariantCulture);
                                totalMb = ConvertirAMb(v, mT.Groups[2].Value);
                            }
                            if (totalMb > 0) _totalMb = totalMb;
                            double velMb = 0;
                            var mV = Regex.Match(speedStr, @"([\d\.]+)\s*([KMGT]i?B)/s", RegexOptions.IgnoreCase);
                            if (mV.Success)
                            {
                                double v = double.Parse(mV.Groups[1].Value, CultureInfo.InvariantCulture);
                                velMb = ConvertirAMb(v, mV.Groups[2].Value);
                                _ultimaVelocidad = velMb;
                            }
                            if (pct >= 0 && _totalMb > 0) _descargadoMb = _totalMb * (pct / 100.0);
                            string mbLabel = _totalMb > 0 ? $"{_descargadoMb:0.00} MB / {_totalMb:0.00} MB" : $"{_descargadoMb:0.00} MB / -- MB";
                            string velLabel = _ultimaVelocidad > 0 ? $"{_ultimaVelocidad:0.00} MB/s" : (speedStr == "N/A" ? "-- /s" : speedStr);
                            string restante = FormatearRestante(etaTemplate);

                            ActualizarUISincrono(() =>
                            {
                                if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed && pct >= 0)
                                {
                                    if (Card.ProgressBar.Maximum != 100) Card.ProgressBar.Maximum = 100;
                                    if (Card.ProgressBar.Minimum != 0) Card.ProgressBar.Minimum = 0;
                                    Card.ProgressBar.Value = Math.Max(0, Math.Min(100, (int)Math.Round(pct)));
                                    Card.ProgressBar.Refresh();
                                }
                                if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = mbLabel; Card.LblMb.Refresh(); }
                                if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed && pct >= 0) { Card.LblPorcentaje.Text = pct.ToString("0.0", CultureInfo.InvariantCulture) + "%"; Card.LblPorcentaje.Refresh(); }
                                if (Card.LblVel != null && !Card.LblVel.IsDisposed) { Card.LblVel.Text = velLabel; Card.LblVel.Refresh(); }
                                if (Card.LblEta != null && !Card.LblEta.IsDisposed) { Card.LblEta.Text = restante; Card.LblEta.Refresh(); }
                            });

                            _segundosObservados++;
                            if (_segundosObservados >= 2)
                            {
                                _segundosObservados = 0;
                                if (pct >= 0) SetEstadoGlobal($"⬇ {mbLabel} — {velLabel} — {pct:0.0}% — {restante}");
                                else SetEstadoGlobal($"⬇ {mbLabel} — {velLabel} — {restante}");
                            }
                            return;
                        }
                    }

                    if (!linea.StartsWith("[download]")) return;
                    string limpia = linea.TrimEnd('\r', '\n', ' ');
                    double pctActual = -1;
                    var mPct = Regex.Match(limpia, @"(\d{1,3})(?:[\.,](\d+))?\s*%");
                    if (mPct.Success)
                    {
                        string entero = mPct.Groups[1].Value;
                        string dec = mPct.Groups[2].Success ? mPct.Groups[2].Value : "";
                        string combinado = dec.Length > 0 ? entero + "." + dec : entero;
                        double.TryParse(combinado, NumberStyles.Any, CultureInfo.InvariantCulture, out pctActual);
                    }

                    var mDesc = Regex.Match(limpia, @"\]\s+~?\s*([\d\.]+)\s*([KMGT]i?B)\s+at", RegexOptions.IgnoreCase);
                    if (!mDesc.Success) mDesc = Regex.Match(limpia, @"^\[download\]\s+([\d\.]+)\s*([KMGT]i?B)", RegexOptions.IgnoreCase);
                    if (mDesc.Success)
                    {
                        double v = double.Parse(mDesc.Groups[1].Value, CultureInfo.InvariantCulture);
                        double mb = ConvertirAMb(v, mDesc.Groups[2].Value);
                        _descargadoMb = mb;
                        var mVel = Regex.Match(limpia, @"at\s+([\d\.]+)\s*([KMGT]i?B)/s", RegexOptions.IgnoreCase);
                        if (mVel.Success)
                        {
                            double vv = double.Parse(mVel.Groups[1].Value, CultureInfo.InvariantCulture);
                            _ultimaVelocidad = ConvertirAMb(vv, mVel.Groups[2].Value);
                        }
                        var mTot = Regex.Match(limpia, @"of\s+~?\s*([\d\.]+)\s*([KMGT]i?B)", RegexOptions.IgnoreCase);
                        if (mTot.Success)
                        {
                            double vt = double.Parse(mTot.Groups[1].Value, CultureInfo.InvariantCulture);
                            _totalMb = ConvertirAMb(vt, mTot.Groups[2].Value);
                        }
                        if (pctActual >= 0 && _totalMb > 0) _descargadoMb = _totalMb * (pctActual / 100.0);
                        string mbLabel = _totalMb > 0 ? $"{_descargadoMb:0.00} MB / {_totalMb:0.00} MB" : $"{_descargadoMb:0.00} MB / -- MB";
                        string velLabel = _ultimaVelocidad > 0 ? $"{_ultimaVelocidad:0.00} MB/s" : "-- /s";
                        var mEta = Regex.Match(limpia, @"ETA\s+(\S+)", RegexOptions.IgnoreCase);
                        string restante = mEta.Success ? FormatearRestante(mEta.Groups[1].Value) : "Restante -- min";

                        ActualizarUISincrono(() =>
                        {
                            if (Card.ProgressBar != null && !Card.ProgressBar.IsDisposed && pctActual >= 0)
                            {
                                if (Card.ProgressBar.Maximum != 100) Card.ProgressBar.Maximum = 100;
                                if (Card.ProgressBar.Minimum != 0) Card.ProgressBar.Minimum = 0;
                                Card.ProgressBar.Value = Math.Max(0, Math.Min(100, (int)Math.Round(pctActual)));
                                Card.ProgressBar.Refresh();
                            }
                            if (Card.LblMb != null && !Card.LblMb.IsDisposed) { Card.LblMb.Text = mbLabel; Card.LblMb.Refresh(); }
                            if (Card.LblPorcentaje != null && !Card.LblPorcentaje.IsDisposed && pctActual >= 0) { Card.LblPorcentaje.Text = pctActual.ToString("0.0", CultureInfo.InvariantCulture) + "%"; Card.LblPorcentaje.Refresh(); }
                            if (Card.LblVel != null && !Card.LblVel.IsDisposed) { Card.LblVel.Text = velLabel; Card.LblVel.Refresh(); }
                            if (Card.LblEta != null && !Card.LblEta.IsDisposed) { Card.LblEta.Text = restante; Card.LblEta.Refresh(); }
                        });

                        _segundosObservados++;
                        if (_segundosObservados >= 2)
                        {
                            _segundosObservados = 0;
                            if (pctActual >= 0) SetEstadoGlobal($"⬇ {mbLabel} — {velLabel} — {pctActual:0.0}% — {restante}");
                            else SetEstadoGlobal($"⬇ {mbLabel} — {velLabel} — {restante}");
                        }
                    }
                }
                catch (Exception ex) { Debug.WriteLine("[ProcesarLinea] " + ex.Message); }
            }

            private static double ConvertirAMb(double valor, string unidad)
            {
                switch (unidad.ToUpperInvariant())
                {
                    case "KB": case "KIB": return valor / 1024.0;
                    case "MB": case "MIB": return valor;
                    case "GB": case "GIB": return valor * 1024.0;
                    case "TB": case "TIB": return valor * 1024.0 * 1024.0;
                    default: return valor;
                }
            }

            private void SetEstadoGlobal(string msg)
            {
                try
                {
                    var form = Card?.FindForm() as Form1;
                    if (form != null && !form.IsDisposed)
                    {
                        if (form.InvokeRequired) form.BeginInvoke(new Action(() => form.lblEstadoGlobal.Text = "  " + msg));
                        else form.lblEstadoGlobal.Text = "  " + msg;
                    }
                }
                catch { }
            }

            private void ActualizarUISincrono(Action accion)
            {
                try
                {
                    if (Card == null || Card.IsDisposed) return;
                    if (Card.InvokeRequired) Card.BeginInvoke(accion);
                    else accion();
                }
                catch { }
            }

            public void Cancelar()
            {
                try { _canceladoPorUsuario = true; } catch { }
                try { _cts?.Cancel(); } catch { }
                try { MatarArbolProceso(_proceso); } catch { }
            }

            public void Dispose()
            {
                try { Cancelar(); } catch { }
                try { _cts?.Dispose(); } catch { }
                try { _lockEjecucion?.Dispose(); } catch { }
            }
        }

        private void label1_MouseEnter(object sender, EventArgs e)
        {
            label1.ForeColor = Color.Yellow;
        }

        private void label1_MouseLeave(object sender, EventArgs e)
        {
            label1.ForeColor = Color.FromArgb(224, 224, 224);
        }

        private void label1_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
        private static void AplicarRadioBotonRecursivo(Control ctrl, int radio)
        {
            if (ctrl == null) return;
            if (ctrl is RoundedButton rb)
                rb.Radius = radio;

            foreach (Control hijo in ctrl.Controls)
                AplicarRadioBotonRecursivo(hijo, radio);
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            
            Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, Width, Height, 25, 25));
            foreach (Control c in this.Controls)
            {
                AplicarRadioBotonRecursivo(c, 15);
            }
            AplicarRadioBotonIndividual(btnFinalizado, RadioBoton);
            OcultarScrollbarFeoFlowLista();
            AplicarRegionVentana();
            AplicarRegionBotones();
            ProtegerScrollYMargenes();
            AjustarAnchoTarjetas();
        }

        private void panelTop_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0x112, 0xf012, 0);
            }
            else if (e.Button == MouseButtons.Right)
            {
                TryProcessClipboard();
            }
        }
        private void TryProcessClipboard()
        {
            try
            {
                if (!Clipboard.ContainsText()) return;
                string text = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(text)) return;
            }
            catch { }
        }

        private void flowLista_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0x112, 0xf012, 0);
            }
            else if (e.Button == MouseButtons.Right)
            {
                TryProcessClipboard();
            }
        }

        private void panelBottom_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0x112, 0xf012, 0);
            }
            else if (e.Button == MouseButtons.Right)
            {
                TryProcessClipboard();
            }
        }
    }
}