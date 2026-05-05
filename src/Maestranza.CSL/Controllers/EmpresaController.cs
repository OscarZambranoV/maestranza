using Microsoft.AspNetCore.Mvc;
using Maestranza.CSL.Models;

namespace Maestranza.CSL.Controllers;

public sealed class EmpresaController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        ViewData["Title"] = "Empresas";
        return View();
    }
}