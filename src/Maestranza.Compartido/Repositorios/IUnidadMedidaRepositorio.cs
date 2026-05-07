using Maestranza.Compartido.Organizacion;

namespace Maestranza.Compartido.Repositorios;

public interface IUnidadMedidaRepositorio
{
    Task<IReadOnlyList<UnidadMedidaListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<UnidadMedidaListaItemDto?> ObtenerPorTenantAsync(long idUnidadMedida, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(UnidadMedidaInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(UnidadMedidaUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idUnidadMedida, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class UnidadMedidaInsertRow
{
    public long TenantId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int Decimales { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class UnidadMedidaUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int Decimales { get; init; }
    public long UsuarioModificacion { get; init; }
}
