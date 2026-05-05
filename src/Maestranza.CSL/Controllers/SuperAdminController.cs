using Maestranza.BL.Servicios;
using Maestranza.Compartido.Tenant;
using Maestranza.CSL.Models;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class SuperAdminController : Controller
{
    private readonly IEmpresaSesionServicio _empresaSesion;
    private readonly ISuperAdminTenantServicio _tenantServicio;
    private readonly ILogger<SuperAdminController> _logger;

    public SuperAdminController(
        IEmpresaSesionServicio empresaSesion,
        ISuperAdminTenantServicio tenantServicio,
        ILogger<SuperAdminController> logger)
    {
        _empresaSesion = empresaSesion;
        _tenantServicio = tenantServicio;
        _logger = logger;
    }

    private bool EsSuperAdmin() =>
        HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue
        && HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;

    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!EsSuperAdmin())
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["Title"] = "Super Admin — empresas";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ListarTenants()
    {
        if (!EsSuperAdmin())
        {
            return Unauthorized();
        }

        try
        {
            var lista = await _empresaSesion.ListarParaSuperAdministradorAsync().ConfigureAwait(false);
            return Json(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ListarTenants falló");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "No se pudo obtener el listado de empresas." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CrearTenant([FromBody] TenantAltaSolicitud? solicitud)
    {
        if (!EsSuperAdmin())
        {
            return Unauthorized(new { success = false, message = "No autorizado." });
        }

        if (solicitud is null)
        {
            return BadRequest(new { success = false, message = "Datos vacíos." });
        }

        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!userId.HasValue)
        {
            return Unauthorized(new { success = false, message = "Sesión no válida." });
        }

        var resultado = await _tenantServicio
            .CrearTenantConAdministradorAsync(solicitud, userId.Value)
            .ConfigureAwait(false);

        if (!resultado.Success || resultado.Data is null)
        {
            return Json(new { success = false, message = resultado.Error ?? "Error al crear la empresa." });
        }

        return Json(new
        {
            success = true,
            message = $"Empresa creada (ID {resultado.Data.IdTenant}). El administrador puede iniciar sesión con {resultado.Data.AdminEmail} y la contraseña que ingresaste.",
            data = new
            {
                resultado.Data.IdTenant,
                resultado.Data.Slug,
                resultado.Data.AdminEmail
            }
        });
    }
}
