using System;
using System.Threading;
using System.Windows.Forms;
using Nexus.UI.Audio;
using Nexus.UI.Controls;

namespace Nexus.UI
{
    internal static class Program
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación Windows Forms de NEXUS.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Dos copias abiertas escribirían sobre las mismas partidas.
            using Mutex instancia = new Mutex(true, @"Local\NEXUS-Simulador", out bool primera);
            if (!primera)
            {
                NexusDialog.Mostrar("NEXUS ya está abierto.", "NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => InformarError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.Escribir("Error no controlado", e.ExceptionObject as Exception);

            // El servicio de audio se libera al salir (guarda volumen y silencio).
            using (NexusAudioService.Actual)
            {
                using (SplashForm splash = new SplashForm())
                {
                    splash.ShowDialog();
                }

                Application.Run(new Form1());
            }
        }

        private static void InformarError(Exception error)
        {
            Log.Escribir("Error de interfaz", error);
            NexusDialog.Mostrar(
                $"Ocurrió un error inesperado.\n\n{error.Message}\n\nEl detalle quedó registrado en:\n{Log.Archivo}",
                "ERROR DE NEXUS", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
