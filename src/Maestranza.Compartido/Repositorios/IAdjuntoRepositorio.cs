using Maestranza.Compartido.Proyecto;

namespace Maestranza.Compartido.Repositorios;

public interface IAdjuntoRepositorio
{
    Task<IReadOnlyList<AdjuntoDto>> ListarAsync(long tenantId, string entidadTabla, long entidadId, CancellationToken cancellationToken = default);

    Task<AdjuntoDto?> ObtenerAsync(long tenantId, long adjuntoId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(AdjuntoCrearParametros p, CancellationToken cancellationToken = default);

    Task EliminarLogicoAsync(long tenantId, long adjuntoId, long usuarioAccion, CancellationToken cancellationToken = default);
}
