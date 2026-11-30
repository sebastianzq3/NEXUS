using System;
using System.Linq;

namespace Nexus.Core
{
    public class PreguntaCSharp
    {
        /// <summary>Límites de las columnas de T_Preguntas_CSharp.</summary>
        public const int LargoCategoria = 80;
        public const int LargoEnunciado = 400;
        public const int LargoCodigo = 1000;
        public const int LargoOpcion = 250;
        public const int LargoExplicacion = 600;

        public static readonly string[] Dificultades = { "Básico", "Intermedio", "Avanzado" };

        /// <summary>Identificador en la base de datos; 0 para una pregunta nueva o local.</summary>
        public int Id { get; set; }
        public string Categoria { get; set; }
        public string Enunciado { get; set; }
        public string CodigoEjemplo { get; set; }
        public string[] Opciones { get; set; }
        public int IndiceCorrecto { get; set; }
        public string Explicacion { get; set; }
        public string Dificultad { get; set; }
        public bool Activa { get; set; } = true;

        /// <summary>Devuelve el primer problema encontrado, o null si la pregunta es correcta.</summary>
        public string Validar()
        {
            if (string.IsNullOrWhiteSpace(Categoria)) return "Escribe la categoría.";
            if (Categoria.Length > LargoCategoria) return $"La categoría admite {LargoCategoria} caracteres.";
            if (!Dificultades.Contains(Dificultad)) return "La dificultad debe ser Básico, Intermedio o Avanzado.";
            if (string.IsNullOrWhiteSpace(Enunciado)) return "Escribe el enunciado.";
            if (Enunciado.Length > LargoEnunciado) return $"El enunciado admite {LargoEnunciado} caracteres.";
            if ((CodigoEjemplo?.Length ?? 0) > LargoCodigo) return $"El código admite {LargoCodigo} caracteres.";
            if (Opciones == null || Opciones.Length != 4 || Opciones.Any(string.IsNullOrWhiteSpace))
                return "Completa las cuatro opciones.";
            if (Opciones.Any(o => o.Length > LargoOpcion)) return $"Cada opción admite {LargoOpcion} caracteres.";
            if (Opciones.Distinct(StringComparer.Ordinal).Count() != 4) return "Las cuatro opciones deben ser distintas.";
            if (IndiceCorrecto < 0 || IndiceCorrecto > 3) return "Indica cuál es la opción correcta.";
            if (string.IsNullOrWhiteSpace(Explicacion)) return "Escribe la explicación.";
            if (Explicacion.Length > LargoExplicacion) return $"La explicación admite {LargoExplicacion} caracteres.";
            return null;
        }

        public bool EsValida() => Validar() == null;
    }
}
