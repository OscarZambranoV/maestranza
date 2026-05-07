using Maestranza.Compartido.Repositorios;
using Maestranza.Compartido.Roles;

namespace Maestranza.DAL.Repositorios;

public sealed class RolRepositorioNulo : IRolRepositorio
{
    public Task<IReadOnlyList<RolListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RolListaItemDto>>(Array.Empty<RolListaItemDto>());

    public Task<RolDetalleDto?> ObtenerPorTenantAsync(long idRol, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<RolDetalleDto?>(null);

    public Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> EstaUsadoPorUsuarioRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long> InsertarAsync(RolInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ActualizarAsync(RolUpdateRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<IReadOnlyList<RolPermisoDto>> ListarPermisosPorRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<RolPermisoDto>>(Array.Empty<RolPermisoDto>());

    public Task<int> DeshabilitarPermisosRolAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> InsertarPermisoRolAsync(RolPermisoInsertRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
