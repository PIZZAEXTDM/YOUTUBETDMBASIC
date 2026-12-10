using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace YOUTUBE
{
    public static class WebP
    {
        // libwebp_x64.dll debe estar junto al EXE o en la carpeta de herramientas
        [DllImport("libwebp_x64.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr WebPGetInfo(IntPtr data, UIntPtr data_size,
                                                  out int width, out int height);

        public static string Diagnose()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string dllPath = Path.Combine(baseDir, "libwebp_x64.dll");

                // Buscar también en la carpeta de herramientas configurada
                if (!File.Exists(dllPath))
                {
                    try
                    {
                        string herr = PathManager.CarpetaHerramientas;
                        if (!string.IsNullOrWhiteSpace(herr))
                        {
                            string alt = Path.Combine(herr, "libwebp_x64.dll");
                            if (File.Exists(alt)) dllPath = alt;
                        }
                    }
                    catch { }
                }

                if (!File.Exists(dllPath))
                    return "? WebP: libwebp_x64.dll no encontrado.";

                // Test real: preguntar tamaño de un buffer vacío debe devolver 0 sin crash
                int w = 0, h = 0;
                IntPtr res = WebPGetInfo(IntPtr.Zero, UIntPtr.Zero, out w, out h);
                // res == 0 es correcto para buffer vacío; lo importante es que no lance
                return "? WebP OK (" + Path.GetFileName(dllPath) + ")";
            }
            catch (DllNotFoundException)
            {
                return "? WebP: DllNotFoundException (falta libwebp_x64.dll).";
            }
            catch (BadImageFormatException)
            {
                return "? WebP: BadImageFormatException (arquitectura incorrecta, debe ser x64).";
            }
            catch (Exception ex)
            {
                return "? WebP: " + ex.Message;
            }
        }
    }
}