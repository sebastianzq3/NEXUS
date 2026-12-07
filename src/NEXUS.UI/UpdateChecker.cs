using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace Nexus.UI
{
    /// <summary>
    /// Consulta la última publicación de NEXUS en GitHub Releases. Solo actúa en las
    /// compilaciones hechas por GitHub Actions, que llevan la etiqueta de su Release
    /// (metadato ReleaseTag); en compilaciones locales no se consulta nada.
    /// Cualquier fallo de red se ignora: el juego nunca depende de esta comprobación.
    /// </summary>
    internal static class UpdateChecker
    {
        private const string UrlApi = "https://api.github.com/repos/sebastianzq3/NEXUS/releases?per_page=1";

        public static string EtiquetaActual =>
            typeof(UpdateChecker).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "ReleaseTag")?.Value;

        /// <returns>Etiqueta y página de descarga de una publicación distinta a la instalada, o null.</returns>
        public static async Task<(string Etiqueta, string Url)?> BuscarAsync()
        {
            string actual = EtiquetaActual;
            if (string.IsNullOrWhiteSpace(actual)) return null;

            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NEXUS-Game");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

                using var doc = JsonDocument.Parse(await http.GetStringAsync(UrlApi).ConfigureAwait(false));
                if (doc.RootElement.ValueKind != JsonValueKind.Array || doc.RootElement.GetArrayLength() == 0) return null;

                var ultima = doc.RootElement[0];
                string etiqueta = ultima.GetProperty("tag_name").GetString();
                string url = ultima.GetProperty("html_url").GetString();
                if (string.IsNullOrEmpty(etiqueta) || string.Equals(etiqueta, actual, StringComparison.OrdinalIgnoreCase)) return null;
                if (url == null || !url.StartsWith("https://github.com/", StringComparison.OrdinalIgnoreCase)) return null;
                return (etiqueta, url);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException
                                       || ex is InvalidOperationException || ex is KeyNotFoundException)
            {
                return null;
            }
        }
    }
}
