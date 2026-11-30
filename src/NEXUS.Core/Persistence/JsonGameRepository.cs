using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Core.Persistence
{
    /// <summary>Un archivo JSON por explorador, con respaldo de la versión anterior.</summary>
    public sealed class JsonGameRepository : IGameRepository
    {
        private readonly string carpeta;
        private readonly SemaphoreSlim turno = new SemaphoreSlim(1, 1);

        public JsonGameRepository(string carpeta)
        {
            this.carpeta = carpeta;
            Directory.CreateDirectory(carpeta);
        }

        public string Carpeta => carpeta;

        public string Origen => "JSON Local";

        public string Clave => "json";

        private IEnumerable<string> Archivos()
            => Directory.Exists(carpeta)
                ? Directory.GetFiles(carpeta, "*.json").OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
                : Enumerable.Empty<string>();

        private string RutaNueva(string nombre) => Path.Combine(carpeta, ReglasNombre.NombreDeArchivo(nombre) + ".json");

        /// <summary>Lee un archivo y, si está dañado, recurre a su respaldo.</summary>
        private static async Task<DatosPartida> LeerConRespaldoAsync(string ruta, CancellationToken cancelacion)
            => await GameSerializer.LeerArchivoAsync(ruta, cancelacion).ConfigureAwait(false)
               ?? await GameSerializer.LeerArchivoAsync(ruta + ".bak", cancelacion).ConfigureAwait(false);

        /// <summary>Archivo que contiene al explorador, aunque su nombre de archivo sea distinto.</summary>
        private async Task<(string Ruta, DatosPartida Partida)> LocalizarAsync(string nombre, CancellationToken cancelacion)
        {
            string esperada = RutaNueva(nombre);
            foreach (string ruta in Archivos().OrderBy(a => string.Equals(a, esperada, StringComparison.OrdinalIgnoreCase) ? 0 : 1))
            {
                DatosPartida partida = await LeerConRespaldoAsync(ruta, cancelacion).ConfigureAwait(false);
                if (partida != null && ReglasNombre.SonIguales(partida.Jugador.Nombre, nombre))
                    return (ruta, partida);
            }
            return (null, null);
        }

        public async Task<List<ResumenPerfil>> ListarAsync(CancellationToken cancelacion = default)
        {
            var perfiles = new List<(DateTime Fecha, ResumenPerfil Perfil)>();
            foreach (string ruta in Archivos())
            {
                DatosPartida p = await LeerConRespaldoAsync(ruta, cancelacion).ConfigureAwait(false);
                ResumenPerfil perfil = p == null
                    ? new ResumenPerfil { Nombre = Path.GetFileName(ruta), Archivo = ruta, Dañado = true }
                    : new ResumenPerfil
                    {
                        Nombre = p.Jugador.Nombre,
                        Edad = p.Jugador.Edad,
                        Nivel = p.Jugador.Nivel,
                        Experiencia = p.Jugador.Experiencia,
                        Vida = p.Jugador.Vida,
                        VidaMax = p.Jugador.VidaMax,
                        Energia = p.Jugador.Energia,
                        EnergiaMax = p.Jugador.EnergiaMax,
                        Realidad = p.RealidadActual.Nombre,
                        Estabilidad = p.RealidadActual.Estabilidad,
                        Archivo = ruta
                    };
                perfiles.Add((File.GetLastWriteTimeUtc(ruta), perfil));
            }

            // Igual que en SQL Server: primero lo jugado más recientemente.
            return perfiles.OrderByDescending(x => x.Fecha).Select(x => x.Perfil).ToList();
        }

        public async Task<DatosPartida> CargarAsync(string nombre, CancellationToken cancelacion = default)
            => (await LocalizarAsync(nombre, cancelacion).ConfigureAwait(false)).Partida;

        public async Task<string> BuscarExistenteAsync(string nombre, CancellationToken cancelacion = default)
        {
            var (_, partida) = await LocalizarAsync(nombre, cancelacion).ConfigureAwait(false);
            if (partida != null) return partida.Jugador.Nombre;

            // Dos nombres distintos pueden producir el mismo archivo ("a/b" y "a_b").
            string ruta = RutaNueva(nombre);
            if (!File.Exists(ruta)) return null;
            DatosPartida otra = await LeerConRespaldoAsync(ruta, cancelacion).ConfigureAwait(false);
            return otra?.Jugador.Nombre ?? Path.GetFileName(ruta);
        }

        public async Task<ResultadoGuardado> CrearAsync(DatosPartida partida, bool reemplazar, CancellationToken cancelacion = default)
        {
            await turno.WaitAsync(cancelacion).ConfigureAwait(false);
            try
            {
                string nombre = partida.Jugador.Nombre;
                string existente = await BuscarExistenteAsync(nombre, cancelacion).ConfigureAwait(false);
                if (existente != null && !reemplazar) return ResultadoGuardado.YaExiste;

                var (anterior, _) = await LocalizarAsync(nombre, cancelacion).ConfigureAwait(false);
                if (anterior != null) Borrar(anterior);

                string ruta = RutaNueva(nombre);
                Borrar(ruta);
                GameSerializer.GuardarArchivo(ruta, GameSerializer.Escribir(partida));
                return ResultadoGuardado.Guardado;
            }
            finally
            {
                turno.Release();
            }
        }

        public async Task<ResultadoGuardado> GuardarAsync(DatosPartida partida, CancellationToken cancelacion = default)
        {
            await turno.WaitAsync(cancelacion).ConfigureAwait(false);
            try
            {
                var (ruta, actual) = await LocalizarAsync(partida.Jugador.Nombre, cancelacion).ConfigureAwait(false);
                if (ruta == null) return ResultadoGuardado.NoExiste;
                if (actual.Revision > partida.Revision) return ResultadoGuardado.Obsoleto;

                // Si el archivo principal está dañado se conserva el respaldo bueno.
                bool principalSano = await GameSerializer.LeerArchivoAsync(ruta, cancelacion).ConfigureAwait(false) != null;
                GameSerializer.GuardarArchivo(ruta, GameSerializer.Escribir(partida), principalSano);
                return ResultadoGuardado.Guardado;
            }
            finally
            {
                turno.Release();
            }
        }

        public async Task<bool> EliminarAsync(string nombre, CancellationToken cancelacion = default)
        {
            await turno.WaitAsync(cancelacion).ConfigureAwait(false);
            try
            {
                var (ruta, _) = await LocalizarAsync(nombre, cancelacion).ConfigureAwait(false);
                if (ruta == null) return false;
                Borrar(ruta);
                return true;
            }
            finally
            {
                turno.Release();
            }
        }

        /// <summary>Elimina un registro ilegible a partir de su archivo.</summary>
        public void EliminarArchivo(string ruta)
        {
            if (string.Equals(Path.GetDirectoryName(Path.GetFullPath(ruta)), Path.GetFullPath(carpeta), StringComparison.OrdinalIgnoreCase))
                Borrar(ruta);
        }

        private static void Borrar(string ruta)
        {
            File.Delete(ruta);
            File.Delete(ruta + ".bak");
            File.Delete(ruta + ".tmp");
        }
    }
}
