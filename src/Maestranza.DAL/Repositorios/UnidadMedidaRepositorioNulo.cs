using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class UnidadMedidaRepositorioNulo : IUnidadMedidaRepositorio
{
    private static readonly IReadOnlyList<UnidadMedidaListaItemDto> Vacio = Array.Empty<UnidadMedidaListaItemDto>();

    public Task<IReadOnlyList<UnidadMedidaListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<UnidadMedidaListaItemDto?> ObtenerPorTenantAsync(long idUnidadMedida, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<UnidadMedidaListaItemDto?>(null);

    public Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(UnidadMedidaInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(UnidadMedidaUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idUnidadMedida, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
