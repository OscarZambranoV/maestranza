using Maestranza.Compartido.Organizacion;

namespace Maestranza.Compartido.Repositorios;

public interface IDepartamentoRepositorio
{
    Task<IReadOnlyList<DepartamentoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<DepartamentoListaItemDto?> ObtenerPorTenantAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadoPorUsuarioDepartamentoAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(DepartamentoInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(DepartamentoUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idDepartamento, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class DepartamentoInsertRow
{
    public long TenantId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? JefeDepartamentoId { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class DepartamentoUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? JefeDepartamentoId { get; init; }
    public long UsuarioModificacion { get; init; }
}
