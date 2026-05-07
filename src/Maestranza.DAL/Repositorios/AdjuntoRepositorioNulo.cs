using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class AdjuntoRepositorioNulo : IAdjuntoRepositorio
{
    public Task<IReadOnlyList<AdjuntoDto>> ListarAsync(long tenantId, string entidadTabla, long entidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AdjuntoDto>>(Array.Empty<AdjuntoDto>());

    public Task<AdjuntoDto?> ObtenerAsync(long tenantId, long adjuntoId, CancellationToken cancellationToken = default) =>
        Task.FromResult<AdjuntoDto?>(null);

    public Task<long> InsertarAsync(AdjuntoCrearParametros p, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task EliminarLogicoAsync(long tenantId, long adjuntoId, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
