using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Proyecto;
using Maestranza.Compartido.Proyecto;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class ProyectoController : Controller
{
    private readonly IProyectoFlujoServicio _proyectoFlujoServicio;
    private readonly ICotizacionServicio _cotizacionServicio;
    private readonly IAdjuntoServicio _adjuntoServicio;
    private readonly IWebHostEnvironment _environment;

    public ProyectoController(
        IProyectoFlujoServicio proyectoFlujoServicio,
        ICotizacionServicio cotizacionServicio,
        IAdjuntoServicio adjuntoServicio,
        IWebHostEnvironment environment)
    {
        _proyectoFlujoServicio = proyectoFlujoServicio;
        _cotizacionServicio = cotizacionServicio;
        _adjuntoServicio = adjuntoServicio;
        _environment = environment;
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

        ViewData["Title"] = "Expedientes comerciales";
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

        var data = await _proyectoFlujoServicio.ListarAsync(tenantId.Value, 120, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Catalogos(CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _proyectoFlujoServicio.ObtenerCatalogosAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Fases(string flujoId, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _proyectoFlujoServicio.ObtenerFasesAsync(tenantId.Value, flujoId ?? string.Empty, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> DetalleFase(string flujoId, string tipo, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _proyectoFlujoServicio.ObtenerDetalleFaseAsync(tenantId.Value, flujoId ?? string.Empty, tipo ?? string.Empty, cancellationToken);
        if (data is null)
        {
            return NotFound(new { success = false, message = "No se encontro la fase solicitada." });
        }

        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> IniciarConOportunidad([FromBody] ProyectoIniciarOportunidadInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        static DateOnly? ToDateOnly(DateTime? dt) => dt.HasValue ? DateOnly.FromDateTime(dt.Value.Date) : null;

        var parametros = new ProyectoIniciarOportunidadParametros
        {
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioId.Value,
            ClienteId = input.ClienteId,
            Titulo = input.Titulo,
            Descripcion = input.Descripcion,
            OrigenOportunidadId = input.OrigenOportunidadId,
            DepartamentoId = input.DepartamentoId.GetValueOrDefault() <= 0 ? null : input.DepartamentoId,
            OrigenDetalle = input.OrigenDetalle,
            CodigoReferencia = input.CodigoReferencia,
            ContactoNombre = input.ContactoNombre,
            TelefonoContacto = input.TelefonoContacto,
            MontoEstimadoCliente = input.MontoEstimadoCliente,
            CostoEstimadoInterno = input.CostoEstimadoInterno,
            PlazoRespuesta = ToDateOnly(input.PlazoRespuesta),
            PlazoEjecucionDiasHabiles = input.PlazoEjecucionDiasHabiles,
            FechaEstimadaInicio = ToDateOnly(input.FechaEstimadaInicio),
            FechaEstimadaEntrega = ToDateOnly(input.FechaEstimadaEntrega)
        };

        var result = await _proyectoFlujoServicio.IniciarConOportunidadAsync(parametros, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data, expedienteId = result.Data, flujoId = result.Success ? $"EXP-{result.Data}" : null });
    }

    [HttpPost]
    public async Task<IActionResult> IniciarConCotizacionDirecta([FromBody] ProyectoCotizacionDirectaInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        static DateOnly? ToDateOnly(DateTime? dt) => dt.HasValue ? DateOnly.FromDateTime(dt.Value.Date) : null;

        var result = await _proyectoFlujoServicio.IniciarConCotizacionDirectaAsync(new ProyectoIniciarCotizacionDirectaParametros
        {
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioId.Value,
            ClienteId = input.ClienteId,
            Titulo = input.Titulo,
            Descripcion = input.Descripcion,
            ValidezDias = input.ValidezDias,
            FechaEstimadaInicio = ToDateOnly(input.FechaEstimadaInicio),
            FechaEstimadaEntrega = ToDateOnly(input.FechaEstimadaEntrega),
            FormaPago = input.FormaPago,
            TotalEstimado = input.TotalEstimado
        }, cancellationToken);

        return Json(new { success = result.Success, message = result.Error, id = result.Data, expedienteId = result.Data, flujoId = result.Success ? $"EXP-{result.Data}" : null });
    }

    [HttpPost]
    public async Task<IActionResult> EnviarAprobacionOportunidad([FromBody] ProyectoOportunidadAccionInput input, CancellationToken cancellationToken) =>
        await EjecutarAccionOportunidadAsync(input, _proyectoFlujoServicio.EnviarAprobacionOportunidadAsync, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> AprobarOportunidad([FromBody] ProyectoOportunidadAccionInput input, CancellationToken cancellationToken) =>
        await EjecutarAccionOportunidadAsync(input, _proyectoFlujoServicio.AprobarOportunidadAsync, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> RechazarOportunidad([FromBody] ProyectoOportunidadAccionInput input, CancellationToken cancellationToken) =>
        await EjecutarAccionOportunidadAsync(input, _proyectoFlujoServicio.RechazarOportunidadAsync, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> CrearCotizacionDesdeOportunidad([FromBody] ProyectoOportunidadAccionInput input, CancellationToken cancellationToken)
    {
        var parametros = ObtenerParametrosAccion(input);
        if (parametros is null)
        {
            return Unauthorized();
        }

        var result = await _proyectoFlujoServicio.CrearCotizacionDesdeOportunidadAsync(parametros, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> RegistrarRespuestaCliente([FromBody] ProyectoRespuestaClienteInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _cotizacionServicio.RegistrarRespuestaClienteAsync(
            tenantId.Value, input.CotizacionId, input.Aceptada, input.JefeProyectoId, usuarioId.Value, cancellationToken);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpGet]
    public async Task<IActionResult> AdjuntosOportunidad(long oportunidadId, long expedienteComercialId, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = expedienteComercialId > 0
            ? await _adjuntoServicio.ListarExpedienteAsync(tenantId.Value, expedienteComercialId, cancellationToken)
            : await _adjuntoServicio.ListarOportunidadAsync(tenantId.Value, oportunidadId, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> SubirAdjuntoOportunidad(
        long oportunidadId,
        long expedienteComercialId,
        IFormFile? archivo,
        string? tipoAdjunto,
        string? titulo,
        string? descripcion,
        string? visibilidad,
        bool bEsPrincipal,
        CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        if (archivo is null)
        {
            return BadRequest(new { success = false, message = "Debe seleccionar un archivo." });
        }

        await using var stream = archivo.OpenReadStream();
        var result = expedienteComercialId > 0
            ? await _adjuntoServicio.SubirExpedienteAsync(new AdjuntoExpedienteSubirParametros
            {
                TenantId = tenantId.Value,
                ExpedienteComercialId = expedienteComercialId,
                UsuarioAccion = usuarioId.Value,
                Archivo = stream,
                NombreOriginal = archivo.FileName,
                MimeType = archivo.ContentType,
                TamanoBytes = archivo.Length,
                StorageRootPath = _environment.ContentRootPath,
                TipoAdjunto = tipoAdjunto ?? "Documento",
                Titulo = titulo,
                Descripcion = descripcion,
                Visibilidad = visibilidad ?? "Interno",
                bEsPrincipal = bEsPrincipal
            }, cancellationToken)
            : await _adjuntoServicio.SubirOportunidadAsync(new AdjuntoOportunidadSubirParametros
            {
                TenantId = tenantId.Value,
                OportunidadId = oportunidadId,
                UsuarioAccion = usuarioId.Value,
                Archivo = stream,
                NombreOriginal = archivo.FileName,
                MimeType = archivo.ContentType,
                TamanoBytes = archivo.Length,
                StorageRootPath = _environment.ContentRootPath,
                TipoAdjunto = tipoAdjunto ?? "Documento",
                Titulo = titulo,
                Descripcion = descripcion,
                Visibilidad = visibilidad ?? "Interno",
                bEsPrincipal = bEsPrincipal
            }, cancellationToken);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarAdjuntoOportunidad([FromBody] ProyectoAdjuntoEliminarInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _adjuntoServicio.EliminarOportunidadAsync(tenantId.Value, input.AdjuntoId, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpGet]
    public async Task<IActionResult> DescargarAdjuntoOportunidad(long adjuntoId, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _adjuntoServicio.ObtenerParaDescargaAsync(tenantId.Value, adjuntoId, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            return NotFound(result.Error ?? "Adjunto no encontrado.");
        }

        var root = Path.GetFullPath(_environment.ContentRootPath);
        var fullPath = Path.GetFullPath(Path.Combine(root, result.Data.RutaAlmacenamiento.Replace('/', Path.DirectorySeparatorChar)));
        if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !System.IO.File.Exists(fullPath))
        {
            return NotFound("Archivo fisico no encontrado.");
        }

        var contentType = string.IsNullOrWhiteSpace(result.Data.MimeType) ? "application/octet-stream" : result.Data.MimeType;
        return PhysicalFile(fullPath, contentType, result.Data.NombreOriginal);
    }

    private async Task<IActionResult> EjecutarAccionOportunidadAsync(
        ProyectoOportunidadAccionInput input,
        Func<ProyectoAccionOportunidadParametros, CancellationToken, Task<Maestranza.Compartido.Comun.ResultadoServicio<bool>>> accion,
        CancellationToken cancellationToken)
    {
        var parametros = ObtenerParametrosAccion(input);
        if (parametros is null)
        {
            return Unauthorized();
        }

        var result = await accion(parametros, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    private ProyectoAccionOportunidadParametros? ObtenerParametrosAccion(ProyectoOportunidadAccionInput input)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue)
        {
            return null;
        }

        return new ProyectoAccionOportunidadParametros
        {
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioId.Value,
            EsAdministrador = HttpContext.Session.GetInt32(SessionKeys.IsAdminEmpresa) == 1
                || HttpContext.Session.GetInt32(SessionKeys.IsSuperAdmin) == 1,
            OportunidadId = input.OportunidadId,
            Comentario = input.Comentario
        };
    }

    private int? ObtenerTenantId() => HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
}
