using Maestranza.Compartido.PagosEmpresa;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class PagoEmpresaRepositorioNulo : IPagoEmpresaRepositorio
{
    private static readonly IReadOnlyList<PagoEmpresaFacturaListDto> Vacio =
        Array.Empty<PagoEmpresaFacturaListDto>();

    public Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarResumenTenantsActivosAsync(
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarHistorialAnioAsync(
        int idTenant,
        int anio,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<int> GuardarCalendarioTenantAsync(
        int idTenant,
        string tipoPagoDefault,
        int diaPagoDefault,
        int mesPagoDefault,
        bool cobroPrimerMesInmediato,
        long usuarioModificacion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<(long SuscripcionTenantId, long TenantId, decimal MontoMensual)?>
        ObtenerSuscripcionActivaEconomicaAsync(int idTenant, CancellationToken cancellationToken = default) =>
        Task.FromResult<(long SuscripcionTenantId, long TenantId, decimal MontoMensual)?>(null);

    public Task<int> UpsertMarcarPagadaAsync(
        long tenantId,
        long suscripcionTenantId,
        DateOnly periodo,
        DateOnly fechaPago,
        string metodoPago,
        string? numeroComprobante,
        string? observacion,
        decimal montoFacturado,
        long usuarioAccion,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarPorPagarAsync(int idTenant, DateOnly periodo, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);
}
