namespace Maestranza.Compartido.Repositorios;

/// <summary>Actualización del estado de la fila vigente en SuscripcionTenant por tenant.</summary>
public interface ISuscripcionTenantEstadoRepositorio
{
    /// <summary>Filas afectadas: 1 si existe suscripción vigente habilitada, 0 si no.</summary>
    Task<int> ActualizarEstadoSuscripcionVigenteAsync(
        long tenantId,
        string estadoNormalizado,
        string? motivo,
        long usuarioSuperAdminId);
}
