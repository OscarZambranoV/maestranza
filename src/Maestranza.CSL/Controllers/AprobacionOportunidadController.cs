using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.AprobacionOportunidad;
using Maestranza.Compartido.Proyecto;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class AprobacionOportunidadController : Controller
{
    private readonly IAprobacionOportunidadServicio _servicio;

    public AprobacionOportunidadController(IAprobacionOportunidadServicio servicio)
    {
        _servicio = servicio;
    }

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

        ViewData["Title"] = "Aprobacion de oportunidades";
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

        var data = await _servicio.ListarEtapasAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _servicio.ObtenerEtapaAsync(tenantId.Value, id, cancellationToken);
        return data is null ? NotFound() : Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Catalogos(CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var departamentos = await _servicio.ListarDepartamentosAsync(tenantId.Value, cancellationToken);
        var roles = await _servicio.ListarRolesAsync(tenantId.Value, cancellationToken);
        return Json(new { departamentos, roles });
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] EtapaAprobacionOportunidadSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _servicio.GuardarEtapaAsync(new EtapaAprobacionOportunidadGuardarParametros
        {
            IdEtapa = input.IdEtapa,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioId.Value,
            Orden = input.Orden,
            DepartamentoId = input.DepartamentoId,
            RolRequeridoId = input.RolRequeridoId,
            bEsObligatoria = input.bEsObligatoria,
            PlazoMaxHoras = input.PlazoMaxHoras
        }, cancellationToken);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] EtapaAprobacionOportunidadEliminarInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _servicio.EliminarEtapaAsync(tenantId.Value, input.IdEtapa, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    private int? ObtenerTenantId() => HttpContext.Session.GetInt32(SessionKeys.EmpresaId);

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
