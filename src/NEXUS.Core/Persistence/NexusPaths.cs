using System;
using System.IO;

namespace Nexus.Core.Persistence
{
    /// <summary>Carpetas de datos del juego en el perfil del usuario.</summary>
    public static class NexusPaths
    {
        /// <summary>Permite usar otra carpeta de datos (pruebas o instalaciones portables).</summary>
        public const string VariableCarpeta = "NEXUS_DATA_DIR";

        public static string Raiz
        {
            get
            {
                string elegida = Environment.GetEnvironmentVariable(VariableCarpeta);
                return string.IsNullOrWhiteSpace(elegida)
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NEXUS")
                    : Path.GetFullPath(elegida);
            }
        }

        public static string Partidas => Path.Combine(Raiz, "Saves");

        public static string Pendientes => Path.Combine(Raiz, "Pending");

        public static string Registros => Path.Combine(Raiz, "Logs");
    }
}
