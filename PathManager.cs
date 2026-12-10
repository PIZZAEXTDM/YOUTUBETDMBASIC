using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace YOUTUBE
{
    public static class PathManager
    {
        private const string REG_CONFIG = @"Software\YOUTUBEDownloader\Config";
        private const string KEY_DESCARGAS = "CarpetaDescargas";
        private const string KEY_HERRAMIENTAS = "CarpetaHerramientas";
        private const string KEY_SERVIDORWEB = "CarpetaServidorWeb";

        private static bool _atributosAplicados = false;

        public static string CarpetaDescargas { get; private set; }
        public static string CarpetaHerramientas { get; private set; }
        public static string CarpetaServidorWeb { get; private set; } = "";

        public static void Cargar()
        {
            string desc;
            string herr;
            string web;
            bool cambio = false;

            using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
            {
                if (key == null) return;
                desc = key.GetValue(KEY_DESCARGAS, "") as string ?? "";
                herr = key.GetValue(KEY_HERRAMIENTAS, "") as string ?? "";
                web  = key.GetValue(KEY_SERVIDORWEB, "") as string ?? "";
            }

            try { desc = string.IsNullOrWhiteSpace(desc) ? "" : Path.GetFullPath(desc); } catch { desc = ""; }
            try { herr = string.IsNullOrWhiteSpace(herr) ? "" : Path.GetFullPath(herr); } catch { herr = ""; }
            try { web  = string.IsNullOrWhiteSpace(web)  ? "" : Path.GetFullPath(web);  } catch { web  = ""; }

            if (string.IsNullOrWhiteSpace(desc))
            {
                desc = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads", "YOUTUBEDownloader");
                cambio = true;
            }

            if (string.IsNullOrWhiteSpace(herr))
            {
                herr = Application.StartupPath;
                cambio = true;
            }

            if (!File.Exists(Path.Combine(herr, "yt-dlp.exe")))
            {
                if (File.Exists(Path.Combine(Application.StartupPath, "yt-dlp.exe")))
                {
                    string nuevoHerr = Path.GetFullPath(Application.StartupPath);
                    if (!string.Equals(nuevoHerr, herr, StringComparison.OrdinalIgnoreCase))
                    {
                        herr = nuevoHerr;
                        cambio = true;
                    }
                }
            }

            if (!string.Equals(desc, CarpetaDescargas, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(herr, CarpetaHerramientas, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(web, CarpetaServidorWeb, StringComparison.OrdinalIgnoreCase))
                cambio = true;

            CarpetaDescargas = desc;
            CarpetaHerramientas = herr;
            CarpetaServidorWeb = web;

            if (cambio)
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
                {
                    key?.SetValue(KEY_DESCARGAS, CarpetaDescargas);
                    key?.SetValue(KEY_HERRAMIENTAS, CarpetaHerramientas);
                    key?.SetValue(KEY_SERVIDORWEB, CarpetaServidorWeb);
                }
            }

            try { Directory.CreateDirectory(CarpetaDescargas); } catch { }
            try { Directory.CreateDirectory(Path.Combine(CarpetaDescargas, "png")); } catch { }

            // ═══ DbConfig.Init protegido: nunca debe tumbar la app ═══
            try
            {
                if (!string.IsNullOrWhiteSpace(CarpetaServidorWeb))
                {
                    string cfg = DbConfig.RutaConfigEnCarpeta(CarpetaServidorWeb);
                    if (!string.IsNullOrEmpty(cfg)) DbConfig.Init(cfg);
                }
            }
            catch (Exception ex) { Debug.WriteLine("[PathManager] DbConfig.Init: " + ex); }

            AplicarAtributos();
        }

        public static void Guardar(string carpetaDescargas, string carpetaHerramientas)
        {
            Guardar(carpetaDescargas, carpetaHerramientas, CarpetaServidorWeb);
        }

        public static void Guardar(string carpetaDescargas, string carpetaHerramientas, string carpetaServidorWeb)
        {
            string d = string.IsNullOrWhiteSpace(carpetaDescargas)
                ? CarpetaDescargas
                : SafeFullPath(carpetaDescargas);
            string h = string.IsNullOrWhiteSpace(carpetaHerramientas)
                ? CarpetaHerramientas
                : SafeFullPath(carpetaHerramientas);
            string w = string.IsNullOrWhiteSpace(carpetaServidorWeb)
                ? CarpetaServidorWeb
                : SafeFullPath(carpetaServidorWeb);

            bool cambio = !string.Equals(d, CarpetaDescargas, StringComparison.OrdinalIgnoreCase)
                       || !string.Equals(h, CarpetaHerramientas, StringComparison.OrdinalIgnoreCase)
                       || !string.Equals(w, CarpetaServidorWeb, StringComparison.OrdinalIgnoreCase);

            CarpetaDescargas = d;
            CarpetaHerramientas = h;
            CarpetaServidorWeb = w;

            if (cambio)
            {
                using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
                {
                    key?.SetValue(KEY_DESCARGAS, CarpetaDescargas);
                    key?.SetValue(KEY_HERRAMIENTAS, CarpetaHerramientas);
                    key?.SetValue(KEY_SERVIDORWEB, CarpetaServidorWeb);
                }
            }

            try { Directory.CreateDirectory(CarpetaDescargas); } catch { }
            try { Directory.CreateDirectory(Path.Combine(CarpetaDescargas, "png")); } catch { }

            try
            {
                if (!string.IsNullOrWhiteSpace(CarpetaServidorWeb))
                {
                    string cfg = DbConfig.RutaConfigEnCarpeta(CarpetaServidorWeb);
                    if (!string.IsNullOrEmpty(cfg)) DbConfig.Init(cfg);
                }
            }
            catch (Exception ex) { Debug.WriteLine("[PathManager] DbConfig.Init: " + ex); }

            AplicarAtributos();
        }

        public static void ConfigurarCarpetaHerramientas(string carpeta)
        {
            if (string.IsNullOrWhiteSpace(carpeta)) return;
            if (!Directory.Exists(carpeta)) return;

            string nueva = SafeFullPath(carpeta);
            if (string.Equals(nueva, CarpetaHerramientas, StringComparison.OrdinalIgnoreCase))
            {
                AplicarVisiblesCriticosSiempre();
                return;
            }

            CarpetaHerramientas = nueva;
            using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
                key?.SetValue(KEY_HERRAMIENTAS, CarpetaHerramientas);

            AplicarAtributos();
        }

        public static void ConfigurarCarpetaServidorWeb(string carpeta)
        {
            if (string.IsNullOrWhiteSpace(carpeta)) return;

            string nueva = SafeFullPath(carpeta);
            if (string.Equals(nueva, CarpetaServidorWeb, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    string cfg = DbConfig.RutaConfigEnCarpeta(nueva);
                    if (!string.IsNullOrEmpty(cfg)) DbConfig.Init(cfg);
                }
                catch (Exception ex) { Debug.WriteLine("[PathManager] DbConfig.Init: " + ex); }
                return;
            }

            CarpetaServidorWeb = nueva;
            using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
                key?.SetValue(KEY_SERVIDORWEB, CarpetaServidorWeb);

            try
            {
                string cfg = DbConfig.RutaConfigEnCarpeta(nueva);
                if (!string.IsNullOrEmpty(cfg)) DbConfig.Init(cfg);
            }
            catch (Exception ex) { Debug.WriteLine("[PathManager] DbConfig.Init: " + ex); }
        }

        public static void Reset()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(REG_CONFIG, writable: true))
                {
                    if (key != null)
                    {
                        try { key.DeleteValue(KEY_DESCARGAS, false); } catch { }
                        try { key.DeleteValue(KEY_HERRAMIENTAS, false); } catch { }
                        try { key.DeleteValue(KEY_SERVIDORWEB, false); } catch { }
                    }
                }
            }
            catch { }

            CarpetaDescargas = null;
            CarpetaHerramientas = null;
            CarpetaServidorWeb = "";
            _atributosAplicados = false;
            Cargar();
        }

        public static bool IntentarDescubrirHerramientas(string carpetaCandidata)
        {
            if (string.IsNullOrWhiteSpace(carpetaCandidata)) return false;
            if (!Directory.Exists(carpetaCandidata)) return false;
            if (!File.Exists(Path.Combine(carpetaCandidata, "yt-dlp.exe"))) return false;

            string nueva = SafeFullPath(carpetaCandidata);
            if (string.Equals(nueva, CarpetaHerramientas, StringComparison.OrdinalIgnoreCase))
            {
                AplicarVisiblesCriticosSiempre();
                return true;
            }

            CarpetaHerramientas = nueva;
            using (var key = Registry.CurrentUser.CreateSubKey(REG_CONFIG))
                key?.SetValue(KEY_HERRAMIENTAS, CarpetaHerramientas);

            AplicarAtributos();
            return true;
        }

        public static bool HerramientasValidas()
        {
            return !string.IsNullOrWhiteSpace(CarpetaHerramientas)
                && File.Exists(Path.Combine(CarpetaHerramientas, "yt-dlp.exe"));
        }

        public static bool ConfiguracionBdLista()
        {
            return !string.IsNullOrWhiteSpace(CarpetaServidorWeb)
                && DbConfig.TieneDatosCompletos();
        }

        // ── Atributos ────────────────────────────────────────────
        public static void AplicarAtributos()
        {
            AplicarVisiblesCriticosSiempre();
            if (_atributosAplicados) return;
            _atributosAplicados = true;

            try
            {
                string pngDir = Path.Combine(CarpetaDescargas, "png");
                if (Directory.Exists(pngDir))
                    Atribuir(pngDir, "+s +h");

                if (!string.IsNullOrWhiteSpace(CarpetaHerramientas) && Directory.Exists(CarpetaHerramientas))
                {
                    string[] ocultar = {
                        "yt-dlp.exe", "ffmpeg.exe", "ffprobe.exe", "deno.exe",
                        "System.Text.Json.dll", "System.Text.Encodings.Web.dll",
                        "System.Memory.dll", "System.Buffers.dll",
                        "System.Runtime.CompilerServices.Unsafe.dll",
                        "System.Numerics.Vectors.dll",
                        "System.Threading.Tasks.Extensions.dll",
                        "Microsoft.Bcl.AsyncInterfaces.dll"
                    };
                    foreach (var n in ocultar)
                    {
                        string f = Path.Combine(CarpetaHerramientas, n);
                        if (File.Exists(f)) Atribuir(f, "+s +h");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[PathManager] Atributos: " + ex.Message);
            }
        }

        private static void AplicarVisiblesCriticosSiempre()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(CarpetaHerramientas)) return;
                if (!Directory.Exists(CarpetaHerramientas)) return;
                DesocultarArchivo(Path.Combine(CarpetaHerramientas, "cookies.txt"));
                
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[PathManager] Visibles críticos: " + ex.Message);
            }
        }

        private static void DesocultarArchivo(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return;
            if (!File.Exists(ruta)) return;

            Atribuir(ruta, "-s -h");

            if (EstaOcultoOSistema(ruta))
            {
                try
                {
                    var attrs = File.GetAttributes(ruta);
                    attrs &= ~(FileAttributes.Hidden | FileAttributes.System);
                    File.SetAttributes(ruta, attrs);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("[PathManager] SetAttributes falló para " + ruta + ": " + ex.Message);
                }
                if (EstaOcultoOSistema(ruta))
                    Atribuir(ruta, "-s -h");
            }
        }

        private static bool EstaOcultoOSistema(string ruta)
        {
            try
            {
                var attrs = File.GetAttributes(ruta);
                return (attrs & FileAttributes.Hidden) != 0
                    || (attrs & FileAttributes.System) != 0;
            }
            catch { return false; }
        }

        private static void Atribuir(string ruta, string atributos)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "attrib.exe",
                    Arguments = $"{atributos} \"{ruta}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    p.WaitForExit(5000);
                }
            }
            catch { }
        }

        private static string SafeFullPath(string p)
        {
            try { return Path.GetFullPath(p.Trim().Trim('"')); }
            catch { return p; }
        }
    }
}