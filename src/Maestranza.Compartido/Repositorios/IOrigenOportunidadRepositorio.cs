using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IOrigenOportunidadRepositorio
{
    Task<IReadOnlyList<OrigenOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<OrigenOportunidadListaItemDto?> ObtenerPorTenantAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadoPorOportunidadAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(OrigenOportunidadInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(OrigenOportunidadUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idOrigen, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class OrigenOportunidadInsertRow
{
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class OrigenOportunidadUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long UsuarioModificacion { get; init; }
}
