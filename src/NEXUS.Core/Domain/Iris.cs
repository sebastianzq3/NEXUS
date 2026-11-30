using System;

namespace Nexus.Core
{
    public class EntidadIris
    {
        public string NombreFragmento { get; private set; }
        public EstadoIris EstadoActual { get; private set; }
        public int NivelAmenaza { get; private set; }
        public int VecesRepelida { get; private set; }

        public EntidadIris(string designacion)
        {
            NombreFragmento = $"I.R.I.S. [{designacion}]";
            EstadoActual = EstadoIris.Dormida;
            NivelAmenaza = 0;
            VecesRepelida = 0;
        }

        public void EscanearVulnerabilidad(Realidad realidadActual, out string mensajeAlerta)
        {
            mensajeAlerta = "";
            if (realidadActual.Estabilidad > 50)
            {
                EstadoActual = EstadoIris.Dormida;
                NivelAmenaza = 0;
            }
            else if (realidadActual.Estabilidad > 20)
            {
                EstadoActual = EstadoIris.Acechando;
                NivelAmenaza = 50;
                if (Random.Shared.Next(0, 100) < 12)
                {
                    mensajeAlerta = $"[ALERTA DE RED]: El fragmento {NombreFragmento} te está observando desde las sombras...";
                }
            }
            else
            {
                EstadoActual = EstadoIris.InvasionCritica;
                NivelAmenaza = 100;
            }
        }

        public void Repeler()
        {
            VecesRepelida++;
            EstadoActual = EstadoIris.Acechando;
            NivelAmenaza = 50;
        }
    }
}
