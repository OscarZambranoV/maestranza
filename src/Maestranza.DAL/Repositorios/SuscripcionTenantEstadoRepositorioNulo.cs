using Maestranza.Compartido.Repositorios;

namespace Maestranza.DAL.Repositorios;

public sealed class SuscripcionTenantEstadoRepositorioNulo : ISuscripcionTenantEstadoRepositorio
{
    public Task<int> ActualizarEstadoSuscripcionVigenteAsync(
        long tenantId,
        string estadoNormalizado,
        string? motivo,
        long usuarioSuperAdminId)
        => Task.FromResult(0);
}
