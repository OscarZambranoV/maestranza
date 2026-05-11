using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class CotizacionRepositorioNulo : ICotizacionRepositorio
{
    public Task<IReadOnlyList<CotizacionListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<CotizacionListaItemDto>>(Array.Empty<CotizacionListaItemDto>());

    public Task<CotizacionDetalleDto?> ObtenerAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default) =>
        Task.FromResult<CotizacionDetalleDto?>(null);

    public Task<CotizacionCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult(new CotizacionCatalogosDto());

    public Task<int> ActualizarCabeceraAsync(CotizacionSaveRow row, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<long> GuardarLineaAsync(LineaCotizacionSaveRow row, CancellationToken cancellationToken = default) => Task.FromResult(0L);
    public Task<int> EliminarLineaAsync(long tenantId, long lineaId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task RecalcularTotalesAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<int> CambiarEstadoAsync(long tenantId, long cotizacionId, string estado, long usuarioAccion, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<int> EnviarAEvaluacionAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<int> AprobarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<int> RechazarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) => Task.FromResult(0);
    public Task<bool> TieneAprobacionInternaAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default) => Task.FromResult(false);
    public Task CerrarOportunidadComoGanadaAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.CompletedTask;
    public Task<long?> ObtenerProyectoPorCotizacionAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default) => Task.FromResult<long?>(null);
    public Task<long> CrearProyectoDesdeCotizacionAsync(long tenantId, long cotizacionId, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.FromResult(0L);
    public Task<int> SembrarPlanificacionInicialAsync(long tenantId, long proyectoId, long usuarioAccion, CancellationToken cancellationToken = default) => Task.FromResult(0);
}
