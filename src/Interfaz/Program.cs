using System;
using System.Windows.Forms;
using Interfaz.Audio;

namespace Interfaz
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

            // El servicio de audio se libera al salir (guarda volumen y silencio).
            using (NexusAudioService.Actual)
            {
                using (FrmSplash splash = new FrmSplash())
                {
                    splash.ShowDialog();
                }

                Application.Run(new Form1());
            }
        }
    }
}