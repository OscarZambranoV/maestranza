using Maestranza.Compartido.Tenant;

namespace Maestranza.Compartido.Repositorios;

public interface ITenantAltaRepositorio
{
    /// <summary>Transacción completa: Tenant, SuscripcionTenant, roles (plantilla o mínimos), usuario admin, UsuarioRol.</summary>
    Task<TenantAltaOperacionResultado> CrearTenantConAdministradorAsync(
        TenantAltaSolicitud solicitud,
        string passwordHash,
        string slugFinal,
        long actorUsuarioId,
        decimal montoMensualSuscripcion,
        int? limiteUsuariosSuscripcion);
}
