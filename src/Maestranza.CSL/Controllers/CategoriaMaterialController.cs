using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.CategoriaMaterial;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class CategoriaMaterialController : Controller
{
    private readonly ICategoriaMaterialServicio _servicio;

    public CategoriaMaterialController(ICategoriaMaterialServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
            return RedirectToAction("Login", "Auth");

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!isSuperAdmin && !HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
            return RedirectToAction("Index", "Empresa");

        ViewData["Title"] = "Categorias de Material";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
            return Unauthorized();

        var data = await _servicio.ListarAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
            return Unauthorized();

        var data = await _servicio.ObtenerAsync(id, tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] CategoriaMaterialSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var request = new CategoriaMaterialGuardarParametros
        {
            IdCategoria = input.IdCategoria,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Nombre = input.Nombre,
            Codigo = input.Codigo,
            Descripcion = input.Descripcion,
            CategoriaPadreId = input.CategoriaPadreId
        };

        var result = await _servicio.GuardarAsync(request, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] CategoriaMaterialEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var result = await _servicio.EliminarAsync(input.IdCategoria, tenantId.Value, usuarioAccion.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }
}
