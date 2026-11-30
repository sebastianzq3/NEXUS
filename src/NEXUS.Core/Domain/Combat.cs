using System;

namespace Nexus.Core
{
    /// <summary>Lo ocurrido en un turno, para que la interfaz lo narre y lo anime.</summary>
    public sealed class TurnoCombate
    {
        public ResultadoTurno Resultado { get; internal set; }
        public int DañoCausado { get; internal set; }
        public int DañoRecibido { get; internal set; }
        /// <summary>La orden necesitaba energía y no había.</summary>
        public bool SinEnergia { get; internal set; }
        public bool Bloqueado { get; internal set; }
    }

    public static class Combate
    {
        /// <summary>
        /// Resuelve un turno completo: la orden del cadete y, si el combate sigue,
        /// la respuesta del enemigo.
        /// </summary>
        public static TurnoCombate ResolverTurno(Usuario cadete, Enemigo enemigo, AccionCombate accion, Random rnd)
        {
            ArgumentNullException.ThrowIfNull(cadete);
            ArgumentNullException.ThrowIfNull(enemigo);
            ArgumentNullException.ThrowIfNull(rnd);

            TurnoCombate turno = new TurnoCombate { Resultado = ResultadoTurno.Continua };
            bool cuestaEnergia = accion == AccionCombate.Pesado || accion == AccionCombate.Escapar;

            if (cuestaEnergia && cadete.Energia < 1)
            {
                turno.SinEnergia = true;
            }
            else
            {
                if (cuestaEnergia) cadete.Energia--;

                switch (accion)
                {
                    case AccionCombate.Ligero:
                        turno.DañoCausado = cadete.CalcularDaño(TipoAtaque.Ligero);
                        enemigo.RecibirDaño(turno.DañoCausado);
                        break;
                    case AccionCombate.Pesado:
                        turno.DañoCausado = cadete.CalcularDaño(TipoAtaque.Pesado);
                        enemigo.RecibirDaño(turno.DañoCausado);
                        break;
                    case AccionCombate.Bloquear:
                        cadete.LevantarGuardia();
                        break;
                    case AccionCombate.Escapar:
                        if (rnd.Next(0, 100) < enemigo.ProbabilidadEscape)
                        {
                            turno.Resultado = ResultadoTurno.Escape;
                            return turno;
                        }
                        break;
                }
            }

            if (!enemigo.EstaVivo)
            {
                turno.Resultado = ResultadoTurno.Victoria;
                return turno;
            }

            turno.Bloqueado = cadete.EnGuardia;
            turno.DañoRecibido = cadete.RecibirDaño(enemigo.CalcularDaño(TipoAtaque.Ligero));
            if (!cadete.EstaVivo)
                turno.Resultado = ResultadoTurno.Derrota;

            return turno;
        }
    }
}
