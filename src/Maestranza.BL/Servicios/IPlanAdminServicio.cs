using Maestranza.BL.Modelos.Planes;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Planes;

namespace Maestranza.BL.Servicios;

public interface IPlanAdminServicio
{
    Task<IReadOnlyList<PlanSuscripcionListaDto>> ListarAsync(CancellationToken cancellationToken = default);

    Task<PlanSuscripcionListaDto?> ObtenerAsync(long idPlan, CancellationToken cancellationToken = default);

    Task<PlanSuscripcionListaDto?> ObtenerActivoPorTextoPlanAsync(
        string textoPlan,
        CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(PlanAdminGuardarSolicitud solicitud, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idPlan, long usuarioAccion, CancellationToken cancellationToken = default);
}
