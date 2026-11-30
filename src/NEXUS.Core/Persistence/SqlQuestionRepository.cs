using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace Nexus.Core.Persistence
{
    /// <summary>Catálogo de preguntas en SQL Server: lectura para el juego y administración.</summary>
    public sealed class SqlQuestionRepository
    {
        private readonly SqlSession sesion;

        public SqlQuestionRepository(SqlSession sesion)
        {
            this.sesion = sesion;
        }

        /// <summary>Preguntas activas, las que usa el juego.</summary>
        public Task<List<PreguntaCSharp>> ListarActivasAsync(CancellationToken cancelacion = default)
            => LeerAsync("dbo.sp_ObtenerPreguntasCSharp", false, cancelacion);

        /// <summary>Todas las preguntas, incluidas las desactivadas. Requiere permiso de editor.</summary>
        public Task<List<PreguntaCSharp>> ListarTodasAsync(CancellationToken cancelacion = default)
            => LeerAsync("dbo.sp_AdminListarPreguntas", true, cancelacion);

        private async Task<List<PreguntaCSharp>> LeerAsync(string procedimiento, bool incluyeEstado, CancellationToken cancelacion)
        {
            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, procedimiento);
            await using SqlDataReader lector = await comando.ExecuteReaderAsync(cancelacion).ConfigureAwait(false);

            var preguntas = new List<PreguntaCSharp>();
            while (await lector.ReadAsync(cancelacion).ConfigureAwait(false))
            {
                preguntas.Add(new PreguntaCSharp
                {
                    Id = Convert.ToInt32(lector["PK_PreguntaId"]),
                    Categoria = (string)lector["Categoria"],
                    Dificultad = (string)lector["Dificultad"],
                    Enunciado = (string)lector["Enunciado"],
                    CodigoEjemplo = lector["CodigoEjemplo"] as string,
                    Opciones = new[]
                    {
                        (string)lector["OpcionA"],
                        (string)lector["OpcionB"],
                        (string)lector["OpcionC"],
                        (string)lector["OpcionD"]
                    },
                    IndiceCorrecto = Convert.ToInt32(lector["IndiceCorrecto"]),
                    Explicacion = (string)lector["Explicacion"],
                    Activa = !incluyeEstado || (bool)lector["Activa"]
                });
            }
            return preguntas;
        }

        /// <summary>Crea la pregunta (Id 0) o actualiza la existente.</summary>
        /// <returns>El identificador de la pregunta guardada.</returns>
        public async Task<int> GuardarAsync(PreguntaCSharp pregunta, CancellationToken cancelacion = default)
        {
            string problema = pregunta.Validar();
            if (problema != null) throw new ArgumentException(problema);

            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_AdminGuardarPregunta");

            SqlParameter id = new SqlParameter("@PreguntaId", SqlDbType.Int)
            {
                Direction = ParameterDirection.InputOutput,
                Value = pregunta.Id
            };
            comando.Parameters.Add(id);

            void Texto(string nombre, string valor, int largo)
                => comando.Parameters.Add(new SqlParameter(nombre, SqlDbType.NVarChar, largo)
                {
                    Value = string.IsNullOrWhiteSpace(valor) ? DBNull.Value : valor
                });

            Texto("@Categoria", pregunta.Categoria, PreguntaCSharp.LargoCategoria);
            Texto("@Dificultad", pregunta.Dificultad, 20);
            Texto("@Enunciado", pregunta.Enunciado, PreguntaCSharp.LargoEnunciado);
            Texto("@CodigoEjemplo", pregunta.CodigoEjemplo, PreguntaCSharp.LargoCodigo);
            Texto("@OpcionA", pregunta.Opciones[0], PreguntaCSharp.LargoOpcion);
            Texto("@OpcionB", pregunta.Opciones[1], PreguntaCSharp.LargoOpcion);
            Texto("@OpcionC", pregunta.Opciones[2], PreguntaCSharp.LargoOpcion);
            Texto("@OpcionD", pregunta.Opciones[3], PreguntaCSharp.LargoOpcion);
            comando.Parameters.Add(new SqlParameter("@IndiceCorrecto", SqlDbType.TinyInt) { Value = (byte)pregunta.IndiceCorrecto });
            Texto("@Explicacion", pregunta.Explicacion, PreguntaCSharp.LargoExplicacion);
            comando.Parameters.Add(new SqlParameter("@Activa", SqlDbType.Bit) { Value = pregunta.Activa });

            await comando.ExecuteNonQueryAsync(cancelacion).ConfigureAwait(false);
            return Convert.ToInt32(id.Value);
        }

        /// <summary>Activa o desactiva una pregunta; no se borran para conservar el catálogo.</summary>
        public async Task CambiarEstadoAsync(int preguntaId, bool activa, CancellationToken cancelacion = default)
        {
            await using SqlConnection conexion = await sesion.AbrirAsync(cancelacion).ConfigureAwait(false);
            await using SqlCommand comando = SqlSession.Procedimiento(conexion, "dbo.sp_AdminCambiarEstadoPregunta");
            comando.Parameters.Add(new SqlParameter("@PreguntaId", SqlDbType.Int) { Value = preguntaId });
            comando.Parameters.Add(new SqlParameter("@Activa", SqlDbType.Bit) { Value = activa });
            await comando.ExecuteNonQueryAsync(cancelacion).ConfigureAwait(false);
        }
    }
}
