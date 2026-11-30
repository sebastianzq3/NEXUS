using System;
using System.IO;
using Nexus.Core.Persistence;

namespace Nexus.UI
{
    /// <summary>Registro de errores en %LocalAppData%\NEXUS\Logs.</summary>
    internal static class Log
    {
        private static readonly object candado = new object();

        public static string Archivo => Path.Combine(NexusPaths.Registros, $"nexus-{DateTime.Now:yyyy-MM}.log");

        public static void Escribir(string contexto, Exception error)
        {
            try
            {
                lock (candado)
                {
                    Directory.CreateDirectory(NexusPaths.Registros);
                    File.AppendAllText(Archivo, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{contexto}] {error}{Environment.NewLine}");
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Si no se puede escribir el registro, no hay otro lugar donde avisar.
            }
        }
    }
}
