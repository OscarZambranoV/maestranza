using Maestranza.BL.Modelos.PagosEmpresa;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.PagosEmpresa;
using Maestranza.Compartido.Repositorios;

namespace Maestranza.BL.Servicios;

public sealed class PagoEmpresaServicio : IPagoEmpresaServicio
{
    /// <summary>Hasta el día anterior al vencimiento no es pendiente; desde el día de vencimiento sí (0 días de atraso ese mismo día).</summary>
    private const string EstadoCobroAlDia = "AL_DIA";

    private readonly IPagoEmpresaRepositorio _repositorio;

    public PagoEmpresaServicio(IPagoEmpresaRepositorio repositorio) =>
        _repositorio = repositorio;

    public async Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarFacturasAsync(CancellationToken cancellationToken = default)
    {
        var result = await _repositorio.ListarResumenTenantsActivosAsync(cancellationToken).ConfigureAwait(false);
        foreach (var item in result)
        {
            AplicarEstadoResumen(item);
            item.PlanPago = NormalizarTipoPagoMostrar(item.PlanPago);
        }

        return result;
    }

    public async Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarHistorialAsync(int idEmpresa, int anio, CancellationToken cancellationToken = default)
    {
        if (idEmpresa <= 0)
        {
            return Array.Empty<PagoEmpresaFacturaListDto>();
        }

        if (anio < 2000 || anio > 2100)
        {
            anio = DateTime.Today.Year;
        }

        var result = await _repositorio.ListarHistorialAnioAsync(idEmpresa, anio, cancellationToken).ConfigureAwait(false);
        if (result.Count == 0)
        {
            return result;
        }

        return ConstruirCalendarioCobros(result, anio);
    }

    public async Task<ResultadoServicio<int>> GuardarConfiguracionAsync(
        PagoEmpresaConfiguracionSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (solicitud.IdEmpresa <= 0)
        {
            return ResultadoServicio<int>.Fail("Empresa invalida.");
        }

        var tipo = NormalizarTipoPagoDefault(solicitud.TipoPagoDefault);
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return ResultadoServicio<int>.Fail("Debe seleccionar pago mensual o anual.");
        }

        if (solicitud.DiaPagoDefault < 1 || solicitud.DiaPagoDefault > 31)
        {
            return ResultadoServicio<int>.Fail("El dia de pago debe estar entre 1 y 31.");
        }

        var mes = tipo == "ANUAL" ? solicitud.MesPagoDefault : 1;
        if (mes < 1 || mes > 12)
        {
            return ResultadoServicio<int>.Fail("El mes de pago anual debe estar entre 1 y 12.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Usuario invalido.");
        }

        var rows = await _repositorio.GuardarCalendarioTenantAsync(
                solicitud.IdEmpresa,
                tipo,
                solicitud.DiaPagoDefault,
                mes,
                solicitud.CobroPrimerMesInmediato,
                solicitud.UsuarioAccion,
                cancellationToken)
            .ConfigureAwait(false);

        if (rows <= 0)
        {
            return ResultadoServicio<int>.Fail("No se pudo guardar la configuracion de cobro.");
        }

        return ResultadoServicio<int>.Ok(rows);
    }

    public async Task<ResultadoServicio<int>> MarcarPagadaAsync(
        PagoEmpresaMarcarPagadaSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (solicitud.IdEmpresa <= 0)
        {
            return ResultadoServicio<int>.Fail("Empresa invalida.");
        }

        if (!solicitud.Periodo.HasValue)
        {
            return ResultadoServicio<int>.Fail("Periodo de cobro invalido.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Usuario invalido.");
        }

        var plan = NormalizarPlanPagoRequest(solicitud.PlanPago);
        if (string.IsNullOrWhiteSpace(plan))
        {
            return ResultadoServicio<int>.Fail("Debe seleccionar pago mensual o anual.");
        }

        var metodo = NormalizarMetodoPago(solicitud.MetodoPago);
        if (string.IsNullOrWhiteSpace(metodo))
        {
            return ResultadoServicio<int>.Fail("Debe seleccionar un metodo de pago valido.");
        }

        var eco = await _repositorio.ObtenerSuscripcionActivaEconomicaAsync(solicitud.IdEmpresa, cancellationToken).ConfigureAwait(false);
        if (!eco.HasValue)
        {
            return ResultadoServicio<int>.Fail("No hay una suscripcion activa para esa empresa.");
        }

        var monto = plan == "ANUAL"
            ? eco.Value.MontoMensual * 12m
            : eco.Value.MontoMensual;

        var fechaPago = solicitud.FechaPago ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var comprobante = (solicitud.NumeroComprobante ?? string.Empty).Trim();
        var observacion = (solicitud.Observacion ?? string.Empty).Trim();

        var rows = await _repositorio.UpsertMarcarPagadaAsync(
                eco.Value.TenantId,
                eco.Value.SuscripcionTenantId,
                solicitud.Periodo.Value,
                fechaPago,
                metodo,
                string.IsNullOrWhiteSpace(comprobante) ? null : comprobante,
                string.IsNullOrWhiteSpace(observacion) ? null : observacion,
                monto,
                solicitud.UsuarioAccion,
                cancellationToken)
            .ConfigureAwait(false);

        if (rows <= 0)
        {
            return ResultadoServicio<int>.Fail("No se pudo marcar el periodo como pagado.");
        }

        return ResultadoServicio<int>.Ok(rows);
    }

    public async Task<ResultadoServicio<int>> MarcarPorPagarAsync(
        PagoEmpresaMarcarPorPagarSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (solicitud.IdEmpresa <= 0)
        {
            return ResultadoServicio<int>.Fail("Empresa invalida.");
        }

        if (!solicitud.Periodo.HasValue)
        {
            return ResultadoServicio<int>.Fail("Periodo de cobro invalido.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Usuario invalido.");
        }

        var rows = await _repositorio
            .MarcarPorPagarAsync(solicitud.IdEmpresa, solicitud.Periodo.Value, solicitud.UsuarioAccion, cancellationToken)
            .ConfigureAwait(false);

        if (rows <= 0)
        {
            return ResultadoServicio<int>.Fail("No hay un pago registrado para ese periodo y empresa en la base de datos.");
        }

        return ResultadoServicio<int>.Ok(rows);
    }

    private static void AplicarEstadoResumen(PagoEmpresaFacturaListDto item)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var plan = NormalizarTipoPagoMostrar(item.PlanPago);
        if (string.IsNullOrWhiteSpace(plan))
        {
            plan = "MENSUAL";
        }

        var diaPago = item.DiaPagoDefault is >= 1 and <= 31 ? item.DiaPagoDefault : 5;
        var mesPago = item.MesPagoDefault is >= 1 and <= 12 ? item.MesPagoDefault : 1;
        // Misma regla de calendario que ConstruirCalendarioCobros (historial): no usar solo el mes calendario
        // si el primer periodo facturable es posterior (p. ej. alta en junio no debe mostrar mayo vencido).
        var fechaCobro = CalcularFechaCobroVigenteResumen(plan, diaPago, mesPago, hoy, item.FechaInicioSuscripcion, item.CobroPrimerMesInmediato);
        item.PlanPago = plan;

        var pagoCubrePeriodo = string.Equals(item.EstadoPago, "PAGADA", StringComparison.OrdinalIgnoreCase)
            && item.Periodo.HasValue
            && item.Periodo.Value == fechaCobro
            && item.FechaPago.HasValue;

        AsignarEstadoCobroSegunVencimiento(item, hoy, fechaCobro, pagoCubrePeriodo);
        item.Periodo = fechaCobro;
    }

    private static void AsignarEstadoCobroSegunVencimiento(
        PagoEmpresaFacturaListDto item,
        DateOnly hoy,
        DateOnly fechaVencimiento,
        bool pagoCubrePeriodo)
    {
        item.FechaCobroActual = fechaVencimiento;

        if (pagoCubrePeriodo)
        {
            item.EstadoCobro = "PAGADO";
            item.DiasAtraso = 0;
            return;
        }

        // Hasta la víspera del vencimiento no es "pendiente"; desde el día de vencimiento sí (con 0 días de atraso ese mismo día).
        if (hoy < fechaVencimiento)
        {
            item.EstadoCobro = EstadoCobroAlDia;
            item.DiasAtraso = 0;
            return;
        }

        item.EstadoCobro = "PENDIENTE";
        item.DiasAtraso = Math.Max(0, hoy.DayNumber - fechaVencimiento.DayNumber);
    }

    /// <summary>
    /// Periodo vigente para el panel: ultimo vencimiento &lt;= hoy si existe; si todos son futuros en el año, el próximo del calendario.
    /// Replica la construcción de meses del historial (mensual + FechaInicioSuscripcion).
    /// </summary>
    private static DateOnly CalcularFechaCobroVigenteResumen(
        string plan,
        int diaPago,
        int mesPago,
        DateOnly hoy,
        DateOnly? fechaInicioSuscripcion,
        bool cobroPrimerMesInmediato)
    {
        if (plan == "ANUAL")
        {
            return CalcularFechaCobroActual(plan, diaPago, mesPago, hoy);
        }

        var lista = ConstruirPeriodosMensual(hoy.Year, diaPago, fechaInicioSuscripcion, cobroPrimerMesInmediato);
        var elegido = ElegirFechaVencimientoVigenteDesdeLista(lista, hoy);
        if (elegido != default)
        {
            return elegido;
        }

        lista = ConstruirPeriodosMensual(hoy.Year - 1, diaPago, fechaInicioSuscripcion, cobroPrimerMesInmediato);
        elegido = ElegirFechaVencimientoVigenteDesdeLista(lista, hoy);
        if (elegido != default)
        {
            return elegido;
        }

        return CalcularFechaCobroActual(plan, diaPago, mesPago, hoy);
    }

    private static DateOnly ElegirFechaVencimientoVigenteDesdeLista(IReadOnlyList<DateOnly> periodos, DateOnly hoy)
    {
        if (periodos.Count == 0)
        {
            return default;
        }

        var ordenados = periodos.OrderBy(static x => x).ToArray();
        for (var i = ordenados.Length - 1; i >= 0; i--)
        {
            if (ordenados[i] <= hoy)
            {
                return ordenados[i];
            }
        }

        return ordenados[0];
    }

    private static IReadOnlyList<PagoEmpresaFacturaListDto> ConstruirCalendarioCobros(IReadOnlyList<PagoEmpresaFacturaListDto> datos, int anio)
    {
        var baseInfo = datos[0];
        var plan = NormalizarTipoPagoMostrar(baseInfo.PlanPago);
        if (string.IsNullOrWhiteSpace(plan))
        {
            plan = "MENSUAL";
        }

        var diaPago = baseInfo.DiaPagoDefault is >= 1 and <= 31 ? baseInfo.DiaPagoDefault : 5;
        var mesPago = baseInfo.MesPagoDefault is >= 1 and <= 12 ? baseInfo.MesPagoDefault : 1;

        var pagosPorPeriodo = datos
            .Where(static x => x.Periodo.HasValue)
            .GroupBy(static x => x.Periodo!.Value)
            .ToDictionary(static g => g.Key, static g => g.OrderByDescending(static x => x.IdPagoEmpresa ?? 0).First());

        var fechaInicioSub = datos.Select(static x => x.FechaInicioSuscripcion).FirstOrDefault(static x => x.HasValue);
        var cobroPrimerMesInmediato = datos[0].CobroPrimerMesInmediato;

        var periodos = plan == "ANUAL"
            ? ConstruirPeriodosAnual(anio, mesPago, diaPago, fechaInicioSub)
            : ConstruirPeriodosMensual(anio, diaPago, fechaInicioSub, cobroPrimerMesInmediato);

        return periodos.Select(periodo =>
        {
            pagosPorPeriodo.TryGetValue(periodo, out var pago);
            var item = pago is not null ? ClonarPago(pago) : ClonarBase(baseInfo);
            item.Periodo = periodo;
            item.FechaCobroActual = periodo;
            item.FechaVencimiento = periodo;
            item.PlanPago = plan;
            item.EstadoPago = pago?.EstadoPago ?? "POR_PAGAR";
            item.FechaPago = pago?.FechaPago;
            item.IdPagoEmpresa = pago?.IdPagoEmpresa;
            item.MetodoPago = pago?.MetodoPago ?? string.Empty;
            item.NumeroComprobante = pago?.NumeroComprobante ?? string.Empty;
            item.Observacion = pago?.Observacion ?? string.Empty;
            item.NumeroFactura = string.Empty;
            item.Monto = pago?.Monto ?? item.Monto;
            AplicarEstadoCobro(item);
            return item;
        }).ToList();
    }

    private static void AplicarEstadoCobro(PagoEmpresaFacturaListDto item)
    {
        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        var plan = NormalizarTipoPagoMostrar(item.PlanPago);
        if (string.IsNullOrWhiteSpace(plan))
        {
            plan = "MENSUAL";
        }

        var diaPago = item.DiaPagoDefault is >= 1 and <= 31 ? item.DiaPagoDefault : 5;
        var mesPago = item.MesPagoDefault is >= 1 and <= 12 ? item.MesPagoDefault : 1;
        var fechaCobro = item.Periodo ?? CalcularFechaCobroActual(plan, diaPago, mesPago, hoy);

        item.PlanPago = plan;

        var pagoCubrePeriodo = string.Equals(item.EstadoPago, "PAGADA", StringComparison.OrdinalIgnoreCase)
            && item.FechaPago.HasValue;

        AsignarEstadoCobroSegunVencimiento(item, hoy, fechaCobro, pagoCubrePeriodo);
    }

    private static DateOnly CalcularFechaCobroActual(string planPago, int diaPago, int mesPago, DateOnly hoy)
    {
        var year = hoy.Year;
        var month = planPago == "ANUAL" ? mesPago : hoy.Month;
        var day = Math.Min(diaPago, DateTime.DaysInMonth(year, month));
        return new DateOnly(year, month, day);
    }

    private static string NormalizarTipoPagoDefault(string? tipoPago)
    {
        var valor = (tipoPago ?? string.Empty).Trim().ToUpperInvariant();
        return valor is "MENSUAL" or "ANUAL" ? valor : string.Empty;
    }

    private static string NormalizarTipoPagoMostrar(string? tipoPago) =>
        NormalizarTipoPagoDefault(tipoPago);

    private static string NormalizarPlanPagoRequest(string? planPago) =>
        NormalizarTipoPagoDefault(planPago);

    private static string NormalizarMetodoPago(string? metodoPago)
    {
        var valor = (metodoPago ?? string.Empty).Trim().ToUpperInvariant();
        return valor is "TRANSFERENCIA" or "EFECTIVO" or "CHEQUE" or "WEBPAY" or "TARJETA" or "OTRO" ? valor : string.Empty;
    }

    private static DateOnly CrearFechaPeriodo(int year, int month, int diaPago)
    {
        var day = Math.Min(diaPago, DateTime.DaysInMonth(year, month));
        return new DateOnly(year, month, day);
    }

    // Alta posterior al dia de cobro de ese mes => primer periodo el mes siguiente salvo cobroPrimerMesInmediato.
    private static DateOnly PrimerMesCalendarioFacturacionMesual(DateOnly fechaAlta, int diaPago, bool cobroPrimerMesInmediato)
    {
        if (cobroPrimerMesInmediato)
        {
            return new DateOnly(fechaAlta.Year, fechaAlta.Month, 1);
        }

        var fechaCobroEnMesDelAlta = CrearFechaPeriodo(fechaAlta.Year, fechaAlta.Month, diaPago);

        var primerDiaMes = fechaAlta > fechaCobroEnMesDelAlta
            ? fechaAlta.AddMonths(1)
            : fechaAlta;

        return new DateOnly(primerDiaMes.Year, primerDiaMes.Month, 1);
    }

    private static IReadOnlyList<DateOnly> ConstruirPeriodosMensual(int anio, int diaPago, DateOnly? fechaInicioSuscripcion, bool cobroPrimerMesInmediato)
    {
        if (fechaInicioSuscripcion.HasValue)
        {
            var ini = fechaInicioSuscripcion.Value;

            var inicioMes = PrimerMesCalendarioFacturacionMesual(ini, diaPago, cobroPrimerMesInmediato);

            if (anio < inicioMes.Year)
            {
                return Array.Empty<DateOnly>();
            }

            var primerMes = anio == inicioMes.Year ? inicioMes.Month : 1;
            if (primerMes > 12)
            {
                return Array.Empty<DateOnly>();
            }

            return Enumerable.Range(primerMes, 12 - primerMes + 1)
                .Select(mes => CrearFechaPeriodo(anio, mes, diaPago))
                .ToArray();
        }

        return Enumerable.Range(1, 12).Select(mes => CrearFechaPeriodo(anio, mes, diaPago)).ToArray();
    }

    private static IReadOnlyList<DateOnly> ConstruirPeriodosAnual(int anio, int mesPago, int diaPago, DateOnly? fechaInicioSuscripcion)
    {
        var periodo = CrearFechaPeriodo(anio, mesPago, diaPago);
        if (fechaInicioSuscripcion.HasValue && periodo < fechaInicioSuscripcion.Value)
        {
            return Array.Empty<DateOnly>();
        }

        return new[] { periodo };
    }

    private static PagoEmpresaFacturaListDto ClonarBase(PagoEmpresaFacturaListDto item)
    {
        return new PagoEmpresaFacturaListDto
        {
            IdEmpresa = item.IdEmpresa,
            CodigoEmpresa = item.CodigoEmpresa,
            NombreEmpresa = item.NombreEmpresa,
            TienePlanActivo = item.TienePlanActivo,
            Monto = item.Monto,
            PlanPago = item.PlanPago,
            DiaPagoDefault = item.DiaPagoDefault,
            MesPagoDefault = item.MesPagoDefault,
            FechaInicioSuscripcion = item.FechaInicioSuscripcion,
            CobroPrimerMesInmediato = item.CobroPrimerMesInmediato,
            LimiteUsuariosSuscripcion = item.LimiteUsuariosSuscripcion,
            UsuariosHabilitadosTenant = item.UsuariosHabilitadosTenant,
        };
    }

    private static PagoEmpresaFacturaListDto ClonarPago(PagoEmpresaFacturaListDto item)
    {
        return new PagoEmpresaFacturaListDto
        {
            IdPagoEmpresa = item.IdPagoEmpresa,
            IdEmpresa = item.IdEmpresa,
            CodigoEmpresa = item.CodigoEmpresa,
            NombreEmpresa = item.NombreEmpresa,
            TienePlanActivo = item.TienePlanActivo,
            Monto = item.Monto,
            EstadoPago = item.EstadoPago,
            PlanPago = item.PlanPago,
            DiaPagoDefault = item.DiaPagoDefault,
            MesPagoDefault = item.MesPagoDefault,
            FechaInicioSuscripcion = item.FechaInicioSuscripcion,
            CobroPrimerMesInmediato = item.CobroPrimerMesInmediato,
            LimiteUsuariosSuscripcion = item.LimiteUsuariosSuscripcion,
            UsuariosHabilitadosTenant = item.UsuariosHabilitadosTenant,
            FechaPago = item.FechaPago,
            Periodo = item.Periodo,
            MetodoPago = item.MetodoPago,
            NumeroComprobante = item.NumeroComprobante,
            Observacion = item.Observacion,
            FechaVencimiento = item.FechaVencimiento,
        };
    }
}
