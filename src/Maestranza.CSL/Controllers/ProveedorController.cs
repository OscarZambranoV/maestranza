using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Proveedor;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class ProveedorController : Controller
{
    private readonly IProveedorServicio _proveedorServicio;

    public ProveedorController(IProveedorServicio proveedorServicio)
    {
        _proveedorServicio = proveedorServicio;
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

        ViewData["Title"] = "Proveedores";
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

        var data = await _proveedorServicio.ListarAsync(tenantId.Value, cancellationToken);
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

        var data = await _proveedorServicio.ObtenerAsync(id, tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ProveedorSaveInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        var request = new ProveedorGuardarParametros
        {
            IdProveedor = input.IdProveedor,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Rut = input.Rut,
            RazonSocial = input.RazonSocial,
            NombreFantasia = input.NombreFantasia,
            Giro = input.Giro,
            TipoProveedor = input.TipoProveedor,
            Telefono = input.Telefono,
            Email = input.Email,
            SitioWeb = input.SitioWeb,
            Dominio = input.Dominio,
            Direccion = input.Direccion,
            Contacto = input.Contacto,
            Notas = input.Notas
        };

        var result = await _proveedorServicio.GuardarAsync(request, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] ProveedorEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuarioAccion = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioAccion.HasValue)
        {
            return Unauthorized();
        }

        var result = await _proveedorServicio.EliminarAsync(
            input.IdProveedor,
            tenantId.Value,
            usuarioAccion.Value,
            cancellationToken);

        return Json(new { success = result.Success, message = result.Error });
    }
}
