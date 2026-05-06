using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class EstadoOportunidadRepositorioNulo : IEstadoOportunidadRepositorio
{
    private static readonly IReadOnlyList<EstadoOportunidadListaItemDto> Vacio = Array.Empty<EstadoOportunidadListaItemDto>();

    public Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<EstadoOportunidadListaItemDto?> ObtenerPorTenantAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<EstadoOportunidadListaItemDto?>(null);

    public Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadoPorOportunidadAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(EstadoOportunidadInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(EstadoOportunidadUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idEstado, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
