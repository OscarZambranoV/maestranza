using Maestranza.CSL.Models;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class ProyectoController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!isSuperAdmin && !HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
        {
            return RedirectToAction("Index", "Empresa");
        }

        ViewData["Title"] = "Proyectos";
        return View();
    }
}
