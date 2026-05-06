using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class OrigenOportunidadRepositorioNulo : IOrigenOportunidadRepositorio
{
    private static readonly IReadOnlyList<OrigenOportunidadListaItemDto> Vacio = Array.Empty<OrigenOportunidadListaItemDto>();

    public Task<IReadOnlyList<OrigenOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<OrigenOportunidadListaItemDto?> ObtenerPorTenantAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<OrigenOportunidadListaItemDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadoPorOportunidadAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(OrigenOportunidadInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(OrigenOportunidadUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idOrigen, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
