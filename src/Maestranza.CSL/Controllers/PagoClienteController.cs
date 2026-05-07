using Maestranza.BL.Modelos.PagosCliente;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.PagosCliente;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class PagoClienteController : Controller
{
    private const string PermisoListar = "facturaCliente.view";
    private const string PermisoPagar = "facturaCliente.pay";

    private readonly IPagoClienteServicio _pagoClienteServicio;
    private readonly IAuthServicio _authServicio;

    public PagoClienteController(
        IPagoClienteServicio pagoClienteServicio,
        IAuthServicio authServicio)
    {
        _pagoClienteServicio = pagoClienteServicio;
        _authServicio = authServicio;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!EstaAutenticado())
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!ObtenerTenantId().HasValue)
        {
            return RedirectToAction("Index", "Empresa");
        }

        if (!await TienePermisoAsync(PermisoListar).ConfigureAwait(false))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                "No tienes permiso para ver pagos de clientes.");
        }

        ViewData["Title"] = "Pagos de clientes";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        if (!await TienePermisoAsync(PermisoListar).ConfigureAwait(false))
        {
            return JsonSinPermiso("No tienes permiso para ver pagos de clientes.");
        }

        var data = await _pagoClienteServicio
            .ListarCobranzaAsync(tenantId.Value, cancellationToken)
            .ConfigureAwait(false);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> MarcarPagada(
        [FromBody] PagoClienteMarcarPagadaInput input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var tenantId = ObtenerTenantId();
        var usuarioAccion = ObtenerUsuarioId();
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        if (!await TienePermisoAsync(PermisoPagar).ConfigureAwait(false))
        {
            return JsonSinPermiso("No tienes permiso para registrar pagos de clientes.");
        }

        var result = await _pagoClienteServicio.MarcarPagadaAsync(
                tenantId.Value,
                new PagoClienteMarcarPagadaSolicitud
                {
                    IdFacturaCliente = input.IdFacturaCliente,
                    FechaPago = input.FechaPago,
                    MetodoPago = input.MetodoPago,
                    ReferenciaPago = input.ReferenciaPago,
                    NotasPago = input.NotasPago,
                    MontoPagado = input.MontoPagado,
                    UsuarioAccion = usuarioAccion.Value
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> MarcarPorPagar(
        [FromBody] PagoClienteMarcarPorPagarInput input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var tenantId = ObtenerTenantId();
        var usuarioAccion = ObtenerUsuarioId();
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        if (!await TienePermisoAsync(PermisoPagar).ConfigureAwait(false))
        {
            return JsonSinPermiso("No tienes permiso para revertir pagos de clientes.");
        }

        var result = await _pagoClienteServicio.MarcarPorPagarAsync(
                tenantId.Value,
                new PagoClienteMarcarPorPagarSolicitud
                {
                    IdFacturaCliente = input.IdFacturaCliente,
                    UsuarioAccion = usuarioAccion.Value
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    private bool EstaAutenticado() => ObtenerUsuarioId().HasValue;

    private int? ObtenerTenantId() => HttpContext.Session.GetInt32(SessionKeys.EmpresaId);

    private int? ObtenerUsuarioId() => HttpContext.Session.GetInt32(SessionKeys.UserId);

    private bool EsSuperAdmin() => HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;

    private async Task<bool> TienePermisoAsync(string codigoPermiso)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = ObtenerUsuarioId();
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return false;
        }

        return await _authServicio
            .TieneAccesoModuloAsync(usuarioId.Value, tenantId.Value, codigoPermiso, EsSuperAdmin())
            .ConfigureAwait(false);
    }

    private IActionResult JsonSinPermiso(string mensaje) =>
        StatusCode(StatusCodes.Status403Forbidden, new { success = false, message = mensaje });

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
