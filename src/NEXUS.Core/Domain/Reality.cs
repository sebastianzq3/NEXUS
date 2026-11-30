using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace Nexus.Core
{
    public class Realidad
    {
        public const int Ancho = 40;
        public const int Alto = 20;
        private const int MaximoEnemigos = 80;

        private static readonly string[] nombresMundos = { "Abismo", "Nether", "Limbo", "Horizonte", "Vacío", "Cosmos", "Nexo", "Núcleo", "Dominio", "Sector", "Sistema", "Anillo", "Bucle", "Ecosistema", "Refugio", "Santuario", "Origen", "Plano", "Vértice", "Edén", "Páramo", "Desierto", "Glaciar", "Purgatorio", "Inframundo", "Cúmulo", "Fragmento", "Vestigio", "Retazo", "Océano", "Continente", "Cráter", "Monolito", "Laberinto", "Portal", "Espejismo", "Eón", "Reino", "Imperio", "Paraíso", "Infierno", "Bastión", "Fuerte", "Castillo", "Palacio", "Templo", "Mausoleo", "Cementerio", "Bosque", "Pantano", "Archipiélago", "Satélite", "Asteroide", "Planeta", "Meteoro", "Cometa", "Sol", "Agujero", "Cénit", "Nadir", "Crepúsculo", "Ocaso", "Amanecer", "Multiverso", "Microcosmos", "Macrocosmos", "Holograma", "Simulador", "Servidor", "Nodo", "Puerto", "Enlace", "Espectro", "Fantasma", "Esqueleto", "Coliseo", "Engranaje", "Mecanismo", "Motor", "Reactor", "Generador", "Faro", "Centinela", "Guardián", "Vigilante", "Peregrino", "Exilio", "Destierro", "Umbral", "Precipicio", "Risco", "Cañón", "Valle", "Monte", "Pico", "Foso", "Pozo", "Letargo", "Cristal", "Prisma" };
        private static readonly string[] adjetivos = { "Olvidado", "Sangriento", "Oscuro", "Luminoso", "Roto", "Eterno", "Infinito", "Fragmentado", "Perdido", "Oculto", "Silencioso", "Carmesí", "Dorado", "Metálico", "Cuántico", "Cibernético", "Arcano", "Místico", "Profundo", "Letal", "Tóxico", "Mutante", "Primigenio", "Desolado", "Sombrío", "Gélido", "Ardiente", "Ceniciento", "Corrupto", "Purificado", "Maldito", "Bendito", "Sagrado", "Profano", "Radiactivo", "Mecánico", "Orgánico", "Sintético", "Virtual", "Digital", "Analógico", "Astral", "Cósmico", "Estelar", "Solar", "Lunar", "Galáctico", "Dimensional", "Espectral", "Fantasmal", "Invisible", "Intangible", "Cristalino", "Vítreo", "Pétreo", "Férreo", "Óseo", "Carnoso", "Sanguinolento", "Putrefacto", "Marchito", "Floreciente", "Vívido", "Opaco", "Traslúcido", "Resplandeciente", "Cegador", "Tenebroso", "Lúgubre", "Macabro", "Siniestro", "Grotesco", "Sublime", "Majestuoso", "Imponente", "Colosal", "Titánico", "Enano", "Microscópico", "Infinitesimal", "Absoluto", "Relativo", "Paradójico", "Caótico", "Ordenado", "Lineal", "Cíclico", "Espiral", "Fracturado", "Intacto", "Virgen", "Inexplorado", "Conocido", "Desconocido", "Aislado", "Conectado", "Entrelazado", "Superpuesto", "Invertido", "Distorsionado" };

        public string Nombre { get; set; }
        private int _estabilidad;
        public int Estabilidad
        {
            get { return _estabilidad; }
            set { _estabilidad = Math.Clamp(value, 0, 100); }
        }
        public Anomalia Anomalia { get; set; }
        public bool Extraida { get; set; }
        public bool Cartografiada { get; set; }
        public int CoordenadaX { get; set; }
        public int CoordenadaY { get; set; }

        [JsonIgnore]
        public char[,] MapaLocal { get; private set; }
        [JsonIgnore]
        public int CadeteStartX { get; private set; }
        [JsonIgnore]
        public int CadeteStartY { get; private set; }

        [JsonIgnore]
        public int AnchoMapa => Ancho;
        [JsonIgnore]
        public int AltoMapa => Alto;

        /// <summary>
        /// Forma persistible del mapa: una cadena por fila. Los datos que no tienen
        /// las dimensiones correctas se ignoran y se conserva el mapa generado.
        /// </summary>
        [JsonPropertyName("Mapa")]
        public string[] FilasMapa
        {
            get => MapaLocal == null
                ? null
                : Enumerable.Range(0, Alto)
                    .Select(y => new string(Enumerable.Range(0, Ancho).Select(x => MapaLocal[y, x]).ToArray()))
                    .ToArray();
            set
            {
                if (value == null || value.Length != Alto || value.Any(f => f == null || f.Length != Ancho))
                    return;

                char[,] mapa = new char[Alto, Ancho];
                (int X, int Y)? ancla = null;
                for (int y = 0; y < Alto; y++)
                {
                    for (int x = 0; x < Ancho; x++)
                    {
                        mapa[y, x] = value[y][x];
                        if (value[y][x] == '☗') ancla = (x, y);
                    }
                }
                if (ancla == null) return; // Un mapa sin Ancla Base no es jugable.

                MapaLocal = mapa;
                CadeteStartX = ancla.Value.X;
                CadeteStartY = ancla.Value.Y;
            }
        }

        public Realidad()
        {
            this.Nombre = $"{nombresMundos[Random.Shared.Next(nombresMundos.Length)]} {adjetivos[Random.Shared.Next(adjetivos.Length)]}";
            this.Estabilidad = Random.Shared.Next(30, 70);
            this.Anomalia = (Anomalia)Random.Shared.Next(0, 4);
            Extraida = false;
            Cartografiada = false;
            CoordenadaX = -1;
            CoordenadaY = -1;

            ConstruirMapaBase();
        }

        public void InicializarMapaSiNoExiste()
        {
            if (MapaLocal == null)
                ConstruirMapaBase();
        }

        /// <summary>Indica si el cadete puede estar en la casilla.</summary>
        public bool EsTransitable(int x, int y)
            => x >= 0 && x < Ancho && y >= 0 && y < Alto && !EsMuro(MapaLocal[y, x]);

        public static bool EsMuro(char casilla)
            => casilla == '█' || casilla == '▓' || casilla == '▒' || casilla == '░';

        private void ConstruirMapaBase()
        {
            Random rnd = Random.Shared;
            MapaLocal = new char[Alto, Ancho];
            for (int y = 0; y < Alto; y++)
                for (int x = 0; x < Ancho; x++)
                    MapaLocal[y, x] = '·';

            char[] ruidoBorde = { '█', '▓', '▒', '░' };
            for (int y = 0; y < Alto; y++)
            {
                for (int x = 0; x < Ancho; x++)
                {
                    int distX = Math.Min(x, Ancho - 1 - x);
                    int distY = Math.Min(y, Alto - 1 - y);
                    int distAlBorde = Math.Min(distX, distY);
                    if (distAlBorde < 4 && rnd.Next(100) < (90 - (distAlBorde * 20)))
                        MapaLocal[y, x] = ruidoBorde[Math.Min(distAlBorde, 3)];
                }
            }

            int baseRx, baseRy;
            do
            {
                baseRx = rnd.Next(4, Ancho - 4);
                baseRy = rnd.Next(4, Alto - 4);
            } while (MapaLocal[baseRy, baseRx] != '·');

            MapaLocal[baseRy, baseRx] = '☗';
            CadeteStartX = baseRx;
            CadeteStartY = baseRy;
        }

        public void RellenarEntidadesLocales(int nivelJugador)
        {
            InicializarMapaSiNoExiste();
            const string entidades = "☖಄♡▤ЖΦ?";
            for (int y = 0; y < Alto; y++)
                for (int x = 0; x < Ancho; x++)
                    if (entidades.Contains(MapaLocal[y, x]))
                        MapaLocal[y, x] = '·';

            Random rnd = Random.Shared;

            // Casillas libres en orden aleatorio: si se agotan, se coloca lo que quepa.
            Queue<(int X, int Y)> libres = new Queue<(int X, int Y)>(
                (from y in Enumerable.Range(3, Alto - 6)
                 from x in Enumerable.Range(3, Ancho - 6)
                 where MapaLocal[y, x] == '·'
                 select (x, y))
                .OrderBy(_ => rnd.Next()));

            void ColocarEntidad(char simbolo, int cantidad)
            {
                for (int i = 0; i < cantidad && libres.Count > 0; i++)
                {
                    var (x, y) = libres.Dequeue();
                    MapaLocal[y, x] = simbolo;
                }
            }

            ColocarEntidad('☖', rnd.Next(1, 4));
            ColocarEntidad('಄', rnd.Next(2, 5));
            ColocarEntidad('♡', rnd.Next(2, 5));
            ColocarEntidad('▤', rnd.Next(4, 7));
            ColocarEntidad('Φ', rnd.Next(4, 8));
            ColocarEntidad('?', rnd.Next(2, 6));

            int nivel = Math.Clamp(nivelJugador, 0, MaximoEnemigos);
            ColocarEntidad('Ж', Math.Min(MaximoEnemigos, rnd.Next(5 + nivel, 8 + (nivel * 2))));
        }
    }
}
