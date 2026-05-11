using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class ProyectoFlujoRepositorioNulo : IProyectoFlujoRepositorio
{
    public Task<IReadOnlyList<ProyectoFlujoListItemDto>> ListarAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProyectoFlujoListItemDto>>(Array.Empty<ProyectoFlujoListItemDto>());

    public Task<ProyectoDashboardMetricasDto> ObtenerMetricasDashboardAsync(long tenantId, long usuarioId, bool esAdminEmpresa, CancellationToken cancellationToken = default) =>
        Task.FromResult(new ProyectoDashboardMetricasDto());

    public Task<IReadOnlyList<OportunidadPendienteAprobacionDto>> ListarPendientesAprobacionAsync(long tenantId, long usuarioId, bool esAdminEmpresa, int maxFilas, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OportunidadPendienteAprobacionDto>>(Array.Empty<OportunidadPendienteAprobacionDto>());

    public Task<ProyectoFlujoListItemDto?> ObtenerFlujoAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ProyectoFlujoListItemDto?>(null);

    public Task<IReadOnlyList<ProyectoFaseResumenDto>> ObtenerFasesAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProyectoFaseResumenDto>>(Array.Empty<ProyectoFaseResumenDto>());

    public Task<object?> ObtenerDetalleFaseAsync(long tenantId, string flujoId, string tipo, CancellationToken cancellationToken = default) =>
        Task.FromResult<object?>(null);

    public Task<IReadOnlyList<ClienteSelectorProyectoDto>> ListarClientesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ClienteSelectorProyectoDto>>(Array.Empty<ClienteSelectorProyectoDto>());

    public Task<IReadOnlyList<OportunidadOrigenProyectoDto>> ListarOrigenesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<OportunidadOrigenProyectoDto>>(Array.Empty<OportunidadOrigenProyectoDto>());

    public Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<DepartamentoSelectorDto>>(Array.Empty<DepartamentoSelectorDto>());

    public Task<IReadOnlyList<UsuarioSelectorProyectoDto>> ListarUsuariosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<UsuarioSelectorProyectoDto>>(Array.Empty<UsuarioSelectorProyectoDto>());

    public Task<long> CrearExpedienteComercialAsync(ExpedienteComercialCrearRow row, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<bool> ExisteExpedienteComercialAsync(long tenantId, long expedienteComercialId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<long?> ObtenerEstadoOportunidadIdPorCodigoAsync(long tenantId, string codigo, CancellationToken cancellationToken = default) =>
        Task.FromResult<long?>(null);

    public Task<long> InsertarOportunidadAsync(ProyectoIniciarOportunidadParametros p, long estadoOportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task ActualizarCodigoOportunidadAsync(long tenantId, long oportunidadId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<bool> ExisteClienteAsync(long tenantId, long clienteId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteOrigenAsync(long tenantId, long origenId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> SoportaClienteEnCotizacionAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<bool> ExisteFlujoAprobacionActivoAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task<IReadOnlyList<ProyectoEtapaAprobacionRow>> ListarEtapasAprobacionAsync(long tenantId, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<ProyectoEtapaAprobacionRow>>(Array.Empty<ProyectoEtapaAprobacionRow>());

    public Task<long?> ObtenerDepartamentoOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult<long?>(null);

    public Task<long> CrearFlujoAprobacionAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task InsertarPasosAprobacionAsync(long tenantId, long flujoId, IReadOnlyList<ProyectoEtapaAprobacionRow> etapas, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task ActualizarEstadoOportunidadAsync(long tenantId, long oportunidadId, long estadoId, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<ProyectoPasoAprobacionRow?> ObtenerPasoPendienteActualAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult<ProyectoPasoAprobacionRow?>(null);

    public Task<bool> UsuarioPuedeAprobarPasoAsync(long tenantId, long pasoId, long usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task AprobarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task RechazarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<bool> TienePasosPendientesAsync(long tenantId, long flujoId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public Task CerrarFlujoAprobacionAsync(long tenantId, long flujoId, string estadoFlujo, string? comentario, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    public Task<long?> ObtenerCotizacionPorOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        Task.FromResult<long?>(null);

    public Task<long> CrearCotizacionDesdeOportunidadAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<long> CrearCotizacionDirectaAsync(ProyectoIniciarCotizacionDirectaParametros p, decimal subtotal, decimal montoIva, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task ActualizarCodigoCotizacionAsync(long tenantId, long cotizacionId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
