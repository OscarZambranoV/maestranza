using Maestranza.BL.Correo;
using Maestranza.BL.Servicios;
using Maestranza.Compartido.Autenticacion;
using Maestranza.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Maestranza.BL;

public static class InyeccionDependencias
{
    public static IServiceCollection AddCapaNegocio(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Maestranza");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddCapaDatos();
            services.AddSingleton<ISuperAdminTenantServicio, SuperAdminTenantServicioSinBase>();
        }
        else
        {
            services.AddCapaDatosPostgreSql(connectionString);
            services.AddScoped<ISuperAdminTenantServicio, SuperAdminTenantServicio>();
        }

        services.Configure<PasswordRecoverySettings>(configuration.GetSection("PasswordRecovery"));
        services.AddScoped<IEmailSender, EmailNuloRemitente>();
        services.AddScoped<IAuthServicio, AuthServicio>();
        services.AddScoped<IEmpresaSesionServicio, EmpresaSesionServicio>();
        services.AddScoped<ISuscripcionTenantEstadoServicio, SuscripcionTenantEstadoServicio>();

        services.AddScoped<IProductoServicio, ProductoServicio>();
        services.AddScoped<IPagoEmpresaServicio, PagoEmpresaServicio>();
        services.AddScoped<IPagoClienteServicio, PagoClienteServicio>();
        services.AddScoped<IOportunidadServicio, OportunidadServicio>();
        services.AddScoped<IProyectoFlujoServicio, ProyectoFlujoServicio>();
        services.AddScoped<IAprobacionOportunidadServicio, AprobacionOportunidadServicio>();
        services.AddScoped<IAdjuntoServicio, AdjuntoServicio>();
        services.AddScoped<IOrigenOportunidadServicio, OrigenOportunidadServicio>();
        services.AddScoped<IEstadoOportunidadServicio, EstadoOportunidadServicio>();
        services.AddScoped<IProveedorServicio, ProveedorServicio>();
        services.AddScoped<IGiroServicio, GiroServicio>();
        services.AddScoped<IClienteServicio, ClienteServicio>();
        services.AddScoped<IPlanAdminServicio, PlanAdminServicio>();
        services.AddScoped<IDepartamentoServicio, DepartamentoServicio>();
        services.AddScoped<IRolServicio, RolServicio>();
        services.AddScoped<IUsuarioServicio, UsuarioServicio>();
        services.AddScoped<IUnidadMedidaServicio, UnidadMedidaServicio>();
        services.AddScoped<ICategoriaMaterialServicio, CategoriaMaterialServicio>();
        services.AddScoped<ICategoriaManoObraServicio, CategoriaManoObraServicio>();
        services.AddScoped<ICotizacionServicio, CotizacionServicio>();
        services.AddScoped<IMaterialServicio, MaterialServicio>();
        services.AddScoped<IMaterialProveedorServicio, MaterialProveedorServicio>();
        services.AddScoped<IFormaPagoServicio, FormaPagoServicio>();
        services.AddScoped<IRecargoCategoriaManoObraServicio, RecargoCategoriaManoObraServicio>();
        return services;
    }
}
