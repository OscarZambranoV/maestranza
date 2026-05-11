using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IGiroRepositorio
{
    Task<IReadOnlyList<GiroListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<GiroListaItemDto?> ObtenerPorTenantAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteActivoAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadoPorProveedorAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(GiroInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(GiroUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarFavoritoAsync(GiroFavoritoUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idGiro, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class GiroInsertRow
{
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public int Orden { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class GiroUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public int Orden { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
    public long UsuarioModificacion { get; init; }
}

public sealed class GiroFavoritoUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
    public long UsuarioModificacion { get; init; }
}
