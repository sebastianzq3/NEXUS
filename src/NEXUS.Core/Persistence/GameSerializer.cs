using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Core.Persistence
{
    /// <summary>Lectura, escritura segura y copia de partidas en formato JSON.</summary>
    public static class GameSerializer
    {
        private static readonly JsonSerializerOptions opciones = new JsonSerializerOptions { WriteIndented = true };

        public static string Escribir(DatosPartida partida) => JsonSerializer.Serialize(partida, opciones);

        /// <summary>Devuelve null si el texto no contiene una partida utilizable.</summary>
        public static DatosPartida Leer(string json)
        {
            try
            {
                DatosPartida partida = JsonSerializer.Deserialize<DatosPartida>(json, opciones);
                if (partida == null || !partida.EsUtilizable) return null;
                partida.Normalizar();
                return partida;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Copia independiente: lo que se guarda no cambia mientras el juego continúa.</summary>
        public static DatosPartida Clonar(DatosPartida partida) => Leer(Escribir(partida));

        /// <summary>
        /// Escribe en un archivo temporal y lo intercambia con el definitivo, de modo que
        /// un corte a mitad de escritura no deja la partida dañada.
        /// </summary>
        public static void GuardarArchivo(string ruta, string contenido, bool conRespaldo = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            string temporal = ruta + ".tmp";
            File.WriteAllText(temporal, contenido, new UTF8Encoding(false));

            if (conRespaldo && File.Exists(ruta))
                File.Replace(temporal, ruta, ruta + ".bak", true);
            else
                File.Move(temporal, ruta, true);
        }

        public static async Task<DatosPartida> LeerArchivoAsync(string ruta, CancellationToken cancelacion = default)
            => File.Exists(ruta) ? Leer(await File.ReadAllTextAsync(ruta, cancelacion).ConfigureAwait(false)) : null;
    }
}
