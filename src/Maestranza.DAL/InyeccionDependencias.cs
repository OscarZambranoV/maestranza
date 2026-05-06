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
        services.AddScoped<IPlanAdminRepositorio, PlanAdminRepositorioNulo>();
        services.AddScoped<IClienteListaRepositorio, ClienteListaRepositorioNulo>();
        services.AddScoped<IOportunidadRepositorio, OportunidadRepositorioNulo>();
        services.AddScoped<IProveedorRepositorio, ProveedorRepositorioNulo>();
        services.AddScoped<IClienteRepositorio, ClienteRepositorioNulo>();
        services.AddScoped<ISuscripcionTenantEstadoRepositorio, SuscripcionTenantEstadoRepositorioNulo>();
        return services;
    }

    /// <summary>PostgreSQL (autenticación y consultas MaestranzaBeta).</summary>
    public static IServiceCollection AddCapaDatosPostgreSql(this IServiceCollection services, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Cadena de conexión vacía.", nameof(connectionString));
        }

        services.AddScoped<IDbConnection>(_ => new NpgsqlConnection(connectionString));
        services.AddScoped<IDbSession, DbSession>();

        services.AddScoped<IAuthRepositorio, AuthRepositorio>();
        services.AddScoped<IPasswordRecoveryRepositorio, PasswordRecoveryRepositorio>();
        services.AddScoped<IEmpresaConsultaRepositorio, EmpresaConsultaRepositorio>();
        services.AddScoped<ITenantAltaRepositorio, TenantAltaRepositorio>();
        services.AddScoped<IPagoEmpresaRepositorio, PagoEmpresaRepositorio>();
        services.AddScoped<IClienteListaRepositorio, ClienteListaRepositorio>();
        services.AddScoped<IOportunidadRepositorio, OportunidadRepositorio>();
        services.AddScoped<IProveedorRepositorio, ProveedorRepositorio>();
        services.AddScoped<IClienteRepositorio, ClienteRepositorio>();
        services.AddScoped<IPlanAdminRepositorio, PlanAdminRepositorio>();
        services.AddScoped<ISuscripcionTenantEstadoRepositorio, SuscripcionTenantEstadoRepositorio>();

        services.AddScoped<IProductoRepositorio, ProductoRepositorio>();
        return services;
    }
}
