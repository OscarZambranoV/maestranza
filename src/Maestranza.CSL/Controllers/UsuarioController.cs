using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Usuario;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class UsuarioController : Controller
{
    private readonly IUsuarioServicio _usuarioServicio;
    private readonly IDepartamentoServicio _departamentoServicio;
    private readonly IRolServicio _rolServicio;

    public UsuarioController(
        IUsuarioServicio usuarioServicio,
        IDepartamentoServicio departamentoServicio,
        IRolServicio rolServicio)
    {
        _usuarioServicio = usuarioServicio;
        _departamentoServicio = departamentoServicio;
        _rolServicio = rolServicio;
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

        ViewData["Title"] = "Usuarios";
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

        var data = await _usuarioServicio.ListarAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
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

        var data = await _usuarioServicio.ObtenerAsync(id, tenantId.Value, cancellationToken).ConfigureAwait(false);
        return data is null ? NotFound() : Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] UsuarioSaveInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio.GuardarAsync(new UsuarioGuardarParametros
        {
            IdUsuario = input.IdUsuario,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioAccion.Value,
            Email = input.Email,
            NombreCompleto = input.NombreCompleto,
            Rut = input.Rut,
            Cargo = input.Cargo,
            Telefono = input.Telefono,
            Celular = input.Celular,
            Password = input.PasswordInicial,
            EstadoUsuario = input.EstadoUsuario,
            EsSuperAdmin = input.EsSuperAdmin
        }, cancellationToken).ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] UsuarioEliminarInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio
            .EliminarAsync(input.IdUsuario, tenantId.Value, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] UsuarioCambiarEstadoInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio
            .CambiarEstadoAsync(input.IdUsuario, tenantId.Value, input.EstadoNuevo, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> ReiniciarPassword([FromBody] UsuarioEliminarInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio
            .ReiniciarPasswordAsync(input.IdUsuario, tenantId.Value, usuarioAccion.Value, cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpGet]
    public async Task<IActionResult> DepartamentosDisponibles(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _departamentoServicio.ListarAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> RolesDisponibles(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _rolServicio.ListarAsync(tenantId.Value, cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> GuardarDepartamentos([FromBody] UsuarioDepartamentosGuardarInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio.GuardarDepartamentosAsync(
            input.IdUsuario,
            tenantId.Value,
            usuarioAccion.Value,
            input.Departamentos.Select(d => new UsuarioDepartamentoGuardarItem
            {
                DepartamentoId = d.IdDepartamento,
                EsPrincipal = d.EsPrincipal
            }).ToList(),
            cancellationToken).ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> GuardarRoles([FromBody] UsuarioRolesGuardarInput input, CancellationToken cancellationToken)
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

        var result = await _usuarioServicio.GuardarRolesAsync(
            input.IdUsuario,
            tenantId.Value,
            usuarioAccion.Value,
            input.Roles.Select(r => new UsuarioRolGuardarItem
            {
                RolId = r.RolId
            }).ToList(),
            cancellationToken).ConfigureAwait(false);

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
