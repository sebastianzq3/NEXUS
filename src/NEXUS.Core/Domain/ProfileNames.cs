using System;
using System.IO;
using System.Linq;

namespace Nexus.Core
{
    /// <summary>Reglas de los nombres de explorador, comunes a JSON y SQL Server.</summary>
    public static class ReglasNombre
    {
        /// <summary>Longitud de la columna T_Jugadores.Nombre.</summary>
        public const int LargoMaximo = 50;
        public const int EdadMinima = 18;

        private static readonly string[] reservados =
            new[] { "CON", "PRN", "AUX", "NUL" }
                .Concat(Enumerable.Range(1, 9).SelectMany(i => new[] { $"COM{i}", $"LPT{i}" }))
                .ToArray();

        public static string Normalizar(string nombre) => (nombre ?? "").Trim();

        /// <summary>Devuelve el motivo por el que el nombre no sirve, o null si es válido.</summary>
        public static string Validar(string nombre)
        {
            string limpio = Normalizar(nombre);
            if (limpio.Length == 0) return "Ingrese una designación (Nombre) válida para el explorador.";
            if (limpio.Length > LargoMaximo) return $"El nombre admite como máximo {LargoMaximo} caracteres.";
            if (limpio.Any(char.IsControl)) return "El nombre contiene caracteres no permitidos.";
            return null;
        }

        /// <summary>Nombre de archivo seguro en Windows para un explorador.</summary>
        public static string NombreDeArchivo(string nombre)
        {
            // Caracteres prohibidos por Windows, iguales en cualquier sistema.
            char[] prohibidos = Path.GetInvalidFileNameChars().Union("<>:\"/\\|?*").ToArray();
            string seguro = string.Join("_", Normalizar(nombre).Split(prohibidos)).TrimEnd('.', ' ');
            if (seguro.Length == 0) seguro = "_";

            string raiz = seguro.Split('.')[0].TrimEnd();
            if (reservados.Contains(raiz, StringComparer.OrdinalIgnoreCase)) seguro = "_" + seguro;
            return seguro;
        }

        public static bool SonIguales(string a, string b)
            => string.Equals(Normalizar(a), Normalizar(b), StringComparison.CurrentCultureIgnoreCase);
    }
}
