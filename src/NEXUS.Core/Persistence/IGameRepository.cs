using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Nexus.Core.Persistence
{
    public enum ResultadoGuardado
    {
        Guardado,
        /// <summary>El almacén ya tiene una versión más reciente.</summary>
        Obsoleto,
        /// <summary>El perfil fue eliminado: guardar no lo vuelve a crear.</summary>
        NoExiste,
        /// <summary>Ya hay un perfil con ese nombre y no se pidió reemplazarlo.</summary>
        YaExiste
    }

    /// <summary>Almacén de partidas. Lo implementan el modo JSON y el modo SQL Server.</summary>
    public interface IGameRepository
    {
        /// <summary>Nombre legible del motor.</summary>
        string Origen { get; }

        /// <summary>Identifica el almacén concreto (separa las copias pendientes de cada uno).</summary>
        string Clave { get; }

        Task<List<ResumenPerfil>> ListarAsync(CancellationToken cancelacion = default);

        /// <summary>Devuelve la partida, o null si no existe.</summary>
        Task<DatosPartida> CargarAsync(string nombre, CancellationToken cancelacion = default);

        /// <summary>Registra un perfil nuevo; solo reemplaza uno existente si se indica.</summary>
        Task<ResultadoGuardado> CrearAsync(DatosPartida partida, bool reemplazar, CancellationToken cancelacion = default);

        /// <summary>Actualiza un perfil existente.</summary>
        Task<ResultadoGuardado> GuardarAsync(DatosPartida partida, CancellationToken cancelacion = default);

        Task<bool> EliminarAsync(string nombre, CancellationToken cancelacion = default);

        /// <summary>Devuelve el nombre del perfil que entra en conflicto con el indicado, o null.</summary>
        Task<string> BuscarExistenteAsync(string nombre, CancellationToken cancelacion = default);
    }
}
