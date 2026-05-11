using Maestranza.Compartido.Organizacion;

namespace Maestranza.Compartido.Repositorios;

public interface IFormaPagoRepositorio
{
    Task<IReadOnlyList<FormaPagoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<FormaPagoListaItemDto?> ObtenerPorTenantAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default);

    Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default);

    Task<bool> EstaUsadaEnCotizacionAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default);

    Task<long> InsertarAsync(FormaPagoInsertRow row, CancellationToken cancellationToken = default);

    Task<int> ActualizarAsync(FormaPagoUpdateRow row, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idFormaPago, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default);
}

public sealed class FormaPagoInsertRow
{
    public long TenantId { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public int? DiasVencimiento { get; init; }
    public decimal? PorcentajeAnticipo { get; init; }
    public int? NumeroCuotas { get; init; }
    public int? IntervaloDiasCuotas { get; init; }
    public string? TextoPlantilla { get; init; }
    public int Orden { get; init; }
    public long UsuarioCreacion { get; init; }
}

public sealed class FormaPagoUpdateRow
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public int? DiasVencimiento { get; init; }
    public decimal? PorcentajeAnticipo { get; init; }
    public int? NumeroCuotas { get; init; }
    public int? IntervaloDiasCuotas { get; init; }
    public string? TextoPlantilla { get; init; }
    public int Orden { get; init; }
    public long UsuarioModificacion { get; init; }
}