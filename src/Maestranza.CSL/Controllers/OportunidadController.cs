using System.Collections.Concurrent;
using Maestranza.BL.Servicios;
using Maestranza.CSL.Models;
using Maestranza.CSL.Models.Oportunidad;
using Microsoft.AspNetCore.Mvc;

namespace Maestranza.CSL.Controllers;

public sealed class OportunidadController : Controller
{
    private static readonly ConcurrentDictionary<int, IReadOnlyDictionary<DateOnly, string>> ChileHolidayCache = new();

    private readonly IOportunidadServicio _oportunidadServicio;

    public OportunidadController(IOportunidadServicio oportunidadServicio)
    {
        _oportunidadServicio = oportunidadServicio;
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

        ViewData["Title"] = "Oportunidad de negocio";
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> ListarClientes(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _oportunidadServicio.ListarClientesAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> ListarOrigenes(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _oportunidadServicio.ListarOrigenesAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> ListarEstados(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _oportunidadServicio.ListarEstadosAsync(tenantId.Value, cancellationToken);
        return Json(data);
    }

    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken cancellationToken)
    {
        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        if (!tenantId.HasValue)
        {
            return Unauthorized();
        }

        var data = await _oportunidadServicio.ListarRecientesAsync(tenantId.Value, 80, cancellationToken);
        return Json(data);
    }

    [HttpPost]
    public async Task<IActionResult> Guardar([FromForm] OportunidadGuardarInput input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var tenantId = HttpContext.Session.GetInt32(SessionKeys.EmpresaId);
        var usuario = HttpContext.Session.GetInt32(SessionKeys.UserId);
        if (!tenantId.HasValue || !usuario.HasValue)
        {
            return Unauthorized();
        }

        static DateOnly? ToDateOnly(DateTime? dt) =>
            dt.HasValue ? DateOnly.FromDateTime(dt.Value.Date) : null;

        var parametros = new OportunidadGuardarParametros
        {
            Id = input.Id,
            TenantId = tenantId.Value,
            UsuarioAccion = usuario.Value,
            ClienteId = input.ClienteId,
            Titulo = input.Titulo,
            Descripcion = input.Descripcion,
            ContactoNombre = input.ContactoNombre,
            OrigenOportunidadId = input.OrigenOportunidadId,
            OrigenDetalle = input.OrigenDetalle,
            CodigoReferencia = input.CodigoReferencia,
            TelefonoContacto = input.TelefonoContacto,
            PlazoRespuesta = ToDateOnly(input.PlazoRespuesta),
            PlazoEjecucionDiasHabiles = input.PlazoEjecucionDiasHabiles,
            FechaEstimadaInicio = ToDateOnly(input.FechaEstimadaInicio),
            FechaEstimadaEntrega = ToDateOnly(input.FechaEstimadaEntrega),
            EstadoOportunidadId = input.EstadoOportunidadId
        };

        var result = await _oportunidadServicio.GuardarAsync(parametros, cancellationToken);
        return Json(new { success = result.Success, message = result.Error, id = result.Data });
    }

    [HttpGet]
    public IActionResult CalcularFechaEntrega(string fechaInicio, int plazoDiasHabiles)
    {
        if (!DateOnly.TryParse(fechaInicio, out var fechaBase))
        {
            return Json(new { success = false, message = "La fecha de inicio es invalida." });
        }

        if (plazoDiasHabiles <= 0)
        {
            return Json(new { success = false, message = "El plazo debe ser mayor a cero." });
        }

        var feriadosAplicados = new List<object>();
        string? warning = null;
        var remaining = plazoDiasHabiles;
        var fechaCursor = fechaBase;

        while (remaining > 0)
        {
            var esFinDeSemana = fechaCursor.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            var feriadosAnio = ObtenerFeriadosChile(fechaCursor.Year);
            var esFeriado = feriadosAnio.TryGetValue(fechaCursor, out var nombreFeriado);
            if (!esFinDeSemana && !esFeriado)
            {
                remaining -= 1;
                if (remaining == 0)
                {
                    break;
                }
            }
            else if (esFeriado)
            {
                feriadosAplicados.Add(new
                {
                    fecha = fechaCursor.ToString("yyyy-MM-dd"),
                    nombre = nombreFeriado
                });
            }

            fechaCursor = fechaCursor.AddDays(1);
        }

        return Json(new
        {
            success = true,
            fechaEntrega = fechaCursor.ToString("yyyy-MM-dd"),
            feriados = feriadosAplicados,
            warning
        });
    }

    private static IReadOnlyDictionary<DateOnly, string> ObtenerFeriadosChile(int year)
    {
        return ChileHolidayCache.GetOrAdd(year, ConstruirFeriadosChile);
    }

    private static IReadOnlyDictionary<DateOnly, string> ConstruirFeriadosChile(int year)
    {
        var feriados = new Dictionary<DateOnly, string>
        {
            [new DateOnly(year, 1, 1)] = "Ano Nuevo",
            [new DateOnly(year, 5, 1)] = "Dia del Trabajo",
            [new DateOnly(year, 5, 21)] = "Dia de las Glorias Navales",
            [new DateOnly(year, 6, 20)] = "Dia Nacional de los Pueblos Indigenas",
            [new DateOnly(year, 7, 16)] = "Dia de la Virgen del Carmen",
            [new DateOnly(year, 8, 15)] = "Asuncion de la Virgen",
            [new DateOnly(year, 9, 18)] = "Independencia Nacional",
            [new DateOnly(year, 9, 19)] = "Dia de las Glorias del Ejercito",
            [new DateOnly(year, 10, 31)] = "Dia de las Iglesias Evangelicas y Protestantes",
            [new DateOnly(year, 11, 1)] = "Dia de Todos los Santos",
            [new DateOnly(year, 12, 8)] = "Inmaculada Concepcion",
            [new DateOnly(year, 12, 25)] = "Navidad"
        };

        var domingoPascua = CalcularDomingoPascua(year);
        feriados[domingoPascua.AddDays(-2)] = "Viernes Santo";
        feriados[domingoPascua.AddDays(-1)] = "Sabado Santo";

        return feriados;
    }

    private static DateOnly CalcularDomingoPascua(int year)
    {
        var a = year % 19;
        var b = year / 100;
        var c = year % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var month = (h + l - 7 * m + 114) / 31;
        var day = ((h + l - 7 * m + 114) % 31) + 1;
        return new DateOnly(year, month, day);
    }
}
