using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace YOUTUBE
{
    public static class ImageLoader
    {
        /// <summary>
        /// Convierte una imagen (webp/jpg/png) a PNG con nombre base indicado
        /// en la carpeta destino. Devuelve la ruta del PNG generado o null.
        /// </summary>
        public static string PrepararMiniatura(string rutaOrigen, string carpetaDestino, string nombreBase)
        {
            if (string.IsNullOrWhiteSpace(rutaOrigen) || !File.Exists(rutaOrigen)) return null;
            if (string.IsNullOrWhiteSpace(carpetaDestino)) return null;
            if (string.IsNullOrWhiteSpace(nombreBase)) nombreBase = "thumb";

            try
            {
                Directory.CreateDirectory(carpetaDestino);
                string pngDestino = Path.Combine(carpetaDestino, nombreBase + ".png");

                // Si ya existe un PNG con ese nombre, lo reutilizamos
                if (File.Exists(pngDestino) && new FileInfo(pngDestino).Length > 0)
                    return pngDestino;

                string ext = Path.GetExtension(rutaOrigen).ToLowerInvariant();

                // Intento 1: conversión directa con System.Drawing (jpg/png/bmp/gif)
                if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".gif")
                {
                    try
                    {
                        using (var img = Image.FromFile(rutaOrigen))
                        {
                            img.Save(pngDestino, ImageFormat.Png);
                        }
                        if (File.Exists(pngDestino) && new FileInfo(pngDestino).Length > 0)
                            return pngDestino;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("[ImageLoader] System.Drawing falló: " + ex.Message);
                    }
                }

                // Intento 2: webp ? PNG usando ffmpeg (si existe)
                if (ext == ".webp")
                {
                    string ffmpeg = BuscarFfmpeg();
                    if (!string.IsNullOrEmpty(ffmpeg))
                    {
                        string args = $"-y -hide_banner -loglevel error -i \"{rutaOrigen}\" \"{pngDestino}\"";
                        try
                        {
                            var psi = new ProcessStartInfo
                            {
                                FileName = ffmpeg,
                                Arguments = args,
                                UseShellExecute = false,
                                CreateNoWindow = true,
                                RedirectStandardOutput = true,
                                RedirectStandardError = true
                            };
                            using (var p = Process.Start(psi))
                            {
                                p.StandardOutput.ReadToEnd();
                                p.StandardError.ReadToEnd();
                                p.WaitForExit(20000);
                            }
                            if (File.Exists(pngDestino) && new FileInfo(pngDestino).Length > 0)
                                return pngDestino;
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("[ImageLoader] ffmpeg falló: " + ex.Message);
                        }
                    }
                    else
                    {
                        Debug.WriteLine("[ImageLoader] No se encontró ffmpeg.exe para convertir webp.");
                    }
                }

                // Intento 3: copiar el original si no pudimos convertir
                try
                {
                    string fallbackExt = Path.GetExtension(rutaOrigen);
                    string copia = Path.Combine(carpetaDestino, nombreBase + fallbackExt);
                    if (!File.Exists(copia)) File.Copy(rutaOrigen, copia, true);
                    Debug.WriteLine("[ImageLoader] Fallback: " + copia);
                    return copia;
                }
                catch { }

                return null;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("[ImageLoader] EX: " + ex.Message);
                return null;
            }
        }

        private static string BuscarFfmpeg()
        {
            try
            {
                // 1) Carpeta de herramientas configurada
                string herr = PathManager.CarpetaHerramientas;
                if (!string.IsNullOrWhiteSpace(herr))
                {
                    string cand = Path.Combine(herr, "ffmpeg.exe");
                    if (File.Exists(cand)) return cand;
                }

                // 2) Carpeta del ejecutable
                string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                string cand2 = Path.Combine(exeDir, "ffmpeg.exe");
                if (File.Exists(cand2)) return cand2;
            }
            catch { }
            return null;
        }
    }
}