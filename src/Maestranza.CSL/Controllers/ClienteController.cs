using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Cliente;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class ClienteController : Controller
{
    private readonly IClienteServicio _clienteServicio;

    public ClienteController(IClienteServicio clienteServicio)
    {
        _clienteServicio = clienteServicio;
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

        ViewData["Title"] = "Clientes";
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

        var data = await _clienteServicio.ListarAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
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

        var data = await _clienteServicio.ObtenerAsync(id, tenantId.Value, cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] ClienteSaveInput input, CancellationToken cancellationToken)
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

        var request = new ClienteGuardarParametros
        {
            IdCliente = input.IdCliente,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Rut = input.Rut,
            RazonSocial = input.RazonSocial,
            NombreFantasia = input.NombreFantasia,
            Giro = input.Giro,
            TipoCliente = input.TipoCliente,
            SegmentoComercial = input.SegmentoComercial,
            Telefono = input.Telefono,
            Email = input.Email,
            SitioWeb = input.SitioWeb,
            Contacto = input.Contacto,
            Notas = input.Notas
        };

        var result = await _clienteServicio.GuardarAsync(request, cancellationToken).ConfigureAwait(false);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] ClienteEliminarInput input, CancellationToken cancellationToken)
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

        var result = await _clienteServicio
            .EliminarAsync(input.IdCliente, tenantId.Value, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> GuardarDireccion([FromBody] ClienteDireccionSaveInput input, CancellationToken cancellationToken)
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

        var request = new ClienteDireccionGuardarParametros
        {
            IdDireccion = input.IdDireccion,
            IdCliente = input.IdCliente,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            TipoDireccion = input.TipoDireccion,
            Calle = input.Calle,
            Numero = input.Numero,
            Departamento = input.Departamento,
            Region = input.Region,
            Comuna = input.Comuna,
            Pais = input.Pais,
            Notas = input.Notas
        };

        var result = await _clienteServicio.GuardarDireccionAsync(request, cancellationToken).ConfigureAwait(false);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarDireccion([FromBody] ClienteDireccionEliminarInput input, CancellationToken cancellationToken)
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

        var result = await _clienteServicio
            .EliminarDireccionAsync(input.IdDireccion, input.IdCliente, tenantId.Value, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }
}
