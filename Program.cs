using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace YOUTUBE
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            // ═══ Captura global de excepciones ═══
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => MostrarError("ThreadException", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MostrarError("UnhandledException", e.ExceptionObject as Exception);

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Form1());
            }
            catch (Exception ex)
            {
                MostrarError("Main", ex);
            }
        }

        private static void MostrarError(string contexto, Exception ex)
        {
            try
            {
               
            }
            catch { }

           }
    }
}