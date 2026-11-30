using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Interfaz.Audio
{
    /// <summary>
    /// Reproduce archivos MP3 con el soporte multimedia nativo de Windows (MCI).
    /// Los dispositivos MCI pertenecen al hilo que los abre, así que se usa un hilo STA
    /// propio con bucle de mensajes. Solo se crea si existe algún .mp3 que reproducir.
    /// </summary>
    internal sealed class ReproductorMp3 : IDisposable
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string comando, StringBuilder respuesta, int longitud, IntPtr ventana);

        private readonly Dictionary<string, string> alias = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly ManualResetEventSlim listo = new ManualResetEventSlim(false);
        private readonly Thread hilo;
        private Control ancla;
        private bool liberado;

        public ReproductorMp3()
        {
            hilo = new Thread(() =>
            {
                ancla = new Control();
                _ = ancla.Handle; // Fuerza la creación del manejador en este hilo.
                listo.Set();
                Application.Run();
                ancla.Dispose();
            })
            {
                IsBackground = true,
                Name = "NEXUS-MP3"
            };
            hilo.SetApartmentState(ApartmentState.STA);
            hilo.Start();
            listo.Wait(2000);
        }

        public void Reproducir(string ruta, float volumen)
        {
            Encolar(() =>
            {
                if (!alias.TryGetValue(ruta, out string nombre))
                {
                    nombre = $"nexus{alias.Count}";
                    if (mciSendString($"open \"{ruta}\" type mpegvideo alias {nombre}", null, 0, IntPtr.Zero) != 0)
                        return;
                    alias[ruta] = nombre;
                }

                AplicarVolumen(nombre, volumen);
                mciSendString($"play {nombre} from 0", null, 0, IntPtr.Zero);
            });
        }

        public void FijarVolumen(float volumen)
        {
            Encolar(() =>
            {
                foreach (string nombre in alias.Values)
                    AplicarVolumen(nombre, volumen);
            });
        }

        private static void AplicarVolumen(string nombre, float volumen)
        {
            int valor = (int)(Math.Clamp(volumen, 0f, 1f) * 1000);
            mciSendString($"setaudio {nombre} volume to {valor}", null, 0, IntPtr.Zero);
        }

        private void Encolar(Action accion)
        {
            if (liberado || !listo.IsSet) return;
            ancla.BeginInvoke(accion);
        }

        public void Dispose()
        {
            if (liberado) return;
            Encolar(() =>
            {
                foreach (string nombre in alias.Values)
                    mciSendString($"close {nombre}", null, 0, IntPtr.Zero);
                alias.Clear();
                Application.ExitThread();
            });
            liberado = true;
            if (hilo.Join(1000))
                listo.Dispose();
        }
    }
}
