using System;
using System.IO;

namespace Interfaz.Audio
{
    /// <summary>
    /// Lee archivos WAV (PCM de 8, 16, 24 o 32 bits, o flotante de 32 bits) y los convierte
    /// al formato del mezclador: estéreo, 16 bits, 44100 Hz.
    /// </summary>
    internal static class LectorWav
    {
        private const long TamanoMaximo = 20 * 1024 * 1024;

        public static short[] Leer(string ruta)
        {
            if (new FileInfo(ruta).Length > TamanoMaximo)
                throw new InvalidDataException("El archivo supera los 20 MB.");

            using BinaryReader lector = new BinaryReader(File.OpenRead(ruta));

            if (LeerEtiqueta(lector) != "RIFF") throw new InvalidDataException("No es un archivo RIFF.");
            lector.ReadUInt32();
            if (LeerEtiqueta(lector) != "WAVE") throw new InvalidDataException("No es un archivo WAVE.");

            int formato = 0, canales = 0, frecuencia = 0, bits = 0;
            byte[] pcm = null;
            Stream flujo = lector.BaseStream;

            while (flujo.Position + 8 <= flujo.Length)
            {
                string id = LeerEtiqueta(lector);
                long tamano = lector.ReadUInt32();
                long siguiente = flujo.Position + tamano + (tamano & 1);

                if (id == "fmt " && tamano >= 16)
                {
                    formato = lector.ReadUInt16();
                    canales = lector.ReadUInt16();
                    frecuencia = lector.ReadInt32();
                    lector.ReadInt32();
                    lector.ReadUInt16();
                    bits = lector.ReadUInt16();

                    // WAVE_FORMAT_EXTENSIBLE: el formato real está al inicio del SubFormat.
                    if (formato == 0xFFFE && tamano >= 40)
                    {
                        lector.ReadBytes(8);
                        formato = lector.ReadUInt16();
                    }
                }
                else if (id == "data")
                {
                    pcm = lector.ReadBytes((int)Math.Min(tamano, flujo.Length - flujo.Position));
                }

                if (siguiente > flujo.Length) break;
                flujo.Position = siguiente;
            }

            bool esPcm = formato == 1 && (bits == 8 || bits == 16 || bits == 24 || bits == 32);
            bool esFlotante = formato == 3 && bits == 32;
            if (pcm == null || canales < 1 || frecuencia < 4000 || frecuencia > 384000 || !(esPcm || esFlotante))
                throw new InvalidDataException("Formato WAV no admitido (usa PCM o flotante de 32 bits).");

            int bytesMuestra = bits / 8;
            int bytesFrame = bytesMuestra * canales;
            int framesOrigen = pcm.Length / bytesFrame;
            if (framesOrigen == 0) throw new InvalidDataException("El archivo no contiene audio.");

            int framesDestino = (int)((long)framesOrigen * MezcladorAudio.FrecuenciaMuestreo / frecuencia);
            short[] salida = new short[framesDestino * MezcladorAudio.Canales];

            for (int i = 0; i < framesDestino; i++)
            {
                // Remuestreo lineal.
                double posicion = (double)i * frecuencia / MezcladorAudio.FrecuenciaMuestreo;
                int a = Math.Min((int)posicion, framesOrigen - 1);
                int b = Math.Min(a + 1, framesOrigen - 1);
                float t = (float)(posicion - a);

                for (int c = 0; c < MezcladorAudio.Canales; c++)
                {
                    int canal = Math.Min(c, canales - 1);
                    float va = Muestra(pcm, a * bytesFrame + canal * bytesMuestra, bits, esFlotante);
                    float vb = Muestra(pcm, b * bytesFrame + canal * bytesMuestra, bits, esFlotante);
                    float v = va + (vb - va) * t;
                    salida[i * MezcladorAudio.Canales + c] = (short)(Math.Clamp(v, -1f, 1f) * short.MaxValue);
                }
            }

            return salida;
        }

        private static float Muestra(byte[] datos, int i, int bits, bool esFlotante)
        {
            if (esFlotante)
            {
                float f = BitConverter.ToSingle(datos, i);
                return float.IsFinite(f) ? f : 0f;
            }

            return bits switch
            {
                8 => (datos[i] - 128) / 128f,
                16 => BitConverter.ToInt16(datos, i) / 32768f,
                24 => ((datos[i] << 8) | (datos[i + 1] << 16) | (datos[i + 2] << 24)) / 2147483648f,
                _ => BitConverter.ToInt32(datos, i) / 2147483648f
            };
        }

        private static string LeerEtiqueta(BinaryReader lector)
        {
            byte[] b = lector.ReadBytes(4);
            return b.Length == 4 ? System.Text.Encoding.ASCII.GetString(b) : string.Empty;
        }
    }
}
