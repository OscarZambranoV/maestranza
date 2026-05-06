using Maestranza.CSL.Models;
using Maestranza.Geografia;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

/// <summary>Catálogos geográficos estáticos (Chile).</summary>
public sealed class GeoController : Controller
{
    [HttpGet]
    public IActionResult ChileRegiones()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return Unauthorized();
        }

        var esSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!esSuperAdmin && !HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
        {
            return Unauthorized();
        }

        return Json(RepositorioChile.ObtenerRegionesYComunas());
    }
}
