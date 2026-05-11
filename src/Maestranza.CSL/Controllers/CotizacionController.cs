using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Cotizacion;
using Maestranza.Compartido.Proyecto;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class CotizacionController : Controller
{
    private readonly ICotizacionServicio _servicio;

    public CotizacionController(ICotizacionServicio servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public IActionResult Index()
    {
        if (!HttpContext.Session.GetInt32(SessionKeys.UserId).HasValue)
            return RedirectToAction("Login", "Auth");

        if (!HttpContext.Session.GetInt32(SessionKeys.EmpresaId).HasValue)
            return RedirectToAction("Index", "Empresa");

        ViewData["Title"] = "Cotizaciones";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue) return Unauthorized();
        return Json(await _servicio.ListarAsync(tenantId.Value, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Obtener(long id, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue) return Unauthorized();
        var data = await _servicio.ObtenerAsync(tenantId.Value, id, cancellationToken);
        return data is null ? NotFound(new { success = false, message = "No se encontro la cotizacion." }) : Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Catalogos(CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        if (!tenantId.HasValue) return Unauthorized();
        return Json(await _servicio.ObtenerCatalogosAsync(tenantId.Value, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> GuardarCabecera([FromBody] CotizacionCabeceraInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Json(new { success = false, message = ObtenerErroresModelo() });
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();

        var result = await _servicio.GuardarCabeceraAsync(new CotizacionSaveRow
        {
            IdCotizacion = input.IdCotizacion,
            TenantId = tenantId.Value,
            UsuarioAccion = usuarioId.Value,
            Titulo = input.Titulo,
            Descripcion = input.Descripcion,
            FechaEmision = input.FechaEmision == default ? DateTime.Today : input.FechaEmision,
            ValidezDias = input.ValidezDias,
            PlazoEjecucionDiasHabiles = input.PlazoEjecucionDiasHabiles,
            FechaEstimadaInicio = input.FechaEstimadaInicio,
            FechaEstimadaEntrega = input.FechaEstimadaEntrega,
            FormaPagoId = input.FormaPagoId,
            FormaPago = input.FormaPago,
            CondicionesComerciales = input.CondicionesComerciales,
            NotasInternas = input.NotasInternas,
            NotasCliente = input.NotasCliente,
            EsExentoIVA = input.EsExentoIVA,
            TasaIVA = input.TasaIVA
        }, cancellationToken);

        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> GuardarLinea([FromBody] LineaCotizacionInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Json(new { success = false, message = ObtenerErroresModelo() });
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();

        var result = await _servicio.GuardarLineaAsync(new LineaCotizacionSaveRow
        {
            IdLineaCotizacion = input.IdLineaCotizacion,
            TenantId = tenantId.Value,
            CotizacionId = input.CotizacionId,
            UsuarioAccion = usuarioId.Value,
            Orden = input.Orden,
            TipoLinea = input.TipoLinea,
            Descripcion = input.Descripcion,
            MaterialId = input.MaterialId,
            CategoriaManoObraId = input.CategoriaManoObraId,
            ProveedorId = input.ProveedorId,
            UnidadMedidaId = input.UnidadMedidaId,
            Cantidad = input.Cantidad,
            PrecioUnitario = input.PrecioUnitario,
            MermaPorcentaje = input.MermaPorcentaje,
            DescuentoPorcentaje = input.DescuentoPorcentaje,
            FuentePrecio = input.FuentePrecio,
            Supuestos = input.Supuestos,
            Notas = input.Notas
        }, cancellationToken);

        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarLinea([FromBody] LineaCotizacionEliminarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Json(new { success = false, message = ObtenerErroresModelo() });
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();

        var result = await _servicio.EliminarLineaAsync(tenantId.Value, input.IdLineaCotizacion, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> EnviarCliente([FromBody] CotizacionIdInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();
        var result = await _servicio.EnviarClienteAsync(tenantId.Value, input.IdCotizacion, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> Adjudicar([FromBody] CotizacionAdjudicarInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();
        var result = await _servicio.AdjudicarYCrearProyectoAsync(tenantId.Value, input.IdCotizacion, input.JefeProyectoId, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpPost]
    public async Task<IActionResult> EnviarAEvaluacion([FromBody] CotizacionIdInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();
        var result = await _servicio.EnviarAEvaluacionAsync(tenantId.Value, input.IdCotizacion, usuarioId.Value, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> AprobarInterna([FromBody] CotizacionAprobacionInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();
        var result = await _servicio.AprobarInternaAsync(tenantId.Value, input.IdCotizacion, usuarioId.Value, input.Comentario, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    [HttpPost]
    public async Task<IActionResult> RechazarInterna([FromBody] CotizacionAprobacionInput input, CancellationToken cancellationToken)
    {
        var tenantId = ObtenerTenantId();
        var usuarioId = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuarioId.HasValue) return Unauthorized();
        var result = await _servicio.RechazarInternaAsync(tenantId.Value, input.IdCotizacion, usuarioId.Value, input.Comentario, cancellationToken);
        return Json(new { success = result.Success, message = result.Error });
    }

    private int? ObtenerTenantId() => HttpContext.Session.GetInt32(SessionKeys.EmpresaId);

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
