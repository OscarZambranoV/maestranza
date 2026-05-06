using Maestranza.Compartido.Comercial;

namespace Maestranza.Compartido.Repositorios;

public interface IClienteRepositorio
{
    Task<IReadOnlyList<ClienteListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<ClienteDetalleDto?> ObtenerPorTenantAsync(long idCliente, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRutOtroAsync(long tenantId, string rutSinDv, string digitoVerificador, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> ExisteRazonSocialOtroAsync(long tenantId, string razonSocialNormalizada, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> TieneReferenciasActivasAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(ClienteInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(ClienteUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DireccionClienteItemDto>> ListarDireccionesPorClienteAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarDireccionAsync(DireccionClienteInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarDireccionAsync(DireccionClienteUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> DesmarcarPrincipalOtrasDireccionesAsync(long clienteId, long tenantId, long? exceptoIdDireccion, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<int> ReasignarPrincipalPrimeraDireccionPorClienteAsync(
        long clienteId,
        long tenantId,
        long usuarioModificacion,
        CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadaDireccionAsync(long idDireccion, long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadasTodasDireccionesClienteAsync(long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class ClienteInsertRow
{
    public long TenantId { get; init; }
    public string? Rut { get; init; }
    public string? DigitoVerificador { get; init; }
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoCliente { get; init; } = string.Empty;
    public string? SegmentoComercial { get; init; }
    public string? Email { get; init; }
    public string? Telefono { get; init; }
    public string? SitioWeb { get; init; }
    public string? Notas { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class ClienteUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string? Rut { get; init; }
    public string? DigitoVerificador { get; init; }
    public string RazonSocial { get; init; } = string.Empty;
    public string? NombreFantasia { get; init; }
    public string? Giro { get; init; }
    public string TipoCliente { get; init; } = string.Empty;
    public string? SegmentoComercial { get; init; }
    public string? Email { get; init; }
    public string? Telefono { get; init; }
    public string? SitioWeb { get; init; }
    public string? Notas { get; init; }
    public long UsuarioModificacion { get; init; }
}

public sealed class DireccionClienteInsertRow
{
    public long TenantId { get; init; }
    public long ClienteId { get; init; }
    public string TipoDireccion { get; init; } = string.Empty;
    public string? Calle { get; init; }
    public string? Numero { get; init; }
    public string? Departamento { get; init; }
    public string? Region { get; init; }
    public string? Comuna { get; init; }
    public string? Pais { get; init; }
    public short EsPrincipal { get; init; }
    public string? Notas { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class DireccionClienteUpdateRow
{
    public long Id { get; init; }
    public long ClienteId { get; init; }
    public long TenantId { get; init; }
    public string TipoDireccion { get; init; } = string.Empty;
    public string? Calle { get; init; }
    public string? Numero { get; init; }
    public string? Departamento { get; init; }
    public string? Region { get; init; }
    public string? Comuna { get; init; }
    public string? Pais { get; init; }
    public short EsPrincipal { get; init; }
    public string? Notas { get; init; }
    public long UsuarioModificacion { get; init; }
}
