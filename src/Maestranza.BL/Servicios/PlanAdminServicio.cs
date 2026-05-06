using Maestranza.BL.Modelos.Planes;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Planes;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public sealed class PlanAdminServicio : IPlanAdminServicio
{
    private readonly IPlanAdminRepositorio _repo;

    public PlanAdminServicio(IPlanAdminRepositorio repo) =>
        _repo = repo;

    public Task<IReadOnlyList<PlanSuscripcionListaDto>> ListarAsync(CancellationToken cancellationToken = default) =>
        _repo.ListarAsync(cancellationToken);

    public Task<PlanSuscripcionListaDto?> ObtenerAsync(long idPlan, CancellationToken cancellationToken = default) =>
        idPlan <= 0 ? Task.FromResult<PlanSuscripcionListaDto?>(null) : _repo.ObtenerAsync(idPlan, cancellationToken);

    public Task<PlanSuscripcionListaDto?> ObtenerActivoPorTextoPlanAsync(
        string textoPlan,
        CancellationToken cancellationToken = default) =>
        _repo.ObtenerActivoPorTextoPlanAsync(textoPlan, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(
        PlanAdminGuardarSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(solicitud.Plan))
        {
            return ResultadoServicio<long>.Fail("El plan es obligatorio (mismo texto que SuscripcionTenant.Plan).");
        }

        var textoPlan = solicitud.Plan.Trim();
        var titulo = string.IsNullOrWhiteSpace(solicitud.Titulo) ? textoPlan : solicitud.Titulo.Trim();

        if (textoPlan.Length > 40)
        {
            return ResultadoServicio<long>.Fail("Plan admite como maximo 40 caracteres.");
        }

        if (titulo.Length > 120)
        {
            return ResultadoServicio<long>.Fail("Titulo admite como maximo 120 caracteres.");
        }

        if (solicitud.Descripcion is { Length: > 8000 })
        {
            return ResultadoServicio<long>.Fail("La descripcion es demasiado larga.");
        }

        if (solicitud.MontoMensualReferencia < 0)
        {
            return ResultadoServicio<long>.Fail("El monto de referencia no puede ser negativo.");
        }

        if (solicitud.LimiteUsuariosReferencia.HasValue && solicitud.LimiteUsuariosReferencia.Value < 1)
        {
            return ResultadoServicio<long>.Fail(
                "El cupo usuarios referencia debe ser mayor o igual a 1 cuando se especifica.");
        }

        if (solicitud.Orden < 0 || solicitud.Orden > 999_999)
        {
            return ResultadoServicio<long>.Fail("El orden debe ser un valor entre 0 y 999999.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<long>.Fail("Usuario invalido.");
        }

        var existeOtro = await _repo
            .ExisteOtroPlanHabilitadoAsync(textoPlan, solicitud.IdPlan, cancellationToken)
            .ConfigureAwait(false);

        if (existeOtro)
        {
            return ResultadoServicio<long>.Fail("Ya existe otro plan habilitado con el mismo texto Plan.");
        }

        var id = await _repo
            .GuardarAsync(
                new PlanSuscripcionPersistenciaDto(
                    solicitud.IdPlan,
                    textoPlan,
                    titulo,
                    string.IsNullOrWhiteSpace(solicitud.Descripcion) ? null : solicitud.Descripcion.Trim(),
                    solicitud.MontoMensualReferencia,
                    solicitud.LimiteUsuariosReferencia,
                    solicitud.Orden,
                    solicitud.Activo,
                    solicitud.UsuarioAccion),
                cancellationToken)
            .ConfigureAwait(false);

        return id > 0
            ? ResultadoServicio<long>.Ok(id)
            : ResultadoServicio<long>.Fail("No se pudo guardar el plan. Verifica que exista y este habilitado.");
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idPlan,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idPlan <= 0)
        {
            return ResultadoServicio<bool>.Fail("Plan invalido.");
        }

        if (usuarioAccion <= 0)
        {
            return ResultadoServicio<bool>.Fail("Usuario invalido.");
        }

        var enUso = await _repo.ContarUsoSuscripcionPorPlanAsync(idPlan, cancellationToken).ConfigureAwait(false);
        if (enUso > 0)
        {
            return ResultadoServicio<bool>.Fail(
                "No se puede eliminar: existen suscripciones habitadas cuyo Plan coincide con este catalogo.");
        }

        var rows = await _repo.MarcarInhabilitadoAsync(idPlan, usuarioAccion, cancellationToken).ConfigureAwait(false);

        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el plan o ya estaba inhabilitado.");
    }
}
