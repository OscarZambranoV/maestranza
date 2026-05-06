using Maestranza.Compartido.Planes;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class PlanAdminRepositorioNulo : IPlanAdminRepositorio
{
    private static readonly IReadOnlyList<PlanSuscripcionListaDto> Vacio = Array.Empty<PlanSuscripcionListaDto>();

    public Task<IReadOnlyList<PlanSuscripcionListaDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Vacio);

    public Task<PlanSuscripcionListaDto?> ObtenerAsync(long idPlan, CancellationToken cancellationToken = default) =>
        Task.FromResult<PlanSuscripcionListaDto?>(null);

    public Task<PlanSuscripcionListaDto?> ObtenerActivoPorTextoPlanAsync(
        string textoPlan,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<PlanSuscripcionListaDto?>(null);

    public Task<long> GuardarAsync(PlanSuscripcionPersistenciaDto fila, CancellationToken cancellationToken = default) =>
        Task.FromResult(0L);

    public Task<int> ContarUsoSuscripcionPorPlanAsync(long idPlan, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<int> MarcarInhabilitadoAsync(long idPlan, long usuarioAccion, CancellationToken cancellationToken = default) =>
        Task.FromResult(0);

    public Task<bool> ExisteOtroPlanHabilitadoAsync(string plan, long excludeId, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
