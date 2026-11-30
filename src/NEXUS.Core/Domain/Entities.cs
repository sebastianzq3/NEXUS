using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Nexus.Core
{
    /// <summary>Todo lo que puede participar en un combate.</summary>
    public interface ICombatiente
    {
        string Nombre { get; }
        int Vida { get; }
        bool EstaVivo { get; }

        /// <summary>Daño que produce un ataque del tipo indicado.</summary>
        int CalcularDaño(TipoAtaque tipo);

        /// <summary>Aplica un golpe y devuelve el daño realmente recibido.</summary>
        int RecibirDaño(int daño);
    }

    public abstract class Entidad : ICombatiente
    {
        public string Nombre { get; set; }

        // VidaMax debe declararse antes que Vida: al leer un JSON se asignan en este orden.
        public int VidaMax { get; set; }
        private int _vida;
        public int Vida
        {
            get { return _vida; }
            set { _vida = value < 0 ? 0 : (value > VidaMax ? VidaMax : value); }
        }
        public int DañoBase { get; set; }

        [JsonIgnore]
        public bool EstaVivo => Vida > 0;

        public virtual int CalcularDaño(TipoAtaque tipo) => DañoBase;

        public virtual int RecibirDaño(int daño)
        {
            int aplicado = Math.Max(0, daño);
            Vida -= aplicado;
            return aplicado;
        }
    }

    public class Usuario : Entidad
    {
        public int Edad { get; set; }
        public int EnergiaMax { get; set; }
        private int _energia;
        public int Energia
        {
            get { return _energia; }
            set { _energia = value >= EnergiaMax ? EnergiaMax : (value < 0 ? 0 : value); }
        }
        public int Nivel { get; set; }
        private int _experiencia;
        public int Experiencia
        {
            get { return _experiencia; }
            set
            {
                if (value >= 100)
                {
                    this.Nivel += (value / 100);
                    this.PuntosProficiencia += (value / 100);
                    _experiencia = (value % 100);
                }
                else { _experiencia = Math.Max(0, value); }
            }
        }
        public int CapacidadInventario { get; set; }
        public List<Objeto> Inventario { get; set; }
        public int BolsaFragmentos { get; set; }
        public int Restos { get; set; }
        public List<string> Observaciones { get; set; }

        public int PuntosProficiencia { get; set; }
        public int UpgradesInv { get; set; }
        public int UpgradesVida { get; set; }
        public int UpgradesEnergia { get; set; }

        // Estadísticas del módulo didáctico C# (compatibles con JSON antiguos)
        public int PreguntasCSharpRespondidas { get; set; }
        public int PreguntasCSharpAcertadas { get; set; }

        /// <summary>La guardia dura hasta el siguiente golpe recibido.</summary>
        [JsonIgnore]
        public bool EnGuardia { get; private set; }

        public Usuario()
        {
            Inventario = new List<Objeto>();
            Observaciones = new List<string>();
        }

        public Usuario(string nombre, int edad) : this()
        {
            Nombre = nombre;
            Edad = edad;
            EnergiaMax = 10;
            Energia = EnergiaMax;
            Nivel = 1;
            CapacidadInventario = 3;
            Inventario.Add(new Objeto());
            VidaMax = 100;
            Vida = VidaMax;
            DañoBase = 10;
        }

        public void LevantarGuardia() => EnGuardia = true;

        public void BajarGuardia() => EnGuardia = false;

        public override int CalcularDaño(TipoAtaque tipo)
            => tipo == TipoAtaque.Pesado ? (int)(DañoBase * 2.5) : base.CalcularDaño(tipo);

        public override int RecibirDaño(int daño)
        {
            if (EnGuardia) daño /= 2;
            EnGuardia = false;
            return base.RecibirDaño(daño);
        }

        public bool RecogerObjeto(Objeto nuevoObjeto)
        {
            if (Inventario.Count < CapacidadInventario)
            {
                Inventario.Add(nuevoObjeto);
                return true;
            }
            return false;
        }

        public void DescartarObjeto(Objeto objetoRoto) => Inventario.Remove(objetoRoto);

        public void LimpiarObservaciones() => Observaciones.Clear();

        public int CalcularCosto(int nivelMejora)
        {
            int[] costos = { 1, 1, 2, 3, 5 };
            return nivelMejora < costos.Length ? costos[nivelMejora] : 5;
        }
    }

    public class Enemigo : Entidad
    {
        private static readonly string[] nombres = { "Glitch-Arácnido", "Dron Corrupto", "Sombra Cuántica", "Espectro Viral" };

        public int ProbabilidadEscape { get; private set; }

        public Enemigo() : this(new Random())
        {
        }

        public Enemigo(Random rnd)
        {
            Nombre = nombres[rnd.Next(nombres.Length)];
            VidaMax = rnd.Next(40, 61);
            Vida = VidaMax;
            DañoBase = rnd.Next(10, 16);
            ProbabilidadEscape = rnd.Next(30, 81);
        }
    }
}
