using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;

namespace Maestranza.CSL.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IProyectoFlujoServicio _proyectoFlujoServicio;

    public HomeController(ILogger<HomeController> logger, IProyectoFlujoServicio proyectoFlujoServicio)
    {
        _logger = logger;
        _proyectoFlujoServicio = proyectoFlujoServicio;
    }

    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!isSuperAdmin && !HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> DashboardComercial(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        var esAdminEmpresa = HttpContext.Session.GetInt32(SessionKeys.IsAdminEmpresa) == 1
            || HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        var data = await _proyectoFlujoServicio.ObtenerDashboardAsync(tenantId.Value, usuarioId.Value, esAdminEmpresa, cancellationToken);
        return Json(data);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
