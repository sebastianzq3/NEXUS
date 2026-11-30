using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Interfaz.Audio
{
    /// <summary>
    /// Eventos sonoros del juego. El nombre de archivo en Assets/Audio es el nombre
    /// del evento en minúsculas y separado por guiones bajos (AtaqueLigero → ataque_ligero.wav).
    /// </summary>
    public enum SonidoNexus
    {
        Clic,
        Hover,
        Paso,
        RecogerRestos,
        RecogerFragmento,
        RecogerNucleo,
        RecogerSalud,
        Evento,
        ModalAbrir,
        ModalCerrar,
        ModoExploracion,
        ModoCampamento,
        AtaqueLigero,
        AtaquePesado,
        Bloqueo,
        Impacto,
        Victoria,
        Huida,
        Derrota,
        TriviaInicio,
        TriviaCorrecta,
        TriviaIncorrecta,
        TriviaTiempo,
        AlertaIris,
        Extraccion,
        Guardado,
        Error,
        Arranque
    }

    /// <summary>
    /// Servicio de audio desacoplado de la interfaz. Prioriza los archivos de Assets/Audio
    /// (.wav y luego .mp3) y, si no existen, genera el sonido en memoria.
    /// Nunca bloquea el hilo de UI y cualquier fallo de audio deja el juego en silencio.
    /// </summary>
    public sealed class NexusAudioService : IDisposable
    {
        private sealed class Preferencias
        {
            public double Volumen { get; set; } = 0.7;
            public bool Silenciado { get; set; }
        }

        private static NexusAudioService actual;

        /// <summary>Instancia compartida por la aplicación (se usa solo desde el hilo de UI).</summary>
        public static NexusAudioService Actual => actual ??= new NexusAudioService(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Audio"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXUS", "audio.json"));

        private readonly string rutaPreferencias;
        private readonly Preferencias preferencias;
        private readonly Dictionary<SonidoNexus, Lazy<short[]>> clips = new Dictionary<SonidoNexus, Lazy<short[]>>();
        private readonly Dictionary<SonidoNexus, string> archivosMp3 = new Dictionary<SonidoNexus, string>();
        private readonly Dictionary<SonidoNexus, long> ultimaReproduccion = new Dictionary<SonidoNexus, long>();
        private readonly MezcladorAudio mezclador;
        private ReproductorMp3 reproductorMp3;
        private bool liberado;

        /// <summary>Se dispara al cambiar el volumen o el silencio.</summary>
        public event EventHandler PreferenciasCambiadas;

        public NexusAudioService(string carpetaAudio, string rutaPreferencias)
        {
            this.rutaPreferencias = rutaPreferencias;
            preferencias = LeerPreferencias(rutaPreferencias);

            foreach (SonidoNexus sonido in Enum.GetValues<SonidoNexus>())
            {
                SonidoNexus s = sonido;
                string baseRuta = Path.Combine(carpetaAudio, NombreArchivo(s));
                string wav = baseRuta + ".wav";
                string mp3 = baseRuta + ".mp3";

                if (!File.Exists(wav) && File.Exists(mp3))
                    archivosMp3[s] = mp3;

                clips[s] = new Lazy<short[]>(() => CargarClip(s, wav));
            }

            mezclador = new MezcladorAudio();
            AplicarVolumen();

            // Precarga en segundo plano para que la primera reproducción no tenga retardo.
            Task.Run(() =>
            {
                foreach (Lazy<short[]> clip in clips.Values)
                    _ = clip.Value;
            });
        }

        /// <summary>Volumen general entre 0 y 1.</summary>
        public double Volumen
        {
            get => preferencias.Volumen;
            set
            {
                double nuevo = Math.Clamp(value, 0.0, 1.0);
                if (Math.Abs(nuevo - preferencias.Volumen) < 0.001) return;
                preferencias.Volumen = nuevo;
                AplicarVolumen();
                PreferenciasCambiadas?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool Silenciado
        {
            get => preferencias.Silenciado;
            set
            {
                if (value == preferencias.Silenciado) return;
                preferencias.Silenciado = value;
                AplicarVolumen();
                GuardarPreferencias();
                PreferenciasCambiadas?.Invoke(this, EventArgs.Empty);
            }
        }

        public static string NombreArchivo(SonidoNexus sonido)
        {
            string nombre = sonido.ToString();
            StringBuilder sb = new StringBuilder(nombre.Length + 4);
            for (int i = 0; i < nombre.Length; i++)
            {
                if (i > 0 && char.IsUpper(nombre[i])) sb.Append('_');
                sb.Append(char.ToLowerInvariant(nombre[i]));
            }
            return sb.ToString();
        }

        /// <param name="sonido">Evento a reproducir.</param>
        /// <param name="retardoMs">Retardo opcional para encadenar efectos (solo WAV y sintéticos).</param>
        public void Reproducir(SonidoNexus sonido, int retardoMs = 0)
        {
            if (liberado || preferencias.Silenciado) return;

            // Anti-saturación: ignora repeticiones demasiado seguidas del mismo efecto.
            long ahora = Environment.TickCount64;
            int intervalo = sonido == SonidoNexus.Paso ? 90 : sonido == SonidoNexus.Hover ? 70 : 35;
            if (ultimaReproduccion.TryGetValue(sonido, out long anterior) && ahora - anterior < intervalo) return;
            ultimaReproduccion[sonido] = ahora;

            if (archivosMp3.TryGetValue(sonido, out string mp3))
            {
                reproductorMp3 ??= new ReproductorMp3();
                reproductorMp3.Reproducir(mp3, VolumenEfectivo);
                return;
            }

            mezclador.Reproducir(clips[sonido], retardoMs);
        }

        public void GuardarPreferencias()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(rutaPreferencias));
                File.WriteAllText(rutaPreferencias, JsonSerializer.Serialize(preferencias));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Las preferencias de audio son opcionales: no interrumpen el juego.
            }
        }

        public void Dispose()
        {
            if (liberado) return;
            liberado = true;
            GuardarPreferencias();
            mezclador.Dispose();
            reproductorMp3?.Dispose();
        }

        private float VolumenEfectivo => preferencias.Silenciado ? 0f : (float)preferencias.Volumen;

        private void AplicarVolumen()
        {
            // Curva cuadrática: el control se percibe más uniforme al oído.
            mezclador.Ganancia = VolumenEfectivo * VolumenEfectivo;
            reproductorMp3?.FijarVolumen(VolumenEfectivo);
        }

        private static short[] CargarClip(SonidoNexus sonido, string rutaWav)
        {
            if (File.Exists(rutaWav))
            {
                try
                {
                    return LectorWav.Leer(rutaWav);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is InvalidDataException)
                {
                    System.Diagnostics.Debug.WriteLine($"Audio '{rutaWav}' no válido, se usa el sintético: {ex.Message}");
                }
            }
            return SintetizadorSfx.Generar(sonido);
        }

        private static Preferencias LeerPreferencias(string ruta)
        {
            try
            {
                if (File.Exists(ruta))
                {
                    Preferencias leidas = JsonSerializer.Deserialize<Preferencias>(File.ReadAllText(ruta));
                    if (leidas != null)
                    {
                        leidas.Volumen = Math.Clamp(leidas.Volumen, 0.0, 1.0);
                        return leidas;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                // Archivo ilegible: se usan los valores por defecto.
            }
            return new Preferencias();
        }
    }
}
