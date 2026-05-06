using System.Linq;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class EmpresaController : Controller
{
    private readonly IEmpresaSesionServicio _empresaSesion;
    private readonly ISuscripcionTenantEstadoServicio _suscripcionEstado;
    private readonly ILogger<EmpresaController> _logger;

    public EmpresaController(
        IEmpresaSesionServicio empresaSesion,
        ISuscripcionTenantEstadoServicio suscripcionEstado,
        ILogger<EmpresaController> logger)
    {
        _empresaSesion = empresaSesion;
        _suscripcionEstado = suscripcionEstado;
        _logger = logger;
    }

    private bool EsSuperAdmin() =>
        HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue
        && HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;

    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
        {
            return RedirectToAction("Login", "Auth");
        }

        if (!EsSuperAdmin())
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["Title"] = "Empresas";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        if (!EsSuperAdmin())
        {
            return Unauthorized();
        }

        try
        {
            var lista = await _empresaSesion.ListarPanelSuperAdministradorAsync().ConfigureAwait(false);
            return Json(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Empresa/Listar falló");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "No se pudo obtener el listado de empresas." });
        }
    }

    [HttpGet]
    public async Task<IActionResult> ListarAdministradores()
    {
        if (!EsSuperAdmin())
        {
            return Unauthorized();
        }

        try
        {
            var lista = await _empresaSesion.ListarAdministradoresTenantAsync().ConfigureAwait(false);
            return Json(lista);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Empresa/ListarAdministradores falló");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { message = "No se pudieron obtener los administradores de empresa." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstadoSuscripcion([FromBody] EmpresaSuscripcionEstadoInput? input)
    {
        if (!EsSuperAdmin())
        {
            return Unauthorized(new { success = false, message = "No autorizado." });
        }

        if (input is null || !ModelState.IsValid)
        {
            var err = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)
                .FirstOrDefault(msg => !string.IsNullOrWhiteSpace(msg));

            return BadRequest(new
            {
                success = false,
                message = err ?? "Datos incompletos o inválidos."
            });
        }

        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!userId.HasValue || userId.Value < 1)
        {
            return Unauthorized(new { success = false, message = "Sesión no válida." });
        }

        try
        {
            var resultado = await _suscripcionEstado
                .CambiarEstadoSuscripcionVigenteAsync(
                    input.IdEmpresa,
                    input.Estado,
                    input.Motivo,
                    userId.Value)
                .ConfigureAwait(false);

            if (!resultado.Success)
            {
                return Json(new { success = false, message = resultado.Error ?? "No se pudo aplicar el cambio." });
            }

            return Json(new { success = true, message = "Estado de suscripción actualizado." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Empresa/CambiarEstadoSuscripcion falló");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new { success = false, message = "Error al guardar." });
        }
    }
}
