using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace Interfaz.Audio
{
    /// <summary>
    /// Mezclador PCM estéreo de 16 bits sobre la API waveOut de Windows (winmm.dll).
    /// Trabaja en un hilo propio y permite superponer efectos sin dependencias externas.
    /// </summary>
    internal sealed class MezcladorAudio : IDisposable
    {
        public const int FrecuenciaMuestreo = 44100;
        public const int Canales = 2;

        private const int FramesPorBufer = 882; // 20 ms
        private const int NumeroBuferes = 4;
        private const int MaximoVoces = 16;

        private const uint WaveMapper = 0xFFFFFFFF;
        private const uint CallbackEvent = 0x00050000;
        private const int WhdrEnCola = 0x00000010;

        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        private struct FormatoOnda
        {
            public ushort Etiqueta;
            public ushort NumeroCanales;
            public uint MuestrasPorSegundo;
            public uint BytesPorSegundo;
            public ushort AlineacionBloque;
            public ushort BitsPorMuestra;
            public ushort TamanoExtra;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CabeceraOnda
        {
            public IntPtr Datos;
            public uint LongitudBufer;
            public uint BytesGrabados;
            public IntPtr Usuario;
            public uint Banderas;
            public uint Repeticiones;
            public IntPtr Siguiente;
            public IntPtr Reservado;
        }

        [DllImport("winmm.dll")]
        private static extern int waveOutOpen(out IntPtr dispositivo, uint id, ref FormatoOnda formato, IntPtr callback, IntPtr instancia, uint banderas);

        [DllImport("winmm.dll")]
        private static extern int waveOutPrepareHeader(IntPtr dispositivo, IntPtr cabecera, int tamano);

        [DllImport("winmm.dll")]
        private static extern int waveOutUnprepareHeader(IntPtr dispositivo, IntPtr cabecera, int tamano);

        [DllImport("winmm.dll")]
        private static extern int waveOutWrite(IntPtr dispositivo, IntPtr cabecera, int tamano);

        [DllImport("winmm.dll")]
        private static extern int waveOutReset(IntPtr dispositivo);

        [DllImport("winmm.dll")]
        private static extern int waveOutClose(IntPtr dispositivo);

        private sealed class Voz
        {
            public short[] Muestras;
            public int Posicion;
            public int EsperaFrames;
        }

        private readonly ConcurrentQueue<(Lazy<short[]> Clip, int RetardoMs)> pendientes = new ConcurrentQueue<(Lazy<short[]>, int)>();
        private readonly List<Voz> voces = new List<Voz>();
        private readonly AutoResetEvent senal = new AutoResetEvent(false);
        private readonly IntPtr[] cabeceras = new IntPtr[NumeroBuferes];
        private readonly IntPtr[] datos = new IntPtr[NumeroBuferes];
        private readonly int[] acumulador = new int[FramesPorBufer * Canales];
        private readonly short[] salida = new short[FramesPorBufer * Canales];
        private readonly Thread hilo;

        private IntPtr dispositivo = IntPtr.Zero;
        private volatile bool activo = true;
        private volatile float ganancia = 1f;
        private int buferesEnviados;

        public MezcladorAudio()
        {
            hilo = new Thread(Bucle)
            {
                IsBackground = true,
                Name = "NEXUS-Audio",
                Priority = ThreadPriority.AboveNormal
            };
            hilo.Start();
        }

        public float Ganancia
        {
            get => ganancia;
            set => ganancia = Math.Clamp(value, 0f, 1f);
        }

        /// <summary>Número de búferes entregados al dispositivo (útil para diagnóstico).</summary>
        public int BuferesEnviados => Volatile.Read(ref buferesEnviados);

        public void Reproducir(Lazy<short[]> clip, int retardoMs)
        {
            if (!activo) return;
            pendientes.Enqueue((clip, retardoMs));
            senal.Set();
        }

        private void Bucle()
        {
            try
            {
                while (activo)
                {
                    // Sin voces activas el hilo duerme hasta que llegue una petición.
                    senal.WaitOne(voces.Count > 0 ? 20 : Timeout.Infinite);
                    if (!activo) break;

                    while (pendientes.TryDequeue(out var peticion))
                    {
                        short[] muestras = peticion.Clip.Value;
                        if (muestras == null || muestras.Length == 0) continue;
                        if (voces.Count >= MaximoVoces) voces.RemoveAt(0);
                        voces.Add(new Voz
                        {
                            Muestras = muestras,
                            EsperaFrames = Math.Max(0, peticion.RetardoMs) * (FrecuenciaMuestreo / 1000)
                        });
                    }

                    if (voces.Count == 0) continue;

                    if (dispositivo == IntPtr.Zero && !Abrir())
                    {
                        voces.Clear(); // No hay salida de audio disponible.
                        continue;
                    }

                    for (int i = 0; i < NumeroBuferes && voces.Count > 0; i++)
                    {
                        if (!EstaLibre(i)) continue;
                        Mezclar(i);
                        if (waveOutWrite(dispositivo, cabeceras[i], Marshal.SizeOf<CabeceraOnda>()) != 0)
                        {
                            // El dispositivo cambió o se desconectó: se reabrirá en la próxima petición.
                            Cerrar();
                            voces.Clear();
                            break;
                        }
                        Interlocked.Increment(ref buferesEnviados);
                    }
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                activo = false; // Sistema sin winmm: el juego continúa en silencio.
            }
            finally
            {
                Cerrar();
            }
        }

        private bool Abrir()
        {
            FormatoOnda formato = new FormatoOnda
            {
                Etiqueta = 1, // PCM
                NumeroCanales = Canales,
                MuestrasPorSegundo = FrecuenciaMuestreo,
                BitsPorMuestra = 16,
                AlineacionBloque = Canales * 2,
                BytesPorSegundo = FrecuenciaMuestreo * Canales * 2,
                TamanoExtra = 0
            };

            IntPtr evento = senal.SafeWaitHandle.DangerousGetHandle();
            if (waveOutOpen(out IntPtr abierto, WaveMapper, ref formato, evento, IntPtr.Zero, CallbackEvent) != 0)
                return false;

            dispositivo = abierto;
            int bytes = FramesPorBufer * Canales * 2;
            int tamanoCabecera = Marshal.SizeOf<CabeceraOnda>();

            for (int i = 0; i < NumeroBuferes; i++)
            {
                datos[i] = Marshal.AllocHGlobal(bytes);
                cabeceras[i] = Marshal.AllocHGlobal(tamanoCabecera);
                CabeceraOnda cabecera = new CabeceraOnda { Datos = datos[i], LongitudBufer = (uint)bytes };
                Marshal.StructureToPtr(cabecera, cabeceras[i], false);
                if (waveOutPrepareHeader(dispositivo, cabeceras[i], tamanoCabecera) != 0)
                {
                    Cerrar();
                    return false;
                }
            }
            return true;
        }

        private bool EstaLibre(int indice)
        {
            int desplazamiento = (int)Marshal.OffsetOf<CabeceraOnda>(nameof(CabeceraOnda.Banderas));
            return (Marshal.ReadInt32(cabeceras[indice], desplazamiento) & WhdrEnCola) == 0;
        }

        private void Mezclar(int indice)
        {
            Array.Clear(acumulador, 0, acumulador.Length);

            for (int v = voces.Count - 1; v >= 0; v--)
            {
                Voz voz = voces[v];
                int destino = 0;

                if (voz.EsperaFrames > 0)
                {
                    int salto = Math.Min(voz.EsperaFrames, FramesPorBufer);
                    voz.EsperaFrames -= salto;
                    destino = salto * Canales;
                }

                int cantidad = Math.Min(acumulador.Length - destino, voz.Muestras.Length - voz.Posicion);
                for (int i = 0; i < cantidad; i++)
                    acumulador[destino + i] += voz.Muestras[voz.Posicion + i];
                voz.Posicion += Math.Max(0, cantidad);

                if (voz.Posicion >= voz.Muestras.Length) voces.RemoveAt(v);
            }

            float g = ganancia;
            for (int i = 0; i < salida.Length; i++)
                salida[i] = (short)Math.Clamp((int)(acumulador[i] * g), short.MinValue, short.MaxValue);

            Marshal.Copy(salida, 0, datos[indice], salida.Length);
        }

        private void Cerrar()
        {
            if (dispositivo == IntPtr.Zero) return;

            waveOutReset(dispositivo);
            for (int i = 0; i < NumeroBuferes; i++)
            {
                if (cabeceras[i] != IntPtr.Zero)
                {
                    waveOutUnprepareHeader(dispositivo, cabeceras[i], Marshal.SizeOf<CabeceraOnda>());
                    Marshal.FreeHGlobal(cabeceras[i]);
                    cabeceras[i] = IntPtr.Zero;
                }
                if (datos[i] != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(datos[i]);
                    datos[i] = IntPtr.Zero;
                }
            }
            waveOutClose(dispositivo);
            dispositivo = IntPtr.Zero;
        }

        public void Dispose()
        {
            if (!activo) return;
            activo = false;
            senal.Set();
            if (hilo.Join(1000))
                senal.Dispose();
        }
    }
}
