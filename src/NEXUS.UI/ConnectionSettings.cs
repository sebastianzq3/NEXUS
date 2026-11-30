using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;
using Nexus.Core.Persistence;

namespace Nexus.UI
{
    /// <summary>
    /// Cadena de conexión configurada por el usuario. Se guarda cifrada con la
    /// protección de datos de Windows (DPAPI), ligada a la cuenta actual.
    /// </summary>
    public static class ConnectionSettings
    {
        public const string CadenaPorDefecto = @"Server=.\SQLEXPRESS;Database=NexusDB;Trusted_Connection=True;TrustServerCertificate=True;";

        private static string RutaCifrada => Path.Combine(NexusPaths.Raiz, "sql_connection.dat");

        /// <summary>Archivo en texto plano de la versión 1.0.</summary>
        private static string RutaAntigua => Path.Combine(NexusPaths.Raiz, "sql_connection.txt");

        public static string Obtener()
        {
            try
            {
                if (File.Exists(RutaCifrada))
                {
                    byte[] datos = ProtectedData.Unprotect(File.ReadAllBytes(RutaCifrada), null, DataProtectionScope.CurrentUser);
                    string cadena = Encoding.UTF8.GetString(datos);
                    if (!string.IsNullOrWhiteSpace(cadena)) return cadena;
                }

                if (File.Exists(RutaAntigua))
                {
                    string antigua = File.ReadAllText(RutaAntigua).Trim();
                    if (antigua.Length > 0)
                    {
                        Guardar(antigua); // Cifra y elimina el texto plano.
                        return antigua;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is CryptographicException)
            {
                Log.Escribir("No se pudo leer la configuración de conexión", ex);
            }

            return CadenaPorDefecto;
        }

        public static void Guardar(string cadena)
        {
            byte[] datos = ProtectedData.Protect(Encoding.UTF8.GetBytes(cadena.Trim()), null, DataProtectionScope.CurrentUser);
            Directory.CreateDirectory(NexusPaths.Raiz);
            File.WriteAllBytes(RutaCifrada, datos);
            File.Delete(RutaAntigua);
        }

        /// <summary>Separa la contraseña para poder mostrar el resto de la cadena.</summary>
        /// <exception cref="ArgumentException">La cadena no es válida.</exception>
        public static (string SinClave, string Clave) Separar(string cadena)
        {
            SqlConnectionStringBuilder constructor = new SqlConnectionStringBuilder(cadena);
            string clave = constructor.Password;
            constructor.Remove("Password");
            return (constructor.ConnectionString, clave);
        }

        /// <exception cref="ArgumentException">La cadena no es válida.</exception>
        public static string Unir(string sinClave, string clave)
        {
            SqlConnectionStringBuilder constructor = new SqlConnectionStringBuilder(sinClave);
            if (!string.IsNullOrEmpty(clave)) constructor.Password = clave;
            return constructor.ConnectionString;
        }

        /// <summary>Texto para la interfaz: servidor, base y tipo de acceso, sin secretos.</summary>
        public static string Describir(string cadena)
        {
            try
            {
                SqlConnectionStringBuilder c = new SqlConnectionStringBuilder(cadena);
                string acceso = c.IntegratedSecurity ? "autenticación de Windows" : $"usuario '{c.UserID}'";
                return $"Servidor: {c.DataSource} | Base: {c.InitialCatalog} | {acceso}";
            }
            catch (ArgumentException)
            {
                return "La cadena de conexión no es válida.";
            }
        }
    }
}
