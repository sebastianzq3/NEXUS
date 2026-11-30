using System;

namespace Nexus.Core
{
    /// <summary>
    /// Estado de la incursión en curso. Se guarda con la partida para poder
    /// continuar exactamente donde se dejó.
    /// </summary>
    public class Expedicion
    {
        public const int PasosPorEnergia = 3;

        public bool Activa { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int ContadorPasos { get; set; }
        public ObjetivoExpedicion Objetivo { get; set; }
        public int Meta { get; set; } = 3;
        public int Progreso { get; set; }
        public bool ObjetivoCompletado { get; set; }
        public int FragmentosObtenidos { get; set; }
        /// <summary>Hay un enemigo en la casilla actual cuyo combate no se ha resuelto.</summary>
        public bool CombatePendiente { get; set; }

        /// <summary>Coloca al cadete en el Ancla Base y sortea el objetivo extra.</summary>
        public void Iniciar(Realidad realidad, Random rnd)
        {
            Reiniciar(realidad);
            Objetivo = (ObjetivoExpedicion)rnd.Next(3);
            Meta = Objetivo == ObjetivoExpedicion.Curioso ? 2 : 3;
            Activa = true;
        }

        /// <summary>Deja la expedición sin actividad y al cadete en el Ancla Base.</summary>
        public void Reiniciar(Realidad realidad)
        {
            Activa = false;
            X = realidad.CadeteStartX;
            Y = realidad.CadeteStartY;
            ContadorPasos = 0;
            Progreso = 0;
            ObjetivoCompletado = false;
            FragmentosObtenidos = 0;
            CombatePendiente = false;
        }

        /// <summary>Cuenta un paso; cada tres consume un punto de energía.</summary>
        /// <returns>true si este paso consumió energía.</returns>
        public bool RegistrarPaso(Usuario cadete)
        {
            ContadorPasos++;
            if (ContadorPasos < PasosPorEnergia) return false;

            cadete.Energia--;
            ContadorPasos = 0;
            return true;
        }

        public void AvanzarObjetivo(ObjetivoExpedicion tipo)
        {
            if (Objetivo == tipo && !ObjetivoCompletado) Progreso++;
        }

        /// <summary>Marca el objetivo como cumplido una sola vez.</summary>
        public bool IntentarCompletarObjetivo()
        {
            if (ObjetivoCompletado || Progreso < Meta) return false;
            ObjetivoCompletado = true;
            return true;
        }
    }
}
