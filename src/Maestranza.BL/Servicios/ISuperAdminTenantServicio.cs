using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Tenant;

namespace Maestranza.BL.Servicios;

public interface ISuperAdminTenantServicio
{
    Task<ResultadoServicio<TenantCreadoDto>> CrearTenantConAdministradorAsync(
        TenantAltaSolicitud solicitud,
        long actorUsuarioId);
}

public sealed class TenantCreadoDto
{
    public long IdTenant { get; init; }
    public string Slug { get; init; } = string.Empty;

    /// <summary>Email del usuario administrador creado (para probar el login).</summary>
    public string AdminEmail { get; init; } = string.Empty;
}
