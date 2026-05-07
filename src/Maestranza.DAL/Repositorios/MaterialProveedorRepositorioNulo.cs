using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class MaterialProveedorRepositorioNulo : IMaterialProveedorRepositorio
{
    private static readonly IReadOnlyList<MaterialProveedorItemDto> VacioLista = Array.Empty<MaterialProveedorItemDto>();

    public Task<IReadOnlyList<MaterialProveedorItemDto>> ListarPorMaterialAsync(long materialId, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(VacioLista);

    public Task<MaterialProveedorItemDto?> ObtenerAsync(long id, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<MaterialProveedorItemDto?>(null);

    public Task<bool> ExisteCombinacionMaterialProveedorAsync(long tenantId, long materialId, long proveedorId, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<int> DesmarcarPreferidosAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<long> InsertarAsync(MaterialProveedorInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(MaterialProveedorUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long id, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
