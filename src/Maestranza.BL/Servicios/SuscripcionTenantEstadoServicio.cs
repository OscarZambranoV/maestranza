using System.Globalization;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public interface ISuscripcionTenantEstadoServicio
{
    Task<ResultadoServicio<bool>> CambiarEstadoSuscripcionVigenteAsync(
        long tenantId,
        string estadoSolicitado,
        string? motivo,
        long usuarioSuperAdminId);
}

public sealed class SuscripcionTenantEstadoServicio : ISuscripcionTenantEstadoServicio
{
    private readonly ISuscripcionTenantEstadoRepositorio _repositorio;

    public SuscripcionTenantEstadoServicio(ISuscripcionTenantEstadoRepositorio repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<ResultadoServicio<bool>> CambiarEstadoSuscripcionVigenteAsync(
        long tenantId,
        string estadoSolicitado,
        string? motivo,
        long usuarioSuperAdminId)
    {
        var raw = (estadoSolicitado ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(raw))
        {
            return ResultadoServicio<bool>.Fail("Indique el estado de la suscripción.");
        }

        var titulo = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(raw.ToLowerInvariant());
        if (titulo != "Activa" && titulo != "Pausada" && titulo != "Suspendida")
        {
            return ResultadoServicio<bool>.Fail(
                "Solo se permite Activa (reanudar), Pausada o Suspendida (incumplimiento de pago).");
        }

        var n = await _repositorio
            .ActualizarEstadoSuscripcionVigenteAsync(tenantId, titulo, motivo, usuarioSuperAdminId)
            .ConfigureAwait(false);

        if (n < 1)
        {
            return ResultadoServicio<bool>.Fail("No hay suscripción habilitada vigente para esta empresa.");
        }

        return ResultadoServicio<bool>.Ok(true);
    }
}
