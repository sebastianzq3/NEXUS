using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexus.Core
{
    /// <summary>
    /// Atlas de 18 × 12 sectores. Se construye a partir de una partida: las realidades
    /// extraídas ocupan su sector fijo y la realidad actual aparece como señal inestable.
    /// </summary>
    public sealed class AtlasRealidades
    {
        public const int Alto = 18;
        public const int Ancho = 12;
        public const string Vacio = "[ ]";
        public const string Inestable = "[?]";
        public const string Extraido = "[*]";

        private readonly string[,] celdas = new string[Alto, Ancho];

        private AtlasRealidades()
        {
            for (int i = 0; i < Alto; i++)
                for (int j = 0; j < Ancho; j++)
                    celdas[i, j] = Vacio;
        }

        public string ObtenerSimbolo(int fila, int columna) => celdas[fila, columna];

        /// <summary>Cuadrante del Atlas que corresponde a cada anomalía.</summary>
        public static Anomalia Dominio(int fila, int columna)
        {
            bool arriba = fila < Alto / 2;
            bool izquierda = columna < Ancho / 2;
            return arriba ? (izquierda ? Anomalia.Espacio : Anomalia.Tiempo)
                          : (izquierda ? Anomalia.Mente : Anomalia.Silencio);
        }

        private static IEnumerable<(int Fila, int Columna)> Cuadrante(Anomalia anomalia)
            => from fila in Enumerable.Range(0, Alto)
               from columna in Enumerable.Range(0, Ancho)
               where Dominio(fila, columna) == anomalia
               select (fila, columna);

        /// <summary>Elige un sector libre para una realidad recién extraída.</summary>
        /// <returns>(-1, -1) si su cuadrante está completo.</returns>
        public static (int Fila, int Columna) AsignarSector(IEnumerable<RegistroIncursion> historial, Anomalia anomalia, Random rnd)
        {
            HashSet<(int, int)> ocupados = historial
                .Where(r => r.Resultado == ResultadoIncursion.Extraida)
                .Select(r => (r.CoordenadaX, r.CoordenadaY))
                .ToHashSet();

            var libres = Cuadrante(anomalia).Where(c => !ocupados.Contains(c)).ToList();
            return libres.Count == 0 ? (-1, -1) : libres[rnd.Next(libres.Count)];
        }

        public static AtlasRealidades Construir(DatosPartida partida, Random rnd)
        {
            AtlasRealidades atlas = new AtlasRealidades();

            foreach (RegistroIncursion r in partida.Historial.Where(r => r.Resultado == ResultadoIncursion.Extraida))
            {
                if (r.CoordenadaX >= 0 && r.CoordenadaX < Alto && r.CoordenadaY >= 0 && r.CoordenadaY < Ancho)
                    atlas.celdas[r.CoordenadaX, r.CoordenadaY] = Extraido;
            }

            // Una señal por cuadrante para la realidad sin estabilizar.
            if (partida.RealidadActual != null && !partida.RealidadActual.Extraida)
            {
                foreach (Anomalia cuadrante in Enum.GetValues<Anomalia>())
                {
                    var libres = Cuadrante(cuadrante).Where(c => atlas.celdas[c.Fila, c.Columna] == Vacio).ToList();
                    if (libres.Count == 0) continue;
                    var (fila, columna) = libres[rnd.Next(libres.Count)];
                    atlas.celdas[fila, columna] = Inestable;
                }
            }

            return atlas;
        }
    }
}
