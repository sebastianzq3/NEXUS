using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Nexus.Core;
using Nexus.Core.Persistence;

namespace Nexus.Tests
{
    /// <summary>
    /// Pruebas contra una base creada con los scripts del proyecto. NEXUS_TEST_SQL debe
    /// apuntar a una base de PRUEBAS y a una cuenta propietaria (db_owner).
    /// Los perfiles y preguntas que se crean se eliminan al terminar.
    /// </summary>
    [RequiresSql]
    public class SqlServerTests
    {
        private static SqlSession Sesion() => new SqlSession(Program.CadenaSql);

        private static SqlGameRepository Repositorio() => new SqlGameRepository(Sesion());

        private static string NombreUnico(string base_) => $"{base_} {Guid.NewGuid().ToString("N").Substring(0, 8)}";

        private static async Task<T> EscalarAsync<T>(string sql, params (string Nombre, object Valor)[] parametros)
        {
            await using SqlConnection conexion = new SqlConnection(Program.CadenaSql);
            await conexion.OpenAsync();
            await using SqlCommand comando = new SqlCommand(sql, conexion);
            foreach (var (nombre, valor) in parametros) comando.Parameters.AddWithValue(nombre, valor);
            object resultado = await comando.ExecuteScalarAsync();
            return resultado is null or DBNull ? default : (T)Convert.ChangeType(resultado, typeof(T));
        }

        private static DatosPartida PartidaCompleta(string nombre)
        {
            DatosPartida p = DatosPartida.Nueva(nombre, 33);
            Usuario j = p.Jugador;
            j.Experiencia = 140;
            j.VidaMax = 120;
            j.Vida = 72;
            j.EnergiaMax = 12;
            j.Energia = 9;
            j.BolsaFragmentos = 2;
            j.Restos = 5;
            j.UpgradesVida = 1;
            j.UpgradesEnergia = 1;
            j.PreguntasCSharpRespondidas = 3;
            j.PreguntasCSharpAcertadas = 2;
            j.Inventario.Add(new Objeto());
            j.Observaciones.AddRange(new[] { "Pista uno con 'comillas' y tildes: áéíóú", "Pista dos" });

            p.RegistrarIncursion(ResultadoIncursion.Extraida, 3, 4);
            p.RegistrarIncursion(ResultadoIncursion.Colapso);
            p.Expedicion.Iniciar(p.RealidadActual, new Random(7));
            p.RealidadActual.RellenarEntidadesLocales(j.Nivel);
            p.Expedicion.ContadorPasos = 2;
            p.Expedicion.Progreso = 1;
            p.Expedicion.FragmentosObtenidos = 1;
            p.Expedicion.CombatePendiente = true;
            return p;
        }

        [Test]
        public async Task LaConexionVerificaElEsquema()
        {
            EstadoConexion estado = await Sesion().ComprobarAsync();
            Assert.True(estado.Correcta, estado.Mensaje);
            Assert.True(estado.PuedeAdministrarPreguntas, "la cuenta propietaria debe poder administrar");
        }

        [Test]
        public async Task UnServidorInaccesibleFallaPronto()
        {
            SqlSession sesion = new SqlSession("Server=tcp:127.0.0.1,1;Database=NexusDB;User ID=x;Password=y;TrustServerCertificate=True");
            Stopwatch reloj = Stopwatch.StartNew();
            EstadoConexion estado = await sesion.ComprobarAsync();
            Assert.True(!estado.Correcta, "no debía conectar");
            Assert.True(reloj.Elapsed < TimeSpan.FromSeconds(20), $"tardó {reloj.Elapsed.TotalSeconds:F1} s");
        }

        [Test]
        public async Task GuardarYContinuarConservaTodo()
        {
            SqlGameRepository repo = Repositorio();
            DatosPartida original = PartidaCompleta(NombreUnico("Completa"));
            try
            {
                Assert.Equal(ResultadoGuardado.Guardado, await repo.CrearAsync(original, false), "crear");
                DatosPartida cargada = await repo.CargarAsync(original.Jugador.Nombre);

                // El JSON de ambas debe ser idéntico, salvo la precisión de las fechas.
                static string Normalizar(DatosPartida p)
                {
                    DatosPartida c = GameSerializer.Clonar(p);
                    foreach (Objeto o in c.Jugador.Inventario) { o.FechaObtencion = default; o.Anomalia = o.Contrarresta; }
                    c.Historial = c.Historial.OrderBy(h => h.Id).ToList();
                    foreach (RegistroIncursion h in c.Historial) h.FechaFin = default;
                    return GameSerializer.Escribir(c);
                }

                Assert.Equal(Normalizar(original), Normalizar(cargada), "datos");
            }
            finally
            {
                await repo.EliminarAsync(original.Jugador.Nombre);
            }
        }

        [Test]
        public async Task ReguardarConservaFechasYNoDuplicaHistorial()
        {
            SqlGameRepository repo = Repositorio();
            DatosPartida p = PartidaCompleta(NombreUnico("Fechas"));
            try
            {
                p.Jugador.Inventario[0].FechaObtencion = new DateTime(2025, 3, 1, 10, 0, 0);
                await repo.CrearAsync(p, false);
                DatosPartida primera = await repo.CargarAsync(p.Jugador.Nombre);
                await Task.Delay(30);
                primera.Revision++;
                await repo.GuardarAsync(primera);
                DatosPartida segunda = await repo.CargarAsync(p.Jugador.Nombre);

                Assert.Equal(new DateTime(2025, 3, 1, 10, 0, 0), segunda.Jugador.Inventario[0].FechaObtencion, "fecha del objeto");
                Assert.Equal(2, segunda.Historial.Count, "historial duplicado");
                int pistasAntiguas = await EscalarAsync<int>(
                    "SELECT COUNT(*) FROM dbo.T_Observaciones o JOIN dbo.T_Jugadores j ON j.PK_JugadorId = o.FK_JugadorId " +
                    "WHERE j.Nombre = @n AND o.FechaRegistro < (SELECT UltimaSincronizacion FROM dbo.T_Jugadores WHERE Nombre = @n)",
                    ("@n", p.Jugador.Nombre));
                Assert.Equal(2, pistasAntiguas, "las pistas deben conservar su fecha");
            }
            finally
            {
                await repo.EliminarAsync(p.Jugador.Nombre);
            }
        }

        [Test]
        public async Task DuplicadosRevisionesYPurgas()
        {
            SqlGameRepository repo = Repositorio();
            string nombre = NombreUnico("Reglas");
            DatosPartida p = DatosPartida.Nueva(nombre, 20);
            p.Revision = 5;
            p.Jugador.Experiencia = 40;
            try
            {
                await repo.CrearAsync(p, false);
                Assert.Equal(ResultadoGuardado.YaExiste, await repo.CrearAsync(DatosPartida.Nueva(nombre.ToUpperInvariant(), 30), false), "duplicado");
                Assert.Equal(40, (await repo.CargarAsync(nombre)).Jugador.Experiencia, "progreso conservado");

                p.Revision = 4;
                Assert.Equal(ResultadoGuardado.Obsoleto, await repo.GuardarAsync(p), "revisión antigua");

                Assert.Equal(ResultadoGuardado.Guardado, await repo.CrearAsync(DatosPartida.Nueva(nombre, 30), true), "reemplazo");
                Assert.Equal(0, (await repo.CargarAsync(nombre)).Jugador.Experiencia, "perfil nuevo");

                Assert.True(await repo.EliminarAsync(nombre), "eliminar");
                p.Revision = 100;
                Assert.Equal(ResultadoGuardado.NoExiste, await repo.GuardarAsync(p), "guardar tras purga");
                Assert.True(await repo.CargarAsync(nombre) == null, "reapareció");
            }
            finally
            {
                await repo.EliminarAsync(nombre);
            }
        }

        [Test]
        public async Task UnErrorNoDejaDatosAMedias()
        {
            SqlGameRepository repo = Repositorio();
            string nombre = NombreUnico("Atomico");
            DatosPartida p = DatosPartida.Nueva(nombre, 20);
            try
            {
                await repo.CrearAsync(p, false);
                p.Revision++;
                p.Jugador.Restos = 9;
                p.Jugador.Inventario[0].Contrarresta = (Anomalia)9; // Viola la restricción CHECK.

                bool fallo = false;
                try { await repo.GuardarAsync(p); }
                catch (SqlException) { fallo = true; }

                Assert.True(fallo, "debía fallar");
                DatosPartida actual = await repo.CargarAsync(nombre);
                Assert.Equal(0, actual.Jugador.Restos, "la cabecera no debía cambiar");
                Assert.Equal(1, actual.Jugador.Inventario.Count, "el inventario no debía perderse");
            }
            finally
            {
                await repo.EliminarAsync(nombre);
            }
        }

        [Test]
        public async Task SeAdministranLasPreguntas()
        {
            SqlQuestionRepository repo = new SqlQuestionRepository(Sesion());
            int activas = (await repo.ListarActivasAsync()).Count;
            PreguntaCSharp nueva = new PreguntaCSharp
            {
                Categoria = "Prueba", Dificultad = "Básico", Enunciado = "¿Pregunta de prueba?",
                Opciones = new[] { "Uno", "Dos", "Tres", "Cuatro" }, IndiceCorrecto = 1, Explicacion = "Porque sí."
            };
            int id = 0;
            try
            {
                id = await repo.GuardarAsync(nueva);
                Assert.Equal(activas + 1, (await repo.ListarActivasAsync()).Count, "alta");

                nueva.Id = id;
                nueva.Enunciado = "¿Pregunta editada?";
                await repo.GuardarAsync(nueva);
                Assert.Equal("¿Pregunta editada?", (await repo.ListarTodasAsync()).Single(q => q.Id == id).Enunciado, "edición");

                await repo.CambiarEstadoAsync(id, false);
                Assert.Equal(activas, (await repo.ListarActivasAsync()).Count, "baja lógica");
                Assert.True((await repo.ListarTodasAsync()).Any(q => q.Id == id && !q.Activa), "sigue en el catálogo");
            }
            finally
            {
                await EscalarAsync<int>("DELETE FROM dbo.T_Preguntas_CSharp WHERE PK_PreguntaId = @id", ("@id", id));
            }
        }

        [Test]
        public async Task CadaJugadorSoloVeYModificaSusPerfiles()
        {
            // Usuarios sin inicio de sesión: se suplantan dentro de la base de pruebas.
            await using SqlConnection conexion = new SqlConnection(Program.CadenaSql);
            await conexion.OpenAsync();

            async Task<object> Ejecutar(string sql)
            {
                await using SqlCommand comando = new SqlCommand(sql, conexion);
                return await comando.ExecuteScalarAsync();
            }

            async Task<bool> Denegado(string sql)
            {
                try
                {
                    await Ejecutar(sql);
                    return false;
                }
                catch (SqlException ex) when (ex.Number is 229 or 230 or 262 or 3701 or 15151)
                {
                    return true;
                }
            }

            const string limpiar = @"
                REVERT;
                DELETE FROM dbo.T_Jugadores WHERE Propietario IN (N'prueba_ana', N'prueba_luis');
                IF DATABASE_PRINCIPAL_ID(N'prueba_ana') IS NOT NULL DROP USER prueba_ana;
                IF DATABASE_PRINCIPAL_ID(N'prueba_luis') IS NOT NULL DROP USER prueba_luis;";
            const string crear = @"
                EXEC dbo.sp_GuardarPartida N'Compartido', 20,1,0,100,10,10,3,0,0,0,0,0,0, 100,10,0,0, N'Sector',0,50,-1,-1,0,0,
                    NULL,0,0,0,0,0,3,0,0,0,0, 1, 1, N'[]', N'[]', N'[]', @r OUTPUT;";

            await Ejecutar(limpiar);
            try
            {
                await Ejecutar(@"
                    CREATE USER prueba_ana WITHOUT LOGIN; ALTER ROLE nexus_app ADD MEMBER prueba_ana;
                    CREATE USER prueba_luis WITHOUT LOGIN; ALTER ROLE nexus_app ADD MEMBER prueba_luis;");

                await Ejecutar("EXECUTE AS USER = 'prueba_ana';");
                Assert.Equal(0, Convert.ToInt32(await Ejecutar("DECLARE @r INT;" + crear + "SELECT @r;")), "Ana crea");
                await Ejecutar("REVERT; EXECUTE AS USER = 'prueba_luis';");

                Assert.True(await Ejecutar("EXEC dbo.sp_ListarPerfiles") == null, "Luis no debe ver perfiles de Ana");
                Assert.Equal(0, Convert.ToInt32(await Ejecutar("EXEC dbo.sp_EliminarPerfil N'Compartido'")), "Luis no debe borrarlos");
                Assert.Equal(0, Convert.ToInt32(await Ejecutar("DECLARE @r INT;" + crear + "SELECT @r;")), "mismo nombre en otra cuenta");

                Assert.True(await Denegado("SELECT TOP 1 Nombre FROM dbo.T_Jugadores"), "lectura directa");
                Assert.True(await Denegado("DELETE FROM dbo.T_Inventarios"), "borrado directo");
                Assert.True(await Denegado("UPDATE dbo.T_Preguntas_CSharp SET Activa = 0"), "modificar preguntas");
                Assert.True(await Denegado("EXEC dbo.sp_AdminListarPreguntas"), "administrar sin ser editor");
                Assert.True(await Denegado("DROP TABLE dbo.T_Historial_Incursiones"), "eliminar tablas");
                Assert.Equal(0, Convert.ToInt32(await Ejecutar("DECLARE @t TABLE(v INT, p INT); INSERT @t EXEC dbo.sp_VersionEsquema; SELECT p FROM @t;")), "no es editor");

                await Ejecutar("REVERT; ALTER ROLE nexus_editor ADD MEMBER prueba_luis; EXECUTE AS USER = 'prueba_luis';");
                Assert.True(await Ejecutar("EXEC dbo.sp_AdminListarPreguntas") != null, "el editor administra");
            }
            finally
            {
                await Ejecutar(limpiar);
            }
        }
    }
}
