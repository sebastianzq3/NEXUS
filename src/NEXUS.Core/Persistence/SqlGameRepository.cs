using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace Nexus.Core.Persistence
{
    /// <summary>
    /// Partidas en SQL Server mediante ADO.NET. Todas las operaciones son procedimientos
    /// almacenados; la aplicación no necesita permisos sobre las tablas.
    /// </summary>
    public sealed class SqlGameRepository : IGameRepository
    {
        private enum ModoGuardado : byte
        {
            Actualizar = 0,
            Crear = 1,
            Reemplazar = 2
        }

        private readonly SqlSession sesion;

        public SqlGameRepository(SqlSession sesion)
        {
            this.sesion = sesion;
        }

        public SqlSession Sesion => sesion;

        public string Origen => "SQL Server";

        public string Clave => "sql-" + sesion.Huella;

        public async Task<List<ResumenPerfil>> ListarAsync(CancellationToken cancelacion = default)
        {
            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_ListarPerfiles");
            await using SqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion).ConfigureAwait(false);

            var perfiles = new List<ResumenPerfil>();
            while (await lector.ReadAsync(cancelacion).ConfigureAwait(false))
            {
                perfiles.Add(new ResumenPerfil
                {
                    Nombre = (string)lector["Nombre"],
                    Edad = Entero(lector, "Edad"),
                    Nivel = Entero(lector, "Nivel"),
                    Experiencia = Entero(lector, "Experiencia"),
                    Vida = Entero(lector, "VidaActual"),
                    VidaMax = Entero(lector, "VidaMax"),
                    Energia = Entero(lector, "EnergiaActual"),
                    EnergiaMax = Entero(lector, "EnergiaMax"),
                    Realidad = (string)lector["NombreRealidad"],
                    Estabilidad = Entero(lector, "NivelEstabilidad")
                });
            }
            return perfiles;
        }

        public async Task<DatosPartida> CargarAsync(string nombre, CancellationToken cancelacion = default)
        {
            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_CargarPartidaPorNombre");
            Agregar(comando, "@Nombre", SqlDbType.NVarChar, ReglasNombre.Normalizar(nombre), ReglasNombre.LargoMaximo);
            await using SqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion).ConfigureAwait(false);

            // 1. Jugador, realidad y expedición
            if (!await lector.ReadAsync(cancelacion).ConfigureAwait(false))
                return null;

            Usuario jugador = new Usuario
            {
                Nombre = (string)lector["Nombre"],
                Edad = Entero(lector, "Edad"),
                Nivel = Entero(lector, "Nivel"),
                Experiencia = Entero(lector, "Experiencia"),
                VidaMax = Entero(lector, "VidaMax"),
                Vida = Entero(lector, "VidaActual", Entero(lector, "VidaMax")),
                EnergiaMax = Entero(lector, "EnergiaMax"),
                Energia = Entero(lector, "EnergiaActual", Entero(lector, "EnergiaMax")),
                DañoBase = Entero(lector, "DanoBase"),
                CapacidadInventario = Entero(lector, "CapacidadInventario"),
                PuntosProficiencia = Entero(lector, "PuntosProficiencia"),
                UpgradesInv = Entero(lector, "UpgradesInv"),
                UpgradesVida = Entero(lector, "UpgradesVida"),
                UpgradesEnergia = Entero(lector, "UpgradesEnergia"),
                PreguntasCSharpRespondidas = Entero(lector, "PreguntasCSharpRespondidas"),
                PreguntasCSharpAcertadas = Entero(lector, "PreguntasCSharpAcertadas"),
                BolsaFragmentos = Entero(lector, "Fragmentos"),
                Restos = Entero(lector, "Restos")
            };

            Realidad realidad = new Realidad
            {
                Nombre = Texto(lector, "NombreRealidad", "Sector Desconocido"),
                Estabilidad = Entero(lector, "NivelEstabilidad", 50),
                Anomalia = (Anomalia)Entero(lector, "TipoAnomalia"),
                CoordenadaX = Entero(lector, "CoordX", -1),
                CoordenadaY = Entero(lector, "CoordY", -1),
                Extraida = Entero(lector, "Extraida") == 1,
                Cartografiada = Entero(lector, "Cartografiada") == 1
            };

            string mapa = Texto(lector, "Mapa", null);
            Expedicion expedicion = null;
            if (mapa != null && mapa.Length == Realidad.Ancho * Realidad.Alto)
            {
                realidad.FilasMapa = Enumerable.Range(0, Realidad.Alto)
                    .Select(y => mapa.Substring(y * Realidad.Ancho, Realidad.Ancho))
                    .ToArray();

                expedicion = new Expedicion
                {
                    Activa = Entero(lector, "EnExpedicion") == 1,
                    X = Entero(lector, "PosX"),
                    Y = Entero(lector, "PosY"),
                    ContadorPasos = Entero(lector, "ContadorPasos"),
                    Objetivo = (ObjetivoExpedicion)Entero(lector, "TipoObjetivo"),
                    Meta = Entero(lector, "MetaObjetivo", 3),
                    Progreso = Entero(lector, "ProgresoObjetivo"),
                    ObjetivoCompletado = Entero(lector, "ObjetivoCompletado") == 1,
                    FragmentosObtenidos = Entero(lector, "FragmentosExpedicion"),
                    CombatePendiente = Entero(lector, "CombatePendiente") == 1
                };
            }

            DatosPartida partida = new DatosPartida
            {
                Jugador = jugador,
                RealidadActual = realidad,
                Expedicion = expedicion,
                Historial = new List<RegistroIncursion>(),
                Revision = Convert.ToInt64(lector["Revision"])
            };

            // 2. Inventario
            if (await lector.NextResultAsync(cancelacion).ConfigureAwait(false))
            {
                while (await lector.ReadAsync(cancelacion).ConfigureAwait(false))
                {
                    Anomalia tipo = (Anomalia)Entero(lector, "TipoAnomalia");
                    jugador.Inventario.Add(new Objeto
                    {
                        Nombre = (string)lector["NombreObjeto"],
                        Contrarresta = tipo,
                        Anomalia = tipo,
                        Descripcion = Texto(lector, "Descripcion", ""),
                        Usos = Entero(lector, "UsosRestantes"),
                        FechaObtencion = (DateTime)lector["FechaObtencion"]
                    });
                }
            }

            // 3. Observaciones
            if (await lector.NextResultAsync(cancelacion).ConfigureAwait(false))
            {
                while (await lector.ReadAsync(cancelacion).ConfigureAwait(false))
                    jugador.Observaciones.Add((string)lector["TextoPista"]);
            }

            // 4. Historial de incursiones
            if (await lector.NextResultAsync(cancelacion).ConfigureAwait(false))
            {
                while (await lector.ReadAsync(cancelacion).ConfigureAwait(false))
                {
                    partida.Historial.Add(new RegistroIncursion
                    {
                        Id = (Guid)lector["IdCliente"],
                        NombreRealidad = (string)lector["NombreRealidad"],
                        Anomalia = (Anomalia)Entero(lector, "TipoAnomalia"),
                        Resultado = Enum.Parse<ResultadoIncursion>((string)lector["Resultado"], true),
                        EstabilidadFinal = Entero(lector, "EstabilidadFinal"),
                        FragmentosObtenidos = Entero(lector, "FragmentosObtenidos"),
                        FechaFin = (DateTime)lector["FechaFin"],
                        CoordenadaX = Entero(lector, "CoordX", -1),
                        CoordenadaY = Entero(lector, "CoordY", -1)
                    });
                }
            }

            partida.Normalizar();
            return partida;
        }

        public async Task<string> BuscarExistenteAsync(string nombre, CancellationToken cancelacion = default)
            => (await ListarAsync(cancelacion).ConfigureAwait(false))
                .FirstOrDefault(p => ReglasNombre.SonIguales(p.Nombre, nombre))?.Nombre;

        public Task<ResultadoGuardado> CrearAsync(DatosPartida partida, bool reemplazar, CancellationToken cancelacion = default)
            => EscribirAsync(partida, reemplazar ? ModoGuardado.Reemplazar : ModoGuardado.Crear, cancelacion);

        public Task<ResultadoGuardado> GuardarAsync(DatosPartida partida, CancellationToken cancelacion = default)
            => EscribirAsync(partida, ModoGuardado.Actualizar, cancelacion);

        /// <summary>
        /// Envía la partida completa en una sola llamada; el procedimiento la aplica
        /// dentro de una transacción.
        /// </summary>
        private async Task<ResultadoGuardado> EscribirAsync(DatosPartida partida, ModoGuardado modo, CancellationToken cancelacion)
        {
            ArgumentNullException.ThrowIfNull(partida);
            Usuario j = partida.Jugador;
            Realidad r = partida.RealidadActual;
            partida.Normalizar();
            Expedicion e = partida.Expedicion;

            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_GuardarPartida");

            Agregar(comando, "@Nombre", SqlDbType.NVarChar, ReglasNombre.Normalizar(j.Nombre), ReglasNombre.LargoMaximo);
            Entrada(comando, "@Edad", j.Edad);
            Entrada(comando, "@Nivel", j.Nivel);
            Entrada(comando, "@Experiencia", j.Experiencia);
            Entrada(comando, "@VidaMax", j.VidaMax);
            Entrada(comando, "@EnergiaMax", j.EnergiaMax);
            Entrada(comando, "@DanoBase", j.DañoBase);
            Entrada(comando, "@CapacidadInventario", Math.Max(1, j.CapacidadInventario));
            Entrada(comando, "@PuntosProficiencia", j.PuntosProficiencia);
            Entrada(comando, "@UpgradesInv", j.UpgradesInv);
            Entrada(comando, "@UpgradesVida", j.UpgradesVida);
            Entrada(comando, "@UpgradesEnergia", j.UpgradesEnergia);
            Entrada(comando, "@PreguntasRespondidas", j.PreguntasCSharpRespondidas);
            Entrada(comando, "@PreguntasAcertadas", j.PreguntasCSharpAcertadas);
            Entrada(comando, "@VidaActual", j.Vida);
            Entrada(comando, "@EnergiaActual", j.Energia);
            Entrada(comando, "@Fragmentos", j.BolsaFragmentos);
            Entrada(comando, "@Restos", j.Restos);

            Agregar(comando, "@NombreRealidad", SqlDbType.NVarChar, r.Nombre, 100);
            Agregar(comando, "@TipoAnomalia", SqlDbType.TinyInt, (byte)r.Anomalia);
            Entrada(comando, "@NivelEstabilidad", r.Estabilidad);
            Entrada(comando, "@CoordX", r.CoordenadaX);
            Entrada(comando, "@CoordY", r.CoordenadaY);
            Agregar(comando, "@Extraida", SqlDbType.Bit, r.Extraida);
            Agregar(comando, "@Cartografiada", SqlDbType.Bit, r.Cartografiada);

            Agregar(comando, "@Mapa", SqlDbType.NVarChar, string.Concat(r.FilasMapa), Realidad.Ancho * Realidad.Alto);
            Agregar(comando, "@EnExpedicion", SqlDbType.Bit, e.Activa);
            Entrada(comando, "@PosX", e.X);
            Entrada(comando, "@PosY", e.Y);
            Entrada(comando, "@ContadorPasos", e.ContadorPasos);
            Agregar(comando, "@TipoObjetivo", SqlDbType.TinyInt, (byte)e.Objetivo);
            Entrada(comando, "@MetaObjetivo", e.Meta);
            Entrada(comando, "@ProgresoObjetivo", e.Progreso);
            Agregar(comando, "@ObjetivoCompletado", SqlDbType.Bit, e.ObjetivoCompletado);
            Entrada(comando, "@FragmentosExpedicion", e.FragmentosObtenidos);
            Agregar(comando, "@CombatePendiente", SqlDbType.Bit, e.CombatePendiente);

            Agregar(comando, "@Revision", SqlDbType.BigInt, partida.Revision);
            Agregar(comando, "@Modo", SqlDbType.TinyInt, (byte)modo);

            Agregar(comando, "@InventarioJson", SqlDbType.NVarChar, JsonSerializer.Serialize(j.Inventario.Select(o => new
            {
                o.Nombre,
                Anomalia = (int)o.Contrarresta,
                o.Descripcion,
                Usos = Math.Max(1, o.Usos),
                Fecha = o.FechaObtencion.ToString("yyyy-MM-ddTHH:mm:ss.fff")
            })), -1);
            Agregar(comando, "@ObservacionesJson", SqlDbType.NVarChar, JsonSerializer.Serialize(j.Observaciones), -1);
            Agregar(comando, "@HistorialJson", SqlDbType.NVarChar, JsonSerializer.Serialize(partida.Historial.Select(h => new
            {
                h.Id,
                h.NombreRealidad,
                Anomalia = (int)h.Anomalia,
                Resultado = h.Resultado.ToString().ToUpperInvariant(),
                h.EstabilidadFinal,
                h.FragmentosObtenidos,
                Fecha = h.FechaFin.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                CoordX = h.CoordenadaX,
                CoordY = h.CoordenadaY
            })), -1);

            SqlParameter resultado = new SqlParameter("@Resultado", SqlDbType.Int) { Direction = ParameterDirection.Output };
            comando.Parameters.Add(resultado);

            await comando.ExecuteNonQueryAsync(cancelacion).ConfigureAwait(false);
            return (ResultadoGuardado)Convert.ToInt32(resultado.Value);
        }

        public async Task<bool> EliminarAsync(string nombre, CancellationToken cancelacion = default)
        {
            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_EliminarPerfil");
            Agregar(comando, "@Nombre", SqlDbType.NVarChar, ReglasNombre.Normalizar(nombre), ReglasNombre.LargoMaximo);
            return Convert.ToInt32(await comando.ExecuteScalarAsync(cancelacion).ConfigureAwait(false)) > 0;
        }

        private static void Entrada(SqlCommand comando, string nombre, int valor)
            => Agregar(comando, nombre, SqlDbType.Int, valor);

        private static void Agregar(SqlCommand comando, string nombre, SqlDbType tipo, object valor, int largo = 0)
        {
            SqlParameter parametro = new SqlParameter(nombre, tipo) { Value = valor ?? DBNull.Value };
            if (largo != 0) parametro.Size = largo;
            comando.Parameters.Add(parametro);
        }

        private static int Entero(SqlDataReader lector, string columna, int porDefecto = 0)
            => lector[columna] is DBNull ? porDefecto : Convert.ToInt32(lector[columna]);

        private static string Texto(SqlDataReader lector, string columna, string porDefecto)
            => lector[columna] is DBNull ? porDefecto : (string)lector[columna];
    }
}
