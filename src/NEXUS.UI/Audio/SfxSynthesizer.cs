using System;

namespace Nexus.UI.Audio
{
    /// <summary>
    /// Genera efectos PCM en memoria para los eventos que no tienen archivo en Assets/Audio.
    /// </summary>
    internal static class SfxSynthesizer
    {
        private enum Onda { Seno, Cuadrada, Triangulo, Sierra, Ruido }

        /// <summary>Segmento de sonido: inicio y duración en segundos, barrido de frecuencia y amplitud.</summary>
        private readonly record struct Nota(float Inicio, float Duracion, float FrecuenciaInicial, float FrecuenciaFinal, Onda Forma, float Amplitud);

        private static Nota N(float inicio, float duracion, float f0, float f1, Onda forma, float amplitud)
            => new Nota(inicio, duracion, f0, f1, forma, amplitud);

        public static short[] Generar(NexusSound sonido) => Renderizar(Partitura(sonido), (int)sonido + 7);

        private static Nota[] Partitura(NexusSound sonido) => sonido switch
        {
            NexusSound.Click => new[] { N(0f, .045f, 900, 650, Onda.Cuadrada, .16f) },
            NexusSound.Hover => new[] { N(0f, .028f, 1500, 1650, Onda.Seno, .07f) },
            NexusSound.Step => new[] { N(0f, .030f, 2600, 1800, Onda.Ruido, .05f), N(0f, .045f, 150, 90, Onda.Triangulo, .13f) },
            NexusSound.PickupScrap => new[] { N(0f, .06f, 520, 520, Onda.Cuadrada, .15f), N(.05f, .09f, 780, 780, Onda.Cuadrada, .15f) },
            NexusSound.PickupFragment => new[] { N(0f, .09f, 660, 660, Onda.Seno, .25f), N(.07f, .09f, 990, 990, Onda.Seno, .25f), N(.14f, .18f, 1320, 1320, Onda.Seno, .25f) },
            NexusSound.PickupCore => new[] { N(0f, .24f, 300, 1200, Onda.Sierra, .11f), N(.04f, .26f, 600, 1800, Onda.Seno, .20f) },
            NexusSound.PickupHealth => new[] { N(0f, .10f, 523, 523, Onda.Seno, .25f), N(.08f, .10f, 659, 659, Onda.Seno, .25f), N(.16f, .22f, 784, 784, Onda.Seno, .25f) },
            NexusSound.Event => new[] { N(0f, .09f, 400, 880, Onda.Triangulo, .25f), N(.09f, .12f, 880, 440, Onda.Triangulo, .25f) },
            NexusSound.ModalOpen => new[] { N(0f, .10f, 300, 720, Onda.Seno, .18f) },
            NexusSound.ModalClose => new[] { N(0f, .10f, 720, 300, Onda.Seno, .15f) },
            NexusSound.ExplorationMode => new[] { N(0f, .28f, 180, 540, Onda.Sierra, .12f), N(.18f, .22f, 540, 810, Onda.Cuadrada, .10f) },
            NexusSound.CampMode => new[] { N(0f, .14f, 620, 420, Onda.Triangulo, .22f), N(.12f, .24f, 420, 262, Onda.Triangulo, .22f) },
            NexusSound.LightAttack => new[] { N(0f, .08f, 7000, 3000, Onda.Ruido, .18f), N(0f, .10f, 640, 220, Onda.Cuadrada, .12f) },
            NexusSound.HeavyAttack => new[] { N(0f, .24f, 2200, 500, Onda.Ruido, .26f), N(0f, .32f, 230, 45, Onda.Sierra, .30f) },
            NexusSound.Block => new[] { N(0f, .07f, 1250, 1180, Onda.Cuadrada, .14f), N(0f, .22f, 240, 220, Onda.Triangulo, .28f) },
            NexusSound.Hit => new[] { N(0f, .15f, 1100, 300, Onda.Ruido, .28f), N(0f, .24f, 130, 40, Onda.Seno, .50f) },
            NexusSound.Victory => new[] { N(0f, .10f, 523, 523, Onda.Cuadrada, .13f), N(.09f, .10f, 659, 659, Onda.Cuadrada, .13f), N(.18f, .10f, 784, 784, Onda.Cuadrada, .13f), N(.27f, .30f, 1047, 1047, Onda.Cuadrada, .13f) },
            NexusSound.Escape => new[] { N(0f, .28f, 950, 220, Onda.Seno, .22f), N(0f, .18f, 5000, 1500, Onda.Ruido, .08f) },
            NexusSound.Defeat => new[] { N(0f, .90f, 320, 55, Onda.Sierra, .22f), N(.10f, .80f, 160, 40, Onda.Triangulo, .28f) },
            NexusSound.TriviaStart => new[] { N(0f, .09f, 700, 700, Onda.Seno, .22f), N(.11f, .14f, 1050, 1050, Onda.Seno, .22f) },
            NexusSound.TriviaCorrect => new[] { N(0f, .12f, 784, 784, Onda.Seno, .28f), N(.10f, .28f, 1175, 1175, Onda.Seno, .28f) },
            NexusSound.TriviaWrong => new[] { N(0f, .14f, 220, 210, Onda.Cuadrada, .17f), N(.15f, .26f, 165, 140, Onda.Cuadrada, .17f) },
            NexusSound.TriviaTimeout => new[] { N(0f, .10f, 330, 330, Onda.Cuadrada, .16f), N(.14f, .10f, 330, 330, Onda.Cuadrada, .16f), N(.28f, .30f, 220, 180, Onda.Cuadrada, .16f) },
            NexusSound.IrisAlert => new[] { N(0f, .22f, 880, 440, Onda.Sierra, .18f), N(.26f, .22f, 880, 440, Onda.Sierra, .18f), N(.52f, .34f, 760, 300, Onda.Sierra, .18f) },
            NexusSound.Extraction => new[] { N(0f, .70f, 120, 960, Onda.Sierra, .10f), N(.20f, .16f, 523, 523, Onda.Seno, .22f), N(.34f, .16f, 784, 784, Onda.Seno, .22f), N(.48f, .55f, 1047, 1047, Onda.Seno, .24f) },
            NexusSound.Save => new[] { N(0f, .06f, 1000, 1000, Onda.Seno, .15f), N(.08f, .10f, 1500, 1500, Onda.Seno, .15f) },
            NexusSound.Error => new[] { N(0f, .16f, 165, 140, Onda.Cuadrada, .14f) },
            NexusSound.Startup => new[] { N(0f, 1.10f, 110, 440, Onda.Triangulo, .22f), N(.45f, .90f, 440, 880, Onda.Seno, .16f), N(1.00f, .55f, 1320, 1320, Onda.Seno, .10f) },
            _ => Array.Empty<Nota>()
        };

        private static short[] Renderizar(Nota[] notas, int semilla)
        {
            const int frecuencia = AudioMixer.FrecuenciaMuestreo;

            float total = 0f;
            foreach (Nota n in notas)
                total = Math.Max(total, n.Inicio + n.Duracion);

            float[] mono = new float[(int)(total * frecuencia) + 1];
            Random rnd = new Random(semilla);

            foreach (Nota n in notas)
            {
                int inicio = (int)(n.Inicio * frecuencia);
                int largo = (int)(n.Duracion * frecuencia);
                double fase = 0;
                float ruido = 0f;
                double siguienteRuido = 0;

                for (int i = 0; i < largo && inicio + i < mono.Length; i++)
                {
                    float t = (float)i / largo;
                    float f = n.FrecuenciaInicial + (n.FrecuenciaFinal - n.FrecuenciaInicial) * t;
                    fase += f / frecuencia;
                    double ciclo = fase - Math.Floor(fase);

                    float v;
                    switch (n.Forma)
                    {
                        case Onda.Seno: v = (float)Math.Sin(ciclo * Math.PI * 2); break;
                        case Onda.Cuadrada: v = ciclo < 0.5 ? 1f : -1f; break;
                        case Onda.Triangulo: v = (float)(1.0 - 4.0 * Math.Abs(ciclo - 0.5)); break;
                        case Onda.Sierra: v = (float)(2.0 * ciclo - 1.0); break;
                        default:
                            // Ruido retenido: la frecuencia controla su "brillo".
                            if (fase >= siguienteRuido)
                            {
                                ruido = (float)(rnd.NextDouble() * 2.0 - 1.0);
                                siguienteRuido = Math.Floor(fase) + 1;
                            }
                            v = ruido;
                            break;
                    }

                    // Envolvente: ataque de 4 ms (sin chasquidos) y caída progresiva.
                    float ataque = Math.Min(1f, i / (frecuencia * 0.004f));
                    float caida = (float)Math.Pow(1f - t, 1.4);
                    mono[inicio + i] += v * n.Amplitud * ataque * caida;
                }
            }

            short[] estereo = new short[mono.Length * AudioMixer.Canales];
            for (int i = 0; i < mono.Length; i++)
            {
                short s = (short)(Math.Clamp(mono[i], -1f, 1f) * short.MaxValue);
                estereo[i * 2] = s;
                estereo[i * 2 + 1] = s;
            }
            return estereo;
        }
    }
}
