using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Tenant;

namespace Maestranza.BL.Servicios;

/// <summary>Implementación cuando no hay PostgreSQL configurado.</summary>
public sealed class SuperAdminTenantServicioSinBase : ISuperAdminTenantServicio
{
    public Task<ResultadoServicio<TenantCreadoDto>> CrearTenantConAdministradorAsync(
        TenantAltaSolicitud solicitud,
        long actorUsuarioId) =>
        Task.FromResult(ResultadoServicio<TenantCreadoDto>.Fail(
            "No hay cadena de conexion de base de datos configurada (ConnectionStrings:Maestranza)."));
}
