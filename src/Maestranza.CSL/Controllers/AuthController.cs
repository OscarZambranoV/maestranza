using Maestranza.BL.Servicios;
using Maestranza.Compartido.Autenticacion;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Auth;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class AuthController : Controller
{
    private readonly IAuthServicio _authServicio;
    private readonly IEmpresaSesionServicio _empresaSesion;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IAuthServicio authServicio,
        IEmpresaSesionServicio empresaSesion,
        ILogger<AuthController> logger)
    {
        _authServicio = authServicio;
        _empresaSesion = empresaSesion;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login()
    {
        var flashSuscripcion = HttpContext.Session.GetString(SessionKeys.SuscripcionFlashMessage);
        if (!string.IsNullOrWhiteSpace(flashSuscripcion))
        {
            ViewData["SuscripcionMensaje"] = flashSuscripcion.Trim();
            HttpContext.Session.Remove(SessionKeys.SuscripcionFlashMessage);
        }

        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (userId.HasValue)
        {
            if (HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1)
            {
                return RedirectToAction("Index", "Empresa");
            }

            if (HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["SoloSeleccionEmpresa"] = true;
        }

        return View();
    }

    [HttpGet]
    public IActionResult Recuperar()
    {
        ViewData["Title"] = "Recuperar contraseña";
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SolicitarRecuperacion([FromBody] PasswordRecoveryInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        const string mensaje = "Si el correo existe, recibirás instrucciones para restablecer tu contraseña.";

        try
        {
            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            await _authServicio.SolicitarRecuperacionPasswordAsync(new PasswordRecoveryRequest
            {
                Email = input.Email,
                BaseUrl = baseUrl,
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers.UserAgent.ToString()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al solicitar recuperación para {Email}", input.Email);
        }

        return Json(new { success = true, message = mensaje });
    }

    [HttpGet]
    public IActionResult Restablecer([FromQuery] string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return RedirectToAction(nameof(Recuperar));
        }

        ViewData["Title"] = "Restablecer contraseña";
        return View(model: token);
    }

    [HttpPost]
    public async Task<IActionResult> Restablecer([FromBody] PasswordResetInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var result = await _authServicio.RestablecerPasswordAsync(new PasswordResetRequest
        {
            Token = input.Token,
            Password = input.Password,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString()
        });

        return Json(new
        {
            success = result.Success,
            message = result.Success
                ? "Contraseña restablecida correctamente."
                : (result.Error ?? "No se pudo restablecer la contraseña.")
        });
    }

    [HttpPost]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        request.Email = (request.Email ?? string.Empty).Trim();
        request.IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        request.UserAgent = Request.Headers.UserAgent.ToString();

        _logger.LogInformation("Intento de login: Email={Email}", request.Email);

        var result = await _authServicio.AutenticarAsync(request);
        if (!result.Success || result.Data is null)
        {
            _logger.LogInformation("Login fallido: Email={Email}", request.Email);
            return Json(new { success = false, message = result.Error });
        }

        HttpContext.Session.SetInt32(SessionKeys.UserId, result.Data.IdUsuario);
        HttpContext.Session.SetString(SessionKeys.UserName, result.Data.NombreCompleto);
        HttpContext.Session.SetString(SessionKeys.UserEmail, result.Data.Email);
        HttpContext.Session.SetInt32(SessionKeys.IsSuperAdmin, result.Data.EsSuperAdmin);

        var empresas = result.Data.Empresas.ToList();
        if (empresas.Count == 1 && empresas[0].PuedeOperar == 1)
        {
            var empresaSeleccionada = await _empresaSesion.ObtenerCabeceraAsync(empresas[0].IdEmpresa);
            SetEmpresaSession(
                empresas[0].IdEmpresa,
                empresas[0].Nombre,
                empresaSeleccionada?.LogoUrl ?? empresas[0].LogoUrl,
                empresas[0].EsAdminEmpresa == 1);
        }

        return Json(new
        {
            success = true,
            data = result.Data,
            autoSeleccion = empresas.Count == 1,
            isSuperAdmin = result.Data.EsSuperAdmin == 1
        });
    }

    [HttpPost]
    public async Task<IActionResult> SeleccionarEmpresa([FromBody] SeleccionEmpresaInput input)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        _logger.LogInformation(
            "SeleccionarEmpresa: Usuario={Usuario}, Empresa={Empresa}",
            userId.Value,
            input.IdEmpresa);

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        var empresaYaSeleccionado = HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue;
        if (!isSuperAdmin && empresaYaSeleccionado)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                success = false,
                message = "Solo el superadministrador puede cambiar de empresa desde la sesión activa."
            });
        }

        if (!isSuperAdmin)
        {
            var empresas = await _authServicio.ObtenerEmpresasAsync(userId.Value);
            var empresa = empresas.FirstOrDefault(c => c.IdEmpresa == input.IdEmpresa);
            if (empresa is null)
            {
                return Unauthorized();
            }

            if (empresa.PuedeOperar != 1)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    success = false,
                    message = empresa.MotivoBloqueo ?? "La empresa seleccionada no tiene acceso operativo."
                });
            }

            SetEmpresaSession(input.IdEmpresa, empresa.Nombre, empresa.LogoUrl, empresa.EsAdminEmpresa == 1);
        }
        else
        {
            var empresa = await _empresaSesion.ObtenerCabeceraAsync(input.IdEmpresa);
            if (empresa is null)
            {
                return Unauthorized();
            }

            SetEmpresaSession(input.IdEmpresa, empresa.Nombre ?? input.Nombre, empresa.LogoUrl, true);
        }

        return Json(new { success = true });
    }

    [HttpGet]
    public async Task<IActionResult> Empresas()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var isSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (isSuperAdmin)
        {
            var empresas = await _empresaSesion.ListarParaSuperAdministradorAsync();
            return Json(empresas);
        }

        var data = await _authServicio.ObtenerEmpresasAsync(userId.Value);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Menu()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        var empresaId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var esSuperAdmin = HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1;
        if (!userId.HasValue || !empresaId.HasValue)
        {
            return Unauthorized();
        }

        var menu = await _authServicio.ObtenerMenuAsync(userId.Value, empresaId.Value, esSuperAdmin);
        return Json(menu);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        var userId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        var empresaId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var email = HttpContext.Session.GetString(SessionKeys.UserEmail) ?? string.Empty;

        if (userId.HasValue)
        {
            await _authServicio.RegistrarLogoutAsync(
                userId.Value,
                empresaId,
                email,
                HttpContext.Connection.RemoteIpAddress?.ToString(),
                Request.Headers.UserAgent.ToString());
        }

        HttpContext.Session.Clear();
        return Json(new { success = true });
    }

    private void SetEmpresaSession(int idEmpresa, string nombre, string? logoUrl, bool isAdminEmpresa)
    {
        HttpContext.Session.SetInt32(SessionKeys.EmpresaId, idEmpresa);
        HttpContext.Session.SetInt32(SessionKeys.IsAdminEmpresa, isAdminEmpresa ? 1 : 0);
        if (!string.IsNullOrWhiteSpace(nombre))
        {
            HttpContext.Session.SetString(SessionKeys.EmpresaNombre, nombre);
        }

        if (!string.IsNullOrWhiteSpace(logoUrl))
        {
            HttpContext.Session.SetString(SessionKeys.EmpresaLogoUrl, logoUrl);
        }
        else
        {
            HttpContext.Session.Remove(SessionKeys.EmpresaLogoUrl);
        }
    }
}
