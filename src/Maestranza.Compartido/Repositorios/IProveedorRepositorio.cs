using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IProveedorRepositorio
{
    Task<IReadOnlyList<ProveedorListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ProveedorDetalleDto?> ObtenerPorTenantAsync(long idProveedor, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRutOtroAsync(long tenantId, string rutSinDv, string digitoVerificador, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRazonSocialOtroAsync(long tenantId, string razonSocialNormalizada, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> TieneOrdenCompraActivaAsync(long proveedorId, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(ProveedorInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(ProveedorUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long proveedorId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class ProveedorInsertRow
{
    public long TenantId { get; init; }
    public string? Rut { get; init; }
    public string? DigitoVerificador { get; init; }
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoProveedor { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Telefono { get; init; }
    public string? SitioWeb { get; init; }
    public string? Dominio { get; init; }
    public string? Notas { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class ProveedorUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string? Rut { get; init; }
    public string? DigitoVerificador { get; init; }
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoProveedor { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string? Telefono { get; init; }
    public string? SitioWeb { get; init; }
    public string? Dominio { get; init; }
    public string? Notas { get; init; }
    public long UsuarioModificacion { get; init; }
}
