using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class ProveedorRepositorioNulo : IProveedorRepositorio
{
    private static readonly IReadOnlyList<ProveedorListaItemDto> VacioLista = Array.Empty<ProveedorListaItemDto>();

    public Task<IReadOnlyList<ProveedorListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<ProveedorDetalleDto?> ObtenerPorTenantAsync(long idProveedor, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ProveedorDetalleDto?>(null);

    public Task<bool> ExisteRutOtroAsync(long tenantId, string rutSinDv, string digitoVerificador, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteRazonSocialOtroAsync(long tenantId, string razonSocialNormalizada, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> TieneOrdenCompraActivaAsync(long proveedorId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(ProveedorInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(ProveedorUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long proveedorId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
