using System;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace Nexus.Core.Persistence
{
    /// <summary>Resultado de comprobar la conexión y el esquema.</summary>
    public sealed record EstadoConexion(
        bool Correcta,
        string Mensaje,
        string Servidor,
        string BaseDatos,
        bool PuedeAdministrarPreguntas);

    /// <summary>
    /// Conexión configurada con SQL Server: tiempos de espera cortos y comandos
    /// preparados con sus parámetros.
    /// </summary>
    public sealed class SqlSession
    {
        /// <summary>Versión de database/*.sql que necesita esta versión del juego.</summary>
        public const int VersionEsquema = 2;

        private const int EsperaConexion = 5;
        private const int EsperaComando = 10;

        private readonly string cadena;

        public SqlSession(string cadenaConexion)
        {
            SqlConnectionStringBuilder constructor = new SqlConnectionStringBuilder(cadenaConexion);

            // Valores propios solo cuando la cadena no indica otros.
            if (!constructor.ShouldSerialize("Connect Timeout")) constructor.ConnectTimeout = EsperaConexion;
            if (!constructor.ShouldSerialize("Connect Retry Count")) constructor.ConnectRetryCount = 0;
            if (!constructor.ShouldSerialize("Application Name")) constructor.ApplicationName = "NEXUS";

            cadena = constructor.ConnectionString;
            Servidor = constructor.DataSource;
            BaseDatos = constructor.InitialCatalog;
        }

        public string Servidor { get; }

        public string BaseDatos { get; }

        /// <summary>Identificador estable del destino, sin datos de la cuenta en claro.</summary>
        public string Huella
        {
            get
            {
                SqlConnectionStringBuilder c = new SqlConnectionStringBuilder(cadena);
                string identidad = $"{c.DataSource}|{c.InitialCatalog}|{(c.IntegratedSecurity ? "windows" : c.UserID)}".ToUpperInvariant();
                return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identidad)), 0, 8);
            }
        }

        public async Task<SqlConnection> AbrirAsync(CancellationToken cancelacion)
        {
            SqlConnection conexion = new SqlConnection(cadena);
            try
            {
                await conexion.OpenAsync(cancelacion).ConfigureAwait(false);
                return conexion;
            }
            catch
            {
                await conexion.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        public static SqlCommand Procedimiento(SqlConnection conexion, string nombre)
            => new SqlCommand(nombre, conexion)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = EsperaComando
            };

        public async Task<EstadoConexion> ComprobarAsync(CancellationToken cancelacion = default)
        {
            try
            {
                await using SqlConnection conexion = await AbrirAsync(cancelacion).ConfigureAwait(false);
                await using SqlCommand comando = Procedimiento(conexion, "dbo.sp_VersionEsquema");
                await using SqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion).ConfigureAwait(false);

                if (!await lector.ReadAsync(cancelacion).ConfigureAwait(false) || Convert.ToInt32(lector["Version"]) < VersionEsquema)
                    return Fallo("La base de datos usa un esquema anterior. Actualízala con database/run_scripts.ps1.");

                return new EstadoConexion(true, $"Conexión correcta con '{conexion.Database}' (esquema {lector["Version"]}).",
                    Servidor, conexion.Database, Convert.ToInt32(lector["PuedeAdministrar"]) == 1);
            }
            catch (SqlException ex) when (ex.Number == 2812) // No existe el procedimiento.
            {
                return Fallo("La base de datos no está actualizada o faltan permisos. Ejecuta database/run_scripts.ps1.");
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException || ex is ArgumentException)
            {
                return Fallo(ex.Message);
            }

            EstadoConexion Fallo(string mensaje) => new EstadoConexion(false, mensaje, Servidor, BaseDatos, false);
        }
    }
}
