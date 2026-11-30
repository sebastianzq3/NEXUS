using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Nexus.Core;
using Nexus.Core.Persistence;

namespace Nexus.Tests
{
    public class JsonRepositoryTests
    {
        [Test]
        public async Task CrearNoSobrescribeSinPermiso()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            DatosPartida primera = DatosPartida.Nueva("Ana", 20);
            primera.Jugador.Experiencia = 40;
            await repo.CrearAsync(primera, false);

            Assert.Equal(ResultadoGuardado.YaExiste, await repo.CrearAsync(DatosPartida.Nueva("ANA", 30), false), "duplicado");
            Assert.Equal(40, (await repo.CargarAsync("Ana")).Jugador.Experiencia, "progreso conservado");

            Assert.Equal(ResultadoGuardado.Guardado, await repo.CrearAsync(DatosPartida.Nueva("Ana", 30), true), "reemplazo");
            Assert.Equal(1, (await repo.ListarAsync()).Count, "un solo perfil");
        }

        [Test]
        public async Task NombresQueCompartenArchivoSeDetectan()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            await repo.CrearAsync(DatosPartida.Nueva("a/b", 20), false);

            Assert.Equal("a/b", await repo.BuscarExistenteAsync("a_b"), "colisión de archivo");
            Assert.Equal(ResultadoGuardado.YaExiste, await repo.CrearAsync(DatosPartida.Nueva("a_b", 20), false), "no debe pisarlo");
        }

        [Test]
        public async Task GuardarNoResucitaUnPerfilEliminado()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            DatosPartida p = DatosPartida.Nueva("Ana", 20);
            await repo.CrearAsync(p, false);
            p.Revision++;
            await repo.GuardarAsync(p);

            Assert.True(await repo.EliminarAsync("Ana"), "no se eliminó");
            p.Revision++;
            Assert.Equal(ResultadoGuardado.NoExiste, await repo.GuardarAsync(p), "guardado tras purga");
            Assert.Equal(0, Directory.GetFiles(carpeta.Ruta).Length, "quedaron archivos");
        }

        [Test]
        public async Task UnaRevisionAntiguaNoPisaALaNueva()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            DatosPartida p = DatosPartida.Nueva("Ana", 20);
            p.Revision = 5;
            await repo.CrearAsync(p, false);

            DatosPartida antigua = GameSerializer.Clonar(p);
            antigua.Revision = 4;
            Assert.Equal(ResultadoGuardado.Obsoleto, await repo.GuardarAsync(antigua), "revisión antigua");
        }

        [Test]
        public async Task UnArchivoDañadoSeRecuperaDelRespaldo()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            DatosPartida p = DatosPartida.Nueva("Ana", 20);
            await repo.CrearAsync(p, false);
            p.Revision++;
            p.Jugador.Restos = 7;
            await repo.GuardarAsync(p);
            p.Revision++;
            await repo.GuardarAsync(p);

            File.WriteAllText(Path.Combine(carpeta.Ruta, "Ana.json"), "{ cortado");
            Assert.Equal(7, (await repo.CargarAsync("Ana")).Jugador.Restos, "respaldo");

            p.Revision++;
            Assert.Equal(ResultadoGuardado.Guardado, await repo.GuardarAsync(p), "debe poder repararse");
        }

        [Test]
        public async Task LosArchivosIlegiblesSeListanComoDañados()
        {
            using TempFolder carpeta = new TempFolder();
            JsonGameRepository repo = new JsonGameRepository(carpeta.Ruta);
            string roto = Path.Combine(carpeta.Ruta, "roto.json");
            File.WriteAllText(roto, "no es json");

            ResumenPerfil perfil = (await repo.ListarAsync()).Single();
            Assert.True(perfil.Dañado, "no se marcó como dañado");
            repo.EliminarArchivo(perfil.Archivo);
            Assert.True(!File.Exists(roto), "no se eliminó");
        }
    }

    public class SaveCoordinatorTests
    {
        /// <summary>Almacén simulado: puede tardar, fallar o quedarse esperando.</summary>
        private sealed class AlmacenFalso : IGameRepository
        {
            public readonly List<long> Guardadas = new List<long>();
            public int Fallos;
            public TaskCompletionSource Bloqueo;
            public ResultadoGuardado Respuesta = ResultadoGuardado.Guardado;

            public string Origen => "Falso";
            public string Clave => "falso";

            public async Task<ResultadoGuardado> GuardarAsync(DatosPartida partida, CancellationToken cancelacion = default)
            {
                if (Bloqueo != null) await Bloqueo.Task;
                if (Fallos > 0)
                {
                    Fallos--;
                    throw new IOException("servidor no disponible");
                }
                lock (Guardadas) Guardadas.Add(partida.Revision);
                return Respuesta;
            }

            public Task<List<ResumenPerfil>> ListarAsync(CancellationToken c = default) => Task.FromResult(new List<ResumenPerfil>());
            public Task<DatosPartida> CargarAsync(string n, CancellationToken c = default) => Task.FromResult<DatosPartida>(null);
            public Task<ResultadoGuardado> CrearAsync(DatosPartida p, bool r, CancellationToken c = default) => Task.FromResult(ResultadoGuardado.Guardado);
            public Task<bool> EliminarAsync(string n, CancellationToken c = default) => Task.FromResult(true);
            public Task<string> BuscarExistenteAsync(string n, CancellationToken c = default) => Task.FromResult<string>(null);
        }

        private static readonly TimeSpan Limite = TimeSpan.FromSeconds(10);

        private static SaveCoordinator Crear(TempFolder carpeta, List<AvisoGuardado> avisos)
        {
            SaveCoordinator c = new SaveCoordinator(carpeta.Ruta, TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(40));
            c.Aviso += a => { lock (avisos) avisos.Add(a); };
            return c;
        }

        [Test]
        public async Task EncolarNoEsperaAlAlmacen()
        {
            using TempFolder carpeta = new TempFolder();
            var avisos = new List<AvisoGuardado>();
            SaveCoordinator c = Crear(carpeta, avisos);
            AlmacenFalso repo = new AlmacenFalso { Bloqueo = new TaskCompletionSource() };
            DatosPartida p = DatosPartida.Nueva("Ana", 20);

            Stopwatch reloj = Stopwatch.StartNew();
            c.Encolar(repo, p);
            Assert.True(reloj.ElapsedMilliseconds < 500, $"Encolar tardó {reloj.ElapsedMilliseconds} ms");
            Assert.True(!await c.EsperarAsync(TimeSpan.FromMilliseconds(200)), "no podía haber terminado");
            Assert.True(await c.LeerPendienteAsync(repo, "Ana") != null, "falta la copia local");

            repo.Bloqueo.SetResult();
            Assert.True(await c.EsperarAsync(Limite), "no terminó");
            Assert.True(await c.LeerPendienteAsync(repo, "Ana") == null, "la copia debía retirarse");
        }

        [Test]
        public async Task VariasVersionesSeAgrupanYGanaLaUltima()
        {
            using TempFolder carpeta = new TempFolder();
            SaveCoordinator c = Crear(carpeta, new List<AvisoGuardado>());
            AlmacenFalso repo = new AlmacenFalso { Bloqueo = new TaskCompletionSource() };
            DatosPartida p = DatosPartida.Nueva("Ana", 20);

            for (int i = 1; i <= 50; i++)
            {
                p.Revision = i;
                c.Encolar(repo, p);
            }
            repo.Bloqueo.SetResult();
            await c.EsperarAsync(Limite);

            Assert.True(repo.Guardadas.Count <= 2, $"se enviaron {repo.Guardadas.Count} versiones");
            Assert.Equal(50L, repo.Guardadas.Last(), "última versión");
        }

        [Test]
        public async Task UnFalloPasajeroSeReintenta()
        {
            using TempFolder carpeta = new TempFolder();
            var avisos = new List<AvisoGuardado>();
            SaveCoordinator c = Crear(carpeta, avisos);
            AlmacenFalso repo = new AlmacenFalso { Fallos = 2 };

            c.Encolar(repo, DatosPartida.Nueva("Ana", 20));
            await c.EsperarAsync(Limite);

            Assert.Equal(1, repo.Guardadas.Count, "debía guardarse al tercer intento");
            Assert.Equal(TipoAviso.Guardado, avisos.Single().Tipo, "aviso");
        }

        [Test]
        public async Task SinAlmacenQuedaLaCopiaYLuegoSeSincroniza()
        {
            using TempFolder carpeta = new TempFolder();
            var avisos = new List<AvisoGuardado>();
            SaveCoordinator c = Crear(carpeta, avisos);
            AlmacenFalso repo = new AlmacenFalso { Fallos = 3 };
            DatosPartida p = DatosPartida.Nueva("Ana", 20);
            p.Jugador.Restos = 4;

            c.Encolar(repo, p);
            await c.EsperarAsync(Limite);
            Assert.Equal(TipoAviso.Pendiente, avisos.Single().Tipo, "aviso");

            // Otra sesión del juego encuentra la copia y la envía.
            SaveCoordinator otra = Crear(carpeta, avisos);
            Assert.Equal(4, (await otra.LeerPendienteAsync(repo, "Ana")).Jugador.Restos, "copia local");
            Assert.Equal(1, await otra.SincronizarPendientesAsync(repo), "pendientes");
            await otra.EsperarAsync(Limite);
            Assert.Equal(1, repo.Guardadas.Count, "sincronizada");
            Assert.True(await otra.LeerPendienteAsync(repo, "Ana") == null, "copia retirada");
        }

        [Test]
        public async Task DescartarCancelaLosGuardadosDeUnPerfil()
        {
            using TempFolder carpeta = new TempFolder();
            SaveCoordinator c = Crear(carpeta, new List<AvisoGuardado>());
            AlmacenFalso repo = new AlmacenFalso { Bloqueo = new TaskCompletionSource() };
            DatosPartida ocupa = DatosPartida.Nueva("Otro", 20);
            DatosPartida purgada = DatosPartida.Nueva("Ana", 20);
            purgada.Revision = 99;

            c.Encolar(repo, ocupa);
            c.Encolar(repo, purgada);
            await c.DescartarAsync(repo, "Ana", TimeSpan.Zero);
            repo.Bloqueo.SetResult();
            await c.EsperarAsync(Limite);

            Assert.True(!repo.Guardadas.Contains(99L), "el perfil purgado se envió");
            Assert.True(await c.LeerPendienteAsync(repo, "Ana") == null, "quedó una copia");
        }

        [Test]
        public async Task UnRechazoRetiraLaCopiaEInforma()
        {
            using TempFolder carpeta = new TempFolder();
            var avisos = new List<AvisoGuardado>();
            SaveCoordinator c = Crear(carpeta, avisos);
            AlmacenFalso repo = new AlmacenFalso { Respuesta = ResultadoGuardado.NoExiste };

            c.Encolar(repo, DatosPartida.Nueva("Ana", 20));
            await c.EsperarAsync(Limite);

            Assert.Equal(TipoAviso.Descartado, avisos.Single().Tipo, "aviso");
            Assert.True(await c.LeerPendienteAsync(repo, "Ana") == null, "copia retirada");
        }
    }
}
