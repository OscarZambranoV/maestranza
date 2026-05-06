using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.OrigenOportunidad;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class OrigenOportunidadController : Controller
{
    private readonly IOrigenOportunidadServicio _origenServicio;

    public OrigenOportunidadController(IOrigenOportunidadServicio origenServicio)
    {
        _origenServicio = origenServicio;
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

        ViewData["Title"] = "Orígenes de oportunidad";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _origenServicio.ListarAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        if (id <= 0)
        {
            return BadRequest();
        }

        var data = await _origenServicio.ObtenerAsync(id, tenantId.Value, cancellationToken).ConfigureAwait(false);
        return data is null ? NotFound() : Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] OrigenOportunidadSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        var result = await _origenServicio.GuardarAsync(new OrigenOportunidadGuardarParametros
        {
            IdOrigen = input.IdOrigen,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Nombre = input.Nombre,
            Descripcion = input.Descripcion
        }, cancellationToken).ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] OrigenOportunidadEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Json(new { success = false, message = ObtenerErroresModelo() });
        }

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        var result = await _origenServicio
            .EliminarAsync(input.IdOrigen, tenantId.Value, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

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
