using Maestranza.Compartido.Roles;

namespace Maestranza.Compartido.Repositorios;

public interface IRolRepositorio
{
    Task<IReadOnlyList<RolListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<RolDetalleDto?> ObtenerPorTenantAsync(long idRol, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadoPorUsuarioRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(RolInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(RolUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RolPermisoDto>> ListarPermisosPorRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default);

    Task<int> DeshabilitarPermisosRolAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<int> InsertarPermisoRolAsync(RolPermisoInsertRow row, CancellationToken cancellationToken = default);
}

public sealed class RolInsertRow
{
    public long TenantId { get; init; }
    public string? Codigo { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int EsAdminTenant { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class RolUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string? Codigo { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int EsAdminTenant { get; init; }
    public int Activo { get; init; } = 1;
    public long UsuarioModificacion { get; init; }
}

public sealed class RolPermisoInsertRow
{
    public long TenantId { get; init; }
    public long RolId { get; init; }
    public long PermisoId { get; init; }
    public string Scope { get; init; } = "tenant";
    public long UsuarioCreacion { get; init; }
}
