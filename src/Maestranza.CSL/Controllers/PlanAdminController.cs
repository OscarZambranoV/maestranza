using Maestranza.BL.Modelos.Planes;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.PlanAdmin;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class PlanAdminController : Controller
{
    private readonly IPlanAdminServicio _planServicio;

    public PlanAdminController(IPlanAdminServicio planServicio) =>
        _planServicio = planServicio;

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

        var data = await _planServicio.ListarAsync(cancellationToken).ConfigureAwait(false);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        if (!EstaAutenticado() || !EsSuperAdmin())
        {
            return Unauthorized();
        }

        if (id <= 0)
        {
            return BadRequest();
        }

        var data = await _planServicio.ObtenerAsync(id, cancellationToken).ConfigureAwait(false);
        return data is null ? NotFound() : Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromBody] PlanAdminGuardarInput input, CancellationToken cancellationToken)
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

        var result = await _planServicio
            .GuardarAsync(
                new PlanAdminGuardarSolicitud
                {
                    IdPlan = input.IdPlan,
                    Plan = input.Plan,
                    Titulo = input.Titulo,
                    Descripcion = input.Descripcion,
                    MontoMensualReferencia = input.MontoMensualReferencia,
                    LimiteUsuariosReferencia = input.LimiteUsuariosReferencia,
                    Orden = input.Orden,
                    Activo = input.Activo,
                    UsuarioAccion = usuarioAccion.Value,
                },
                cancellationToken)
            .ConfigureAwait(false);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> Eliminar([FromBody] PlanAdminEliminarInput input, CancellationToken cancellationToken)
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

        var result = await _planServicio
            .EliminarAsync(input.IdPlan, usuarioAccion.Value, cancellationToken)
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
