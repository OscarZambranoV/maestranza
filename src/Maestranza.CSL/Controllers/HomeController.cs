using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.ViewModels;
using Maestranza.CSL.Models.ViewModels.Catalogo;

namespace Maestranza.CSL.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IProductoServicio _productos;

    public HomeController(ILogger<HomeController> logger, IProductoServicio productos)
    {
        _logger = logger;
        _productos = productos;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken)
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

        var catalogo = await _productos.ObtenerCatalogoAsync(cancellationToken).ConfigureAwait(false);
        var modelo = new InicioViewModel
        {
            Productos = catalogo.Select(p => new ProductoViewModel
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Precio = p.Precio
            }).ToList()
        };

        return View(modelo);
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
