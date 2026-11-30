using System;
using System.Collections.Generic;
using System.Linq;

namespace Nexus.Core
{
    /// <summary>Una incursión terminada.</summary>
    public class RegistroIncursion
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string NombreRealidad { get; set; }
        public Anomalia Anomalia { get; set; }
        public ResultadoIncursion Resultado { get; set; }
        public int EstabilidadFinal { get; set; }
        public int FragmentosObtenidos { get; set; }
        public DateTime FechaFin { get; set; } = DateTime.Now;
        /// <summary>Posición en el Atlas de una realidad extraída; -1 si no aplica.</summary>
        public int CoordenadaX { get; set; } = -1;
        public int CoordenadaY { get; set; } = -1;
    }

    /// <summary>Todo lo que se guarda de una partida.</summary>
    public class DatosPartida
    {
        public const int MaximoHistorial = 500;

        public Usuario Jugador { get; set; }
        public Realidad RealidadActual { get; set; }
        public Expedicion Expedicion { get; set; }
        public List<RegistroIncursion> Historial { get; set; }
        /// <summary>Crece con cada guardado; evita que una copia antigua pise a una nueva.</summary>
        public long Revision { get; set; }

        public static DatosPartida Nueva(string nombre, int edad)
        {
            DatosPartida partida = new DatosPartida
            {
                Jugador = new Usuario(nombre, edad),
                RealidadActual = new Realidad(),
                Revision = 1
            };
            partida.Normalizar();
            return partida;
        }

        public bool EsUtilizable => Jugador != null && RealidadActual != null && !string.IsNullOrWhiteSpace(Jugador.Nombre);

        /// <summary>Completa lo que falte en partidas antiguas y corrige posiciones imposibles.</summary>
        public void Normalizar()
        {
            Jugador.Inventario ??= new List<Objeto>();
            Jugador.Observaciones ??= new List<string>();
            RealidadActual.InicializarMapaSiNoExiste();
            Historial ??= new List<RegistroIncursion>();

            if (Expedicion == null)
            {
                Expedicion = new Expedicion();
                Expedicion.Reiniciar(RealidadActual);
            }
            else if (!RealidadActual.EsTransitable(Expedicion.X, Expedicion.Y))
            {
                Expedicion.Reiniciar(RealidadActual);
            }
        }

        public void RegistrarIncursion(ResultadoIncursion resultado, int coordenadaX = -1, int coordenadaY = -1)
        {
            Historial.Add(new RegistroIncursion
            {
                NombreRealidad = RealidadActual.Nombre,
                Anomalia = RealidadActual.Anomalia,
                Resultado = resultado,
                EstabilidadFinal = RealidadActual.Estabilidad,
                FragmentosObtenidos = Expedicion?.FragmentosObtenidos ?? 0,
                CoordenadaX = coordenadaX,
                CoordenadaY = coordenadaY
            });

            // Las realidades extraídas forman el Atlas: solo se recortan los demás registros.
            int sobran = Historial.Count - MaximoHistorial;
            if (sobran > 0)
            {
                foreach (RegistroIncursion antiguo in Historial.Where(r => r.Resultado != ResultadoIncursion.Extraida).Take(sobran).ToList())
                    Historial.Remove(antiguo);
            }
        }
    }

    /// <summary>Datos de un perfil para la tabla de selección.</summary>
    public class ResumenPerfil
    {
        public string Nombre { get; set; }
        public int Edad { get; set; }
        public int Nivel { get; set; }
        public int Experiencia { get; set; }
        public int Vida { get; set; }
        public int VidaMax { get; set; }
        public int Energia { get; set; }
        public int EnergiaMax { get; set; }
        public string Realidad { get; set; }
        public int Estabilidad { get; set; }
        /// <summary>Archivo de origen en modo JSON.</summary>
        public string Archivo { get; set; }
        /// <summary>El registro no se puede leer.</summary>
        public bool Dañado { get; set; }
    }
}
