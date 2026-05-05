using Maestranza.BL.Modelos.PagosEmpresa;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.PagosEmpresa;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class PagoEmpresaController : Controller
{
    private readonly IPagoEmpresaServicio _pagoEmpresaServicio;

    public PagoEmpresaController(IPagoEmpresaServicio pagoEmpresaServicio) =>
        _pagoEmpresaServicio = pagoEmpresaServicio;

    [HttpGet]
    public IActionResult Index()
    {
        if (!EstaAutenticado())
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!EsSuperAdmin())
        {
            return RedirectToAction("Index", "Home");
        }

        if (TieneEmpresaSeleccionada())
        {
            return RedirectToAction("Index", "SuperAdmin");
        }

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        var data = await _pagoEmpresaServicio.ListarFacturasAsync(cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Historial(int idEmpresa, int? anio, CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        if (idEmpresa <= 0)
        {
            return BadRequest();
        }

        var data = await _pagoEmpresaServicio
            .ListarHistorialAsync(idEmpresa, anio ?? DateTime.UtcNow.Year, cancellationToken)
            .ConfigureAwait(false);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> GuardarConfiguracion([FromBody] PagoEmpresaConfiguracionInput input, CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!usuarioAccion.HasValue || usuarioAccion.Value <= 0)
        {
            return Unauthorized();
        }

        var result = await _pagoEmpresaServicio.GuardarConfiguracionAsync(
                new PagoEmpresaConfiguracionSolicitud
                {
                    IdEmpresa = input.IdEmpresa,
                    TipoPagoDefault = input.TipoPagoDefault,
                    DiaPagoDefault = input.DiaPagoDefault,
                    MesPagoDefault = input.MesPagoDefault,
                    CobroPrimerMesInmediato = input.CobroPrimerMesInmediato,
                    UsuarioAccion = usuarioAccion.Value,
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> MarcarPagada([FromBody] PagoEmpresaMarcarPagadaInput input, CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!usuarioAccion.HasValue || usuarioAccion.Value <= 0)
        {
            return Unauthorized();
        }

        var result = await _pagoEmpresaServicio.MarcarPagadaAsync(
                new PagoEmpresaMarcarPagadaSolicitud
                {
                    IdEmpresa = input.IdEmpresa,
                    Periodo = input.Periodo,
                    FechaPago = input.FechaPago,
                    PlanPago = input.PlanPago,
                    MetodoPago = input.MetodoPago,
                    NumeroComprobante = input.NumeroComprobante,
                    Observacion = input.Observacion,
                    UsuarioAccion = usuarioAccion.Value,
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> MarcarPorPagar([FromBody] PagoEmpresaMarcarPorPagarInput input, CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!usuarioAccion.HasValue || usuarioAccion.Value <= 0)
        {
            return Unauthorized();
        }

        var result = await _pagoEmpresaServicio.MarcarPorPagarAsync(
                new PagoEmpresaMarcarPorPagarSolicitud
                {
                    IdEmpresa = input.IdEmpresa,
                    Periodo = input.Periodo,
                    UsuarioAccion = usuarioAccion.Value,
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    private bool EstaAutenticado() => HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue;

    private bool EsSuperAdmin() => HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;

    private bool TieneEmpresaSeleccionada() => HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue;

    private string ObtenerErroresModelo()
    {
        var errores = ModelState
            .Where(kv => kv.Value?.Errors.Count > 0)
            .SelectMany(kv => kv.Value!.Errors.Select(e => e.ErrorMessage))
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToList();

        return errores.Count > 0 ? string.Join(". ", errores) : "Datos invalidos.";
    }
}
