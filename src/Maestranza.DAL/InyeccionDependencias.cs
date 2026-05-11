using System.Data;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Maestranza.DAL.Repositorios;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Maestranza.DAL;

public static class InyeccionDependencias
{
    /// <summary>Repositorios en memoria (producto semilla).</summary>
    public static IServiceCollection AddCapaDatos(this IServiceCollection services)
    {
        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        services.AddScoped<IPagoEmpresaRepositorio, PagoEmpresaRepositorioNulo>();
        services.AddScoped<IPagoClienteRepositorio, PagoClienteRepositorioNulo>();
        services.AddScoped<IPlanAdminRepositorio, PlanAdminRepositorioNulo>();
        services.AddScoped<IClienteListaRepositorio, ClienteListaRepositorioNulo>();
        services.AddScoped<IOportunidadRepositorio, OportunidadRepositorioNulo>();
        services.AddScoped<IProyectoFlujoRepositorio, ProyectoFlujoRepositorioNulo>();
        services.AddScoped<IAprobacionOportunidadRepositorio, AprobacionOportunidadRepositorioNulo>();
        services.AddScoped<IAdjuntoRepositorio, AdjuntoRepositorioNulo>();
        services.AddScoped<IOrigenOportunidadRepositorio, OrigenOportunidadRepositorioNulo>();
        services.AddScoped<IEstadoOportunidadRepositorio, EstadoOportunidadRepositorioNulo>();
        services.AddScoped<IProveedorRepositorio, ProveedorRepositorioNulo>();
        services.AddScoped<IGiroRepositorio, GiroRepositorioNulo>();
        services.AddScoped<IClienteRepositorio, ClienteRepositorioNulo>();
        services.AddScoped<ISuscripcionTenantEstadoRepositorio, SuscripcionTenantEstadoRepositorioNulo>();
        services.AddScoped<IDepartamentoRepositorio, DepartamentoRepositorioNulo>();
        services.AddScoped<IRolRepositorio, RolRepositorioNulo>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorioNulo>();
        services.AddScoped<IUnidadMedidaRepositorio, UnidadMedidaRepositorioNulo>();
        services.AddScoped<ICategoriaMaterialRepositorio, CategoriaMaterialRepositorioNulo>();
        services.AddScoped<ICategoriaManoObraRepositorio, CategoriaManoObraRepositorioNulo>();
        services.AddScoped<ICotizacionRepositorio, CotizacionRepositorioNulo>();
        services.AddScoped<IMaterialRepositorio, MaterialRepositorioNulo>();
        services.AddScoped<IMaterialProveedorRepositorio, MaterialProveedorRepositorioNulo>();
        services.AddScoped<IFormaPagoRepositorio, FormaPagoRepositorioNulo>();
        services.AddScoped<IRecargoCategoriaManoObraRepositorio, RecargoCategoriaManoObraRepositorioNulo>();
        return services;
    }

    /// <summary>PostgreSQL (autenticacion y consultas MaestranzaBeta).</summary>
    public static IServiceCollection AddCapaDatosPostgreSql(this IServiceCollection services, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Cadena de conexion vacia.", nameof(connectionString));
        }

        services.AddScoped<IDbConnection>(_ => new NpgsqlConnection(connectionString));
        services.AddScoped<IDbSession, DbSession>();

        services.AddScoped<IAuthRepositorio, AuthRepositorio>();
        services.AddScoped<IPasswordRecoveryRepositorio, PasswordRecoveryRepositorio>();
        services.AddScoped<IEmpresaConsultaRepositorio, EmpresaConsultaRepositorio>();
        services.AddScoped<ITenantAltaRepositorio, TenantAltaRepositorio>();
        services.AddScoped<IPagoEmpresaRepositorio, PagoEmpresaRepositorio>();
        services.AddScoped<IPagoClienteRepositorio, PagoClienteRepositorio>();
        services.AddScoped<IClienteListaRepositorio, ClienteListaRepositorio>();
        services.AddScoped<IOportunidadRepositorio, OportunidadRepositorio>();
        services.AddScoped<IProyectoFlujoRepositorio, ProyectoFlujoRepositorio>();
        services.AddScoped<IAprobacionOportunidadRepositorio, AprobacionOportunidadRepositorio>();
        services.AddScoped<IAdjuntoRepositorio, AdjuntoRepositorio>();
        services.AddScoped<IOrigenOportunidadRepositorio, OrigenOportunidadRepositorio>();
        services.AddScoped<IEstadoOportunidadRepositorio, EstadoOportunidadRepositorio>();
        services.AddScoped<IProveedorRepositorio, ProveedorRepositorio>();
        services.AddScoped<IGiroRepositorio, GiroRepositorio>();
        services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
        services.AddScoped<IPlanAdminRepositorio, PlanAdminRepositorio>();
        services.AddScoped<ISuscripcionTenantEstadoRepositorio, SuscripcionTenantEstadoRepositorio>();
        services.AddScoped<IDepartamentoRepositorio, DepartamentoRepositorio>();
        services.AddScoped<IRolRepositorio, RolRepositorio>();
        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IUnidadMedidaRepositorio, UnidadMedidaRepositorio>();
        services.AddScoped<ICategoriaMaterialRepositorio, CategoriaMaterialRepositorio>();
        services.AddScoped<ICategoriaManoObraRepositorio, CategoriaManoObraRepositorio>();
        services.AddScoped<ICotizacionRepositorio, CotizacionRepositorio>();
        services.AddScoped<IMaterialRepositorio, MaterialRepositorio>();
        services.AddScoped<IMaterialProveedorRepositorio, MaterialProveedorRepositorio>();

        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        services.AddScoped<IFormaPagoRepositorio, FormaPagoRepositorio>();
        services.AddScoped<IRecargoCategoriaManoObraRepositorio, RecargoCategoriaManoObraRepositorio>();
        return services;
    }
}
