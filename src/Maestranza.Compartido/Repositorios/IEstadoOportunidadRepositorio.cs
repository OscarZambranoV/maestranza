using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IEstadoOportunidadRepositorio
{
    Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<EstadoOportunidadListaItemDto?> ObtenerPorTenantAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadoPorOportunidadAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(EstadoOportunidadInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(EstadoOportunidadUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idEstado, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class EstadoOportunidadInsertRow
{
    public long TenantId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool bEsEstadoSistema { get; init; }
    public bool bEsEstadoFinal { get; init; }
    public string? Color { get; init; }
    public string? Descripcion { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class EstadoOportunidadUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool bEsEstadoFinal { get; init; }
    public string? Color { get; init; }
    public string? Descripcion { get; init; }
    public long UsuarioModificacion { get; init; }
}
