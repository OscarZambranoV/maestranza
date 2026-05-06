using Maestranza.Compartido.Planes;

namespace Maestranza.Compartido.Repositorios;

public sealed record PlanSuscripcionPersistenciaDto(
    long Id,
    string Plan,
    string Titulo,
    string? Descripcion,
    decimal MontoMensualReferencia,
    int? LimiteUsuariosReferencia,
    int Orden,
    bool Activo,
    long UsuarioAccion);

public interface IPlanAdminRepositorio
{
    Task<IReadOnlyList<PlanSuscripcionListaDto>> ListarAsync(CancellationToken cancellationToken = default);

    Task<PlanSuscripcionListaDto?> ObtenerAsync(long idPlan, CancellationToken cancellationToken = default);

    /// <summary>Plan catálogo activo por texto igual a SuscripcionTenant.Plan.</summary>
    Task<PlanSuscripcionListaDto?> ObtenerActivoPorTextoPlanAsync(
        string textoPlan,
        CancellationToken cancellationToken = default);

    Task<long> GuardarAsync(PlanSuscripcionPersistenciaDto fila, CancellationToken cancellationToken = default);

    Task<int> ContarUsoSuscripcionPorPlanAsync(long idPlan, CancellationToken cancellationToken = default);

    Task<int> MarcarInhabilitadoAsync(long idPlan, long usuarioAccion, CancellationToken cancellationToken = default);

    /// <summary>Otro plan habilitado ya usa el mismo texto Plan (trim/lower).</summary>
    Task<bool> ExisteOtroPlanHabilitadoAsync(string plan, long excludeId, CancellationToken cancellationToken = default);
}
