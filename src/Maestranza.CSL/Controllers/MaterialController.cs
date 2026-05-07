using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Material;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class MaterialController : Controller
{
    private readonly IMaterialServicio _materialServicio;
    private readonly IMaterialProveedorServicio _materialProveedorServicio;

    public MaterialController(IMaterialServicio materialServicio, IMaterialProveedorServicio materialProveedorServicio)
    {
        _materialServicio = materialServicio;
        _materialProveedorServicio = materialProveedorServicio;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
            return RedirectToAction("Login", "Auth");

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!isSuperAdmin && !HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
            return RedirectToAction("Index", "Empresa");

        ViewData["Title"] = "Materiales";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
            return Unauthorized();

        var data = await _materialServicio.ListarAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
            return Unauthorized();

        var data = await _materialServicio.ObtenerAsync(id, tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] MaterialSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var request = new MaterialGuardarParametros
        {
            IdMaterial = input.IdMaterial,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Sku = input.Sku,
            Nombre = input.Nombre,
            Descripcion = input.Descripcion,
            CategoriaId = input.CategoriaId,
            UnidadMedidaId = input.UnidadMedidaId,
            FotoUrl = input.FotoUrl,
            Norma = input.Norma,
            MaterialTipo = input.MaterialTipo,
            Espesor = input.Espesor,
            Largo = input.Largo,
            Ancho = input.Ancho,
            Alto = input.Alto,
            Diametro = input.Diametro,
            PrecioReferencia = input.PrecioReferencia,
            MonedaReferencia = input.MonedaReferencia,
            MermaPorcentaje = input.MermaPorcentaje,
            EsConsumible = input.EsConsumible,
            EsInventariable = input.EsInventariable
        };

        var result = await _materialServicio.GuardarAsync(request, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] MaterialEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var result = await _materialServicio.EliminarAsync(input.IdMaterial, tenantId.Value, usuarioAccion.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpGet]
    public async Task<IActionResult> ListarProveedores(long materialId, CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
            return Unauthorized();

        var data = await _materialProveedorServicio.ListarPorMaterialAsync(materialId, tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> GuardarProveedor([FromBody] MaterialProveedorSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var request = new MaterialProveedorGuardarParametros
        {
            Id = input.Id,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            MaterialId = input.MaterialId,
            ProveedorId = input.ProveedorId,
            PrecioActual = input.PrecioActual,
            Moneda = input.Moneda,
            CodigoProveedor = input.CodigoProveedor,
            LeadTimeDias = input.LeadTimeDias,
            EsPreferido = input.EsPreferido,
            Notas = input.Notas
        };

        var result = await _materialProveedorServicio.GuardarAsync(request, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarProveedor([FromBody] MaterialProveedorEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
            return Unauthorized();

        var result = await _materialProveedorServicio.EliminarAsync(input.Id, tenantId.Value, usuarioAccion.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }
}
