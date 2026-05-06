using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.Compartido.Autenticacion;

namespace Maestranza.CSL.Seguridad;

/// <summary>
/// Quita empresa de sesión si el usuario no es super admin y la suscripción dejó de estar operativa
/// (p. ej. Pausada por falta de pago según propuestabd.md, suscripción y pagos de plataforma).
/// </summary>
public sealed class ValidarSuscripcionEmpresaMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ValidarSuscripcionEmpresaMiddleware> _logger;

    public ValidarSuscripcionEmpresaMiddleware(
        RequestDelegate next,
        ILogger<ValidarSuscripcionEmpresaMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServiceScopeFactory scopeFactory)
    {
        if (!DebeEvaluar(context))
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        await context.Session.LoadAsync().ConfigureAwait(false);

        var session = context.Session;
        var uid = session.GetInt32(SessionKeys.UserId);
        var empresaId = session.GetInt32(SessionKeys.EmpresaId);
        var esSa = session.GetInt32(SessionKeys.IsSuperAdmin) == 1;

        if (!uid.HasValue || !empresaId.HasValue || esSa)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthServicio>();

        EmpresaAccessStatusDto? estado;
        try
        {
            estado = await auth
                .ObtenerAccesoEmpresaAsync(uid.Value, empresaId.Value, esSuperAdmin: false)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "ValidarSuscripcionEmpresaMiddleware: consulta acceso empresa falló.");
            await _next(context).ConfigureAwait(false);
            return;
        }

        if (estado is not null && estado.PuedeOperar == 1)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        var msg = estado?.MotivoBloqueo ?? "La empresa ya no tiene acceso operativo.";

        session.Remove(SessionKeys.EmpresaId);
        session.Remove(SessionKeys.EmpresaNombre);
        session.Remove(SessionKeys.EmpresaLogoUrl);
        session.Remove(SessionKeys.IsAdminEmpresa);
        session.SetString(SessionKeys.SuscripcionFlashMessage, msg);

        var basePath = context.Request.PathBase.HasValue ? context.Request.PathBase.Value! : string.Empty;
        context.Response.Redirect($"{basePath}/Auth/Login?reselect=1");
    }

    private static bool DebeEvaluar(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsPost(context.Request.Method))
        {
            return false;
        }

        var path = context.Request.Path.Value ?? string.Empty;

        if (EsRecursoEstatico(path))
        {
            return false;
        }

        return true;
    }

    private static bool EsRecursoEstatico(string path)
    {
        if (path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var ext = System.IO.Path.GetExtension(path);
        return ext is ".js" or ".css" or ".map" or ".ico" or ".png" or ".jpg" or ".svg" or ".woff2";
    }
}
