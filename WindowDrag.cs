using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace YOUTUBE
{
    public static class WindowDrag
    {
        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private static extern void ReleaseCapture();

        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private static extern void SendMessage(IntPtr hwnd, int wMsg, int wParam, int lParam);

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        private static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect,
                                                        int nRightRect, int nBottomRect,
                                                        int nWidthEllipse, int nHeightEllipse);

        private const int WM_NCLBUTTONDOWN = 0x112;
        private const int HTCAPTION = 0xf012;

        // ── Arrastre de ventana ────────────────────────────────────
        public static void Mover(Control origen, MouseEventArgs e)
        {
            if (origen == null || e == null) return;
            if (e.Button != MouseButtons.Left) return;
            try
            {
                var form = origen.FindForm();
                IntPtr handle = form != null ? form.Handle : origen.Handle;
                ReleaseCapture();
                SendMessage(handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            catch { }
        }

        public static void Mover(Form form, MouseEventArgs e)
        {
            if (form == null || e == null) return;
            if (e.Button != MouseButtons.Left) return;
            try
            {
                ReleaseCapture();
                SendMessage(form.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
            catch { }
        }

        // ── Redondeo de región ─────────────────────────────────────
        public static void AplicarRegionRedondeada(Form form, int radio)
        {
            if (form == null || radio <= 0) return;
            try
            {
                form.Region = Region.FromHrgn(
                    CreateRoundRectRgn(0, 0, form.Width, form.Height, radio, radio));
            }
            catch { }
        }

        // ── Detección del tipo de drop ─────────────────────────────
        public enum TipoDrop { Ninguno, Archivos, Texto }

        public static TipoDrop DetectarTipoDrop(DragEventArgs e)
        {
            if (e == null || e.Data == null) return TipoDrop.Ninguno;
            if (e.Data.GetDataPresent(DataFormats.FileDrop)) return TipoDrop.Archivos;
            if (e.Data.GetDataPresent(DataFormats.UnicodeText)
                || e.Data.GetDataPresent(DataFormats.Text)) return TipoDrop.Texto;
            return TipoDrop.Ninguno;
        }

        public static DragDropEffects EfectoParaDrop(DragEventArgs e)
        {
            var tipo = DetectarTipoDrop(e);
            return tipo == TipoDrop.Ninguno ? DragDropEffects.None : DragDropEffects.Copy;
        }

        public static string[] ObtenerArchivos(DragEventArgs e)
        {
            if (e == null || e.Data == null) return Array.Empty<string>();
            return e.Data.GetData(DataFormats.FileDrop) as string[] ?? Array.Empty<string>();
        }

        public static string ObtenerTexto(DragEventArgs e)
        {
            if (e == null || e.Data == null) return null;
            if (e.Data.GetDataPresent(DataFormats.UnicodeText))
                return e.Data.GetData(DataFormats.UnicodeText) as string;
            if (e.Data.GetDataPresent(DataFormats.Text))
                return e.Data.GetData(DataFormats.Text) as string;
            return null;
        }
    }
}