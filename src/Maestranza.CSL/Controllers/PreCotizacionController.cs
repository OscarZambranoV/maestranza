using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class PreCotizacionController : Controller
{
    [HttpGet]
    public IActionResult Index() => RedirectToAction("Index", "Cotizacion");
}
