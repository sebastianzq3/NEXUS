using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Core.Persistence
{
    public enum TipoAviso
    {
        /// <summary>Se guardó correctamente.</summary>
        Guardado,
        /// <summary>No se pudo guardar; queda una copia local para sincronizar.</summary>
        Pendiente,
        /// <summary>El almacén rechazó la copia (más antigua o perfil eliminado).</summary>
        Descartado
    }

    public sealed record AvisoGuardado(TipoAviso Tipo, string Nombre, string Detalle);

    /// <summary>
    /// Guarda en segundo plano para que la interfaz nunca espere al almacén.
    /// <list type="bullet">
    /// <item>Antes de enviar, cada partida queda copiada en disco como pendiente.</item>
    /// <item>Si llegan varias versiones de un perfil, solo se envía la última.</item>
    /// <item>Los fallos se reintentan; si persisten, la copia pendiente se conserva.</item>
    /// </list>
    /// </summary>
    public sealed class SaveCoordinator
    {
        private sealed class Trabajo
        {
            public IGameRepository Repositorio;
            public DatosPartida Partida;
        }

        private readonly string carpetaPendientes;
        private readonly TimeSpan[] esperas;
        private readonly object candado = new object();
        private readonly Dictionary<string, Trabajo> cola = new Dictionary<string, Trabajo>();
        private readonly LinkedList<string> orden = new LinkedList<string>();
        private readonly Dictionary<string, long> ultimaRevision = new Dictionary<string, long>();
        private string enCurso;
        private Task trabajador = Task.CompletedTask;
        private bool activo;

        /// <summary>Se emite desde un hilo secundario.</summary>
        public event Action<AvisoGuardado> Aviso;

        public SaveCoordinator(string carpetaPendientes, params TimeSpan[] reintentos)
        {
            this.carpetaPendientes = carpetaPendientes;
            esperas = reintentos.Length > 0 ? reintentos : new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(3) };
        }

        public bool HayTrabajo
        {
            get { lock (candado) return activo; }
        }

        private static string Identificar(IGameRepository repositorio, string nombre)
            => repositorio.Clave + "|" + ReglasNombre.Normalizar(nombre).ToUpperInvariant();

        private string Carpeta(IGameRepository repositorio) => Path.Combine(carpetaPendientes, repositorio.Clave);

        private string RutaPendiente(IGameRepository repositorio, string nombre)
        {
            // La huella evita colisiones entre nombres que producen el mismo archivo.
            byte[] huella = SHA256.HashData(Encoding.UTF8.GetBytes(Identificar(repositorio, nombre)));
            return Path.Combine(Carpeta(repositorio), Convert.ToHexString(huella, 0, 10) + ".json");
        }

        /// <summary>Programa el guardado de una copia de la partida y regresa de inmediato.</summary>
        public void Encolar(IGameRepository repositorio, DatosPartida partida)
        {
            DatosPartida copia = GameSerializer.Clonar(partida);
            if (repositorio == null || copia == null) return;
            string id = Identificar(repositorio, copia.Jugador.Nombre);

            lock (candado)
            {
                try
                {
                    GameSerializer.GuardarArchivo(RutaPendiente(repositorio, copia.Jugador.Nombre), GameSerializer.Escribir(copia));
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    // Sin copia local se intenta igualmente el guardado definitivo.
                }

                ultimaRevision[id] = copia.Revision;
                if (!cola.ContainsKey(id)) orden.AddLast(id);
                cola[id] = new Trabajo { Repositorio = repositorio, Partida = copia };

                if (!activo)
                {
                    activo = true;
                    trabajador = Task.Run(ProcesarAsync);
                }
            }
        }

        private async Task ProcesarAsync()
        {
            while (true)
            {
                string id;
                Trabajo trabajo;
                lock (candado)
                {
                    if (orden.Count == 0)
                    {
                        activo = false;
                        enCurso = null;
                        return;
                    }
                    id = orden.First.Value;
                    orden.RemoveFirst();
                    trabajo = cola[id];
                    cola.Remove(id);
                    enCurso = id;
                }

                try
                {
                    await GuardarConReintentosAsync(id, trabajo).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Avisar(TipoAviso.Pendiente, trabajo, ex.Message);
                }
                finally
                {
                    lock (candado) enCurso = null;
                }
            }
        }

        private async Task GuardarConReintentosAsync(string id, Trabajo trabajo)
        {
            for (int intento = 0; ; intento++)
            {
                try
                {
                    ResultadoGuardado resultado = await trabajo.Repositorio.GuardarAsync(trabajo.Partida).ConfigureAwait(false);
                    RetirarPendiente(id, trabajo);
                    if (resultado == ResultadoGuardado.Guardado)
                        Avisar(TipoAviso.Guardado, trabajo, null);
                    else
                        Avisar(TipoAviso.Descartado, trabajo, resultado == ResultadoGuardado.NoExiste
                            ? "el perfil ya no existe en el almacén"
                            : "el almacén tiene una versión más reciente");
                    return;
                }
                catch (Exception ex)
                {
                    bool hayVersionNueva;
                    lock (candado) hayVersionNueva = cola.ContainsKey(id) || !ultimaRevision.ContainsKey(id);

                    // Una versión más nueva (o una purga) hace inútil insistir con esta.
                    if (hayVersionNueva) return;

                    if (intento >= esperas.Length)
                    {
                        Avisar(TipoAviso.Pendiente, trabajo, ex.Message);
                        return;
                    }
                    await Task.Delay(esperas[intento]).ConfigureAwait(false);
                }
            }
        }

        private void RetirarPendiente(string id, Trabajo trabajo)
        {
            lock (candado)
            {
                if (ultimaRevision.TryGetValue(id, out long revision) && revision == trabajo.Partida.Revision)
                    File.Delete(RutaPendiente(trabajo.Repositorio, trabajo.Partida.Jugador.Nombre));
            }
        }

        private void Avisar(TipoAviso tipo, Trabajo trabajo, string detalle)
            => Aviso?.Invoke(new AvisoGuardado(tipo, trabajo.Partida.Jugador.Nombre, detalle));

        /// <summary>Espera a que termine la cola, como máximo el tiempo indicado.</summary>
        /// <returns>true si no queda nada por procesar.</returns>
        public async Task<bool> EsperarAsync(TimeSpan limite)
        {
            Task actual;
            lock (candado) actual = trabajador;
            Task terminada = await Task.WhenAny(actual, Task.Delay(limite)).ConfigureAwait(false);
            return terminada == actual && !HayTrabajo;
        }

        /// <summary>Olvida un perfil: se usa antes de purgarlo o de reemplazarlo.</summary>
        public async Task DescartarAsync(IGameRepository repositorio, string nombre, TimeSpan limite)
        {
            string id = Identificar(repositorio, nombre);
            lock (candado)
            {
                if (cola.Remove(id)) orden.Remove(id);
                ultimaRevision.Remove(id);
                File.Delete(RutaPendiente(repositorio, nombre));
            }

            DateTime fin = DateTime.UtcNow + limite;
            while (DateTime.UtcNow < fin)
            {
                lock (candado)
                    if (enCurso != id) return;
                await Task.Delay(50).ConfigureAwait(false);
            }
        }

        /// <summary>Copia local aún sin confirmar de un perfil, o null.</summary>
        public Task<DatosPartida> LeerPendienteAsync(IGameRepository repositorio, string nombre)
            => GameSerializer.LeerArchivoAsync(RutaPendiente(repositorio, nombre));

        /// <summary>Vuelve a programar las copias que quedaron sin enviar a este almacén.</summary>
        /// <returns>Cantidad de copias programadas.</returns>
        public async Task<int> SincronizarPendientesAsync(IGameRepository repositorio)
        {
            string carpeta = Carpeta(repositorio);
            if (!Directory.Exists(carpeta)) return 0;

            var pendientes = new List<DatosPartida>();
            foreach (string archivo in Directory.GetFiles(carpeta, "*.json"))
            {
                DatosPartida partida = await GameSerializer.LeerArchivoAsync(archivo).ConfigureAwait(false);
                if (partida != null) pendientes.Add(partida);
            }

            List<DatosPartida> libres;
            lock (candado)
            {
                libres = pendientes
                    .Where(p =>
                    {
                        string id = Identificar(repositorio, p.Jugador.Nombre);
                        return id != enCurso && !cola.ContainsKey(id);
                    })
                    .ToList();
            }

            foreach (DatosPartida partida in libres)
                Encolar(repositorio, partida);
            return libres.Count;
        }
    }
}
