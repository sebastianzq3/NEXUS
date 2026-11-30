using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Nexus.Core;
using Nexus.Core.Persistence;

namespace Nexus.Tests
{
    public class DomainTests
    {
        /// <summary>Generador con resultado fijo para decidir los sorteos.</summary>
        private sealed class Fijo : Random
        {
            private readonly int valor;
            public Fijo(int valor) => this.valor = valor;
            public override int Next(int minValue, int maxValue) => Math.Clamp(valor, minValue, maxValue - 1);
        }

        [Test]
        public void VidaYEnergiaNuncaSalenDeSuRango()
        {
            Usuario u = new Usuario("Prueba", 20);
            u.Vida += 500;
            u.Energia -= 500;
            Assert.Equal(u.VidaMax, u.Vida, "vida por encima del máximo");
            Assert.Equal(0, u.Energia, "energía negativa");
        }

        [Test]
        public void CienDeExperienciaSubeDeNivelYDaUnPunto()
        {
            Usuario u = new Usuario("Prueba", 20);
            u.Experiencia += 75;
            u.Experiencia += 150;
            Assert.Equal(3, u.Nivel, "nivel");
            Assert.Equal(2, u.PuntosProficiencia, "puntos");
            Assert.Equal(25, u.Experiencia, "experiencia sobrante");
        }

        [Test]
        public void CadaCombatienteCalculaSuDaño()
        {
            ICombatiente cadete = new Usuario("Prueba", 20);
            ICombatiente enemigo = new Enemigo(new Random(1));
            Assert.Equal(25, cadete.CalcularDaño(TipoAtaque.Pesado), "el cadete multiplica el golpe pesado");
            Assert.Equal(enemigo.CalcularDaño(TipoAtaque.Ligero), enemigo.CalcularDaño(TipoAtaque.Pesado), "el enemigo no tiene golpe pesado");
        }

        [Test]
        public void BloquearReduceALaMitadUnSoloGolpe()
        {
            Usuario u = new Usuario("Prueba", 20);
            Enemigo e = new Enemigo(new Random(2));
            TurnoCombate bloqueado = Combate.ResolverTurno(u, e, AccionCombate.Bloquear, new Random(0));
            Assert.True(bloqueado.Bloqueado, "no se registró el bloqueo");
            Assert.Equal(e.DañoBase / 2, bloqueado.DañoRecibido, "daño con guardia");
            TurnoCombate normal = Combate.ResolverTurno(u, e, AccionCombate.Ligero, new Random(0));
            Assert.Equal(e.DañoBase, normal.DañoRecibido, "la guardia no debe durar más de un golpe");
        }

        [Test]
        public void GolpePesadoSinEnergiaNoDañaPeroElEnemigoAtaca()
        {
            Usuario u = new Usuario("Prueba", 20) { Energia = 0 };
            Enemigo e = new Enemigo(new Random(3));
            TurnoCombate turno = Combate.ResolverTurno(u, e, AccionCombate.Pesado, new Random(0));
            Assert.True(turno.SinEnergia, "debía faltar energía");
            Assert.Equal(e.VidaMax, e.Vida, "el enemigo no debía recibir daño");
            Assert.True(u.Vida < u.VidaMax, "el enemigo debía atacar");
        }

        [Test]
        public void EscaparVencerYCaerTerminanElCombate()
        {
            Usuario u = new Usuario("Prueba", 20);
            Enemigo e = new Enemigo(new Random(4));
            Assert.Equal(ResultadoTurno.Escape, Combate.ResolverTurno(u, e, AccionCombate.Escapar, new Fijo(0)).Resultado, "escape");
            Assert.Equal(u.VidaMax, u.Vida, "al escapar no se recibe daño");

            e.Vida = 1;
            Assert.Equal(ResultadoTurno.Victoria, Combate.ResolverTurno(u, e, AccionCombate.Ligero, new Random(0)).Resultado, "victoria");
            Assert.Equal(u.VidaMax, u.Vida, "un enemigo vencido no contraataca");

            Enemigo otro = new Enemigo(new Random(5));
            u.Vida = 1;
            Assert.Equal(ResultadoTurno.Derrota, Combate.ResolverTurno(u, otro, AccionCombate.Ligero, new Random(0)).Resultado, "derrota");
        }

        [Test]
        public void CadaTresPasosCuestanUnaEnergia()
        {
            Usuario u = new Usuario("Prueba", 20);
            Expedicion e = new Expedicion();
            int consumos = Enumerable.Range(0, 9).Count(_ => e.RegistrarPaso(u));
            Assert.Equal(3, consumos, "consumos en 9 pasos");
            Assert.Equal(7, u.Energia, "energía restante");
        }

        [Test]
        public void ElObjetivoSeCompletaUnaSolaVez()
        {
            Expedicion e = new Expedicion { Objetivo = ObjetivoExpedicion.Curioso, Meta = 2 };
            e.AvanzarObjetivo(ObjetivoExpedicion.Chatarrero);
            Assert.Equal(0, e.Progreso, "otro tipo no suma");
            e.AvanzarObjetivo(ObjetivoExpedicion.Curioso);
            e.AvanzarObjetivo(ObjetivoExpedicion.Curioso);
            Assert.True(e.IntentarCompletarObjetivo(), "debía completarse");
            Assert.True(!e.IntentarCompletarObjetivo(), "no puede cobrarse dos veces");
        }

        [Test]
        public void ElMapaSeConservaAlSerializar()
        {
            DatosPartida p = DatosPartida.Nueva("Prueba", 20);
            p.Expedicion.Iniciar(p.RealidadActual, new Random(1));
            p.RealidadActual.RellenarEntidadesLocales(1);
            DatosPartida copia = GameSerializer.Clonar(p);

            Assert.True(p.RealidadActual.FilasMapa.SequenceEqual(copia.RealidadActual.FilasMapa), "el mapa cambió");
            Assert.Equal(p.RealidadActual.CadeteStartX, copia.RealidadActual.CadeteStartX, "base X");
            Assert.Equal(p.Expedicion.X, copia.Expedicion.X, "posición X");
            Assert.True(copia.Expedicion.Activa, "la expedición debía seguir activa");
            Assert.Equal(p.Jugador.Vida, copia.Jugador.Vida, "vida");
        }

        [Test]
        public void UnMapaImposibleSeIgnora()
        {
            Realidad r = new Realidad();
            string[] antes = r.FilasMapa;
            r.FilasMapa = new[] { "corto" };
            r.FilasMapa = Enumerable.Repeat(new string('·', Realidad.Ancho), Realidad.Alto).ToArray(); // Sin Ancla Base.
            Assert.True(antes.SequenceEqual(r.FilasMapa), "se aceptó un mapa inválido");
        }

        [Test]
        public void PoblarElMapaTerminaConCualquierNivel()
        {
            Realidad r = new Realidad();
            r.RellenarEntidadesLocales(1_000_000);
            string mapa = string.Concat(r.FilasMapa);
            Assert.Equal(1, mapa.Count(c => c == '☗'), "anclas base");
            Assert.True(mapa.Count(c => c == 'Ж') <= 80, "demasiados enemigos");
            Assert.True(mapa.Contains('Φ'), "faltan núcleos de energía");
        }

        [Test]
        public void LaPartidaDeLaVersionUnoSigueCargando()
        {
            string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "save_v1.json"));
            DatosPartida p = GameSerializer.Leer(json);

            Assert.True(p != null, "no se pudo leer");
            Assert.Equal("Explorador Antiguo", p.Jugador.Nombre, "nombre");
            Assert.Equal(72, p.Jugador.Vida, "vida");
            Assert.Equal(12, p.Jugador.EnergiaMax, "energía máxima");
            Assert.Equal(11, p.Jugador.Energia, "energía");
            Assert.Equal(2, p.Jugador.Inventario.Count, "inventario");
            Assert.True(p.RealidadActual.MapaLocal != null, "mapa generado");
            Assert.True(!p.Expedicion.Activa && p.Historial.Count == 0, "sin expedición ni historial");
        }

        [Test]
        public void ElAtlasNuncaSeBloquea()
        {
            DatosPartida p = DatosPartida.Nueva("Prueba", 20);
            for (int i = 0; i < 400; i++)
            {
                Anomalia anomalia = (Anomalia)(i % 4);
                var (fila, columna) = AtlasRealidades.AsignarSector(p.Historial, anomalia, Random.Shared);
                p.RealidadActual = new Realidad { Anomalia = anomalia };
                p.RegistrarIncursion(ResultadoIncursion.Extraida, fila, columna);
            }

            AtlasRealidades atlas = AtlasRealidades.Construir(p, Random.Shared);
            int extraidas = 0;
            for (int f = 0; f < AtlasRealidades.Alto; f++)
                for (int c = 0; c < AtlasRealidades.Ancho; c++)
                    if (atlas.ObtenerSimbolo(f, c) == AtlasRealidades.Extraido) extraidas++;

            Assert.Equal(AtlasRealidades.Alto * AtlasRealidades.Ancho, extraidas, "sectores ocupados");
        }

        [Test]
        public void CadaSectorSeAsignaEnSuCuadranteSinRepetir()
        {
            var historial = new List<RegistroIncursion>();
            for (int i = 0; i < 54; i++)
            {
                var (fila, columna) = AtlasRealidades.AsignarSector(historial, Anomalia.Mente, Random.Shared);
                Assert.Equal(Anomalia.Mente, AtlasRealidades.Dominio(fila, columna), "cuadrante");
                historial.Add(new RegistroIncursion { Resultado = ResultadoIncursion.Extraida, CoordenadaX = fila, CoordenadaY = columna });
            }

            Assert.Equal(54, historial.Select(h => (h.CoordenadaX, h.CoordenadaY)).Distinct().Count(), "sectores distintos");
            Assert.Equal((-1, -1), AtlasRealidades.AsignarSector(historial, Anomalia.Mente, Random.Shared), "cuadrante lleno");
        }

        [Test]
        public void ElHistorialSeLimitaSinPerderExtracciones()
        {
            DatosPartida p = DatosPartida.Nueva("Prueba", 20);
            p.RegistrarIncursion(ResultadoIncursion.Extraida, 1, 1);
            for (int i = 0; i < DatosPartida.MaximoHistorial + 20; i++)
                p.RegistrarIncursion(ResultadoIncursion.Evacuada);

            Assert.Equal(DatosPartida.MaximoHistorial, p.Historial.Count, "tamaño");
            Assert.True(p.Historial.Any(h => h.Resultado == ResultadoIncursion.Extraida), "se perdió una extracción");
        }

        [Test]
        public void LosNombresSeValidan()
        {
            Assert.True(ReglasNombre.Validar("   ") != null, "vacío");
            Assert.True(ReglasNombre.Validar(new string('a', 51)) != null, "demasiado largo");
            Assert.True(ReglasNombre.Validar(new string('a', 50)) == null, "50 caracteres");
            Assert.True(ReglasNombre.Validar("dos\nlíneas") != null, "caracteres de control");
            Assert.True(ReglasNombre.SonIguales(" Ana ", "ana"), "mayúsculas y espacios");
        }

        [Test]
        public void LosNombresDeArchivoSonSeguros()
        {
            Assert.Equal("_CON", ReglasNombre.NombreDeArchivo("CON"), "nombre reservado");
            Assert.Equal("a_b", ReglasNombre.NombreDeArchivo("a/b"), "barra");
            Assert.Equal("Ana", ReglasNombre.NombreDeArchivo("Ana..."), "puntos finales");
            Assert.Equal("_", ReglasNombre.NombreDeArchivo("..."), "solo puntos");
            Assert.True(!ReglasNombre.NombreDeArchivo(@"..\..\fuera").Contains('\\'), "ruta relativa");
        }

        [Test]
        public void ElBancoEntregaTodasLasPreguntasAntesDeRepetir()
        {
            CSharpQuestionBank banco = new CSharpQuestionBank();
            Assert.Equal(28, banco.Total, "preguntas incluidas");
            var ronda = Enumerable.Range(0, banco.Total).Select(_ => banco.ObtenerSiguientePregunta()).ToList();
            Assert.Equal(28, ronda.Distinct().Count(), "preguntas distintas");
            Assert.True(ronda.All(p => p.Validar() == null), "pregunta local no válida");
            Assert.True(!ReferenceEquals(ronda[^1], banco.ObtenerSiguientePregunta()), "repetición inmediata");
        }
    }
}
