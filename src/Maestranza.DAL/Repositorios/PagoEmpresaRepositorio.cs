using Dapper;
using Maestranza.Compartido.PagosEmpresa;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class PagoEmpresaRepositorio : IPagoEmpresaRepositorio
{
    private readonly IDbSession _session;
    private bool? _tenantCalendarioPagosExtendidoEnBd;
    private bool? _suscripcionTieneColCobroPrimerMesInmediato;
    private bool? _suscripcionTieneLimiteUsuarios;

    public PagoEmpresaRepositorio(IDbSession session) =>
        _session = session;

    /// <summary>
    /// El script opcional sql/tenant_pago_calendario.sql agrega Tipo/Dia/Mes en Tenant.
    /// Sin esas columnas el listado usa SuscripcionTenant (DiaCobro, mes desde FechaInicio) y modalidad MENSUAL por defecto.
    /// </summary>
    private async Task<bool> TenantTieneCalendarioPagoExtendidoAsync(CancellationToken cancellationToken)
    {
        if (_tenantCalendarioPagosExtendidoEnBd.HasValue)
        {
            return _tenantCalendarioPagosExtendidoEnBd.Value;
        }

        const string sqlCheck = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_attribute a
             INNER JOIN pg_catalog.pg_class c ON c.oid = a.attrelid AND c.relkind = 'r'
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = 'Tenant'
               AND a.attname IN ('TipoPagoDefault','DiaPagoDefault','MesPagoDefault')
               AND NOT a.attisdropped";

        var n = await _session.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sqlCheck, transaction: _session.Transaction, cancellationToken: cancellationToken));
        _tenantCalendarioPagosExtendidoEnBd = n >= 3;
        return _tenantCalendarioPagosExtendidoEnBd.Value;
    }

    // Columna opcional: sql/suscripcion_cobro_primer_mes_inmediato.sql
    private async Task<bool> SuscripcionTieneCobroPrimerMesInmediatoAsync(CancellationToken cancellationToken)
    {
        if (_suscripcionTieneColCobroPrimerMesInmediato.HasValue)
        {
            return _suscripcionTieneColCobroPrimerMesInmediato.Value;
        }

        const string sqlCheck = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_attribute a
             INNER JOIN pg_catalog.pg_class c ON c.oid = a.attrelid AND c.relkind = 'r'
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = 'SuscripcionTenant'
               AND a.attname = 'CobroPrimerMesInmediato'
               AND NOT a.attisdropped";

        var n = await _session.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sqlCheck, transaction: _session.Transaction, cancellationToken: cancellationToken));
        _suscripcionTieneColCobroPrimerMesInmediato = n >= 1;
        return _suscripcionTieneColCobroPrimerMesInmediato.Value;
    }

    private async Task<bool> SuscripcionTieneLimiteUsuariosAsync(CancellationToken cancellationToken)
    {
        if (_suscripcionTieneLimiteUsuarios.HasValue)
        {
            return _suscripcionTieneLimiteUsuarios.Value;
        }

        var ok = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                _session.Connection!,
                _session.Transaction,
                "SuscripcionTenant",
                "LimiteUsuarios",
                cancellationToken)
            .ConfigureAwait(false);

        _suscripcionTieneLimiteUsuarios = ok;
        return ok;
    }

    public async Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarResumenTenantsActivosAsync(
        CancellationToken cancellationToken = default)
    {
        var ext = await TenantTieneCalendarioPagoExtendidoAsync(cancellationToken).ConfigureAwait(false);
        var exprPlan = ext
            ? @"UPPER(TRIM(COALESCE(NULLIF(TRIM(t.""TipoPagoDefault""), ''), 'MENSUAL')))"
            : @"'MENSUAL'::varchar(20)";
        var exprDia = ext
            ? @"COALESCE(t.""DiaPagoDefault"", st.""DiaCobro"", 5)"
            : @"COALESCE(st.""DiaCobro"", 5)";
        var exprMes = ext
            ? @"COALESCE(t.""MesPagoDefault"", EXTRACT(MONTH FROM st.""FechaInicio"" AT TIME ZONE 'UTC')::int, 1)"
            : @"COALESCE(EXTRACT(MONTH FROM st.""FechaInicio"" AT TIME ZONE 'UTC')::int, 1)";

        var tieneIniCol = await SuscripcionTieneCobroPrimerMesInmediatoAsync(cancellationToken).ConfigureAwait(false);
        var exprSusIniInner = tieneIniCol
            ? @"COALESCE(x.""CobroPrimerMesInmediato"", 0) AS ""CobroPrimerMesInmediato"""
            : @"0::smallint AS ""CobroPrimerMesInmediato""";
        var exprSusIniOuter = tieneIniCol
            ? @"(COALESCE(st.""CobroPrimerMesInmediato"", 0) <> 0)"
            : @"FALSE";

        var tieneLimCol = await SuscripcionTieneLimiteUsuariosAsync(cancellationToken).ConfigureAwait(false);
        var exprSusLimInner = tieneLimCol
            ? @"x.""LimiteUsuarios"" AS ""LimiteUsuariosSuscripcion"""
            : @"NULL::int AS ""LimiteUsuariosSuscripcion""";

        var sql = $@"
            SELECT
                lp.""Id"" AS ""IdPagoEmpresa"",
                NULL::int AS ""IdFactura"",
                t.""Id""::int AS ""IdEmpresa"",
                COALESCE(t.""Slug"", '') AS ""CodigoEmpresa"",
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS ""NombreEmpresa"",
                '' AS ""NumeroFactura"",
                CASE
                    WHEN st.""Id"" IS NOT NULL
                     AND UPPER(TRIM(COALESCE(st.""Estado"", ''))) = 'ACTIVA'
                     AND st.""FechaInicio"" <= CURRENT_TIMESTAMP
                     AND (st.""FechaFin"" IS NULL OR st.""FechaFin"" >= CURRENT_TIMESTAMP)
                    THEN 1 ELSE 0
                END AS ""TienePlanActivo"",
                COALESCE(lp.""MontoFacturado"", st.""MontoMensual"", 0::numeric) AS ""Monto"",
                CASE
                    WHEN lp.""Id"" IS NULL THEN 'POR_PAGAR'
                    WHEN UPPER(TRIM(COALESCE(lp.""Estado"", ''))) = 'PAGADO' THEN 'PAGADA'
                    ELSE 'POR_PAGAR'
                END AS ""EstadoPago"",
                {exprPlan} AS ""PlanPago"",
                ({exprDia})::int AS ""DiaPagoDefault"",
                ({exprMes})::int AS ""MesPagoDefault"",
                CASE
                    WHEN st.""Id"" IS NULL THEN NULL::date
                    ELSE (st.""FechaInicio"" AT TIME ZONE 'UTC')::date
                END AS ""FechaInicioSuscripcion"",
                NULL::date AS ""FechaFactura"",
                lp.""FechaVencimiento""::date AS ""FechaVencimiento"",
                (lp.""FechaPago"" AT TIME ZONE 'UTC')::date AS ""FechaPago"",
                CASE
                    WHEN lp.""Id"" IS NULL THEN NULL
                    ELSE (
                        make_date(lp.""PeriodoAnio"", lp.""PeriodoMes"", 1)
                        + (
                            LEAST(
                                ({exprDia}),
                                EXTRACT(DAY FROM (
                                    DATE_TRUNC(
                                        'month',
                                        make_date(lp.""PeriodoAnio"", lp.""PeriodoMes"", 1)::timestamp
                                        + INTERVAL '1 month - 1 day'
                                    )
                                ))::integer
                            ) - 1
                        ) * INTERVAL '1 day'
                    )::date
                END AS ""Periodo"",
                COALESCE(lp.""MetodoPago"", '') AS ""MetodoPago"",
                COALESCE(lp.""Referencia"", '') AS ""NumeroComprobante"",
                COALESCE(lp.""Notas"", '') AS ""Observacion"",
                {exprSusIniOuter} AS ""CobroPrimerMesInmediato"",
                st.""LimiteUsuariosSuscripcion"" AS ""LimiteUsuariosSuscripcion"",
                (
                    SELECT COUNT(*)::int
                    FROM public.""Usuario"" u
                    WHERE u.""TenantId"" = t.""Id""
                      AND COALESCE(u.""bHabilitado"", 1) = 1
                      AND COALESCE(u.""bEsSuperAdmin"", 0) = 0
                ) AS ""UsuariosHabilitadosTenant""
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT ranked.*
                FROM (
                    SELECT
                        x.""Id"",
                        x.""TenantId"",
                        x.""Plan"",
                        x.""MontoMensual"",
                        x.""DiaCobro"",
                        x.""FechaInicio"",
                        x.""FechaFin"",
                        x.""Estado"",
                        {exprSusLimInner},
                        {exprSusIniInner},
                        ROW_NUMBER() OVER (ORDER BY x.""FechaInicio"" DESC NULLS LAST, x.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" x
                    WHERE x.""TenantId"" = t.""Id""
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                ) ranked
                WHERE ranked.rn = 1
            ) st ON TRUE
            LEFT JOIN LATERAL (
                SELECT ps.*
                FROM public.""PagoSuscripcion"" ps
                WHERE ps.""TenantId"" = t.""Id""
                  AND st.""Id"" IS NOT NULL
                  AND ps.""SuscripcionTenantId"" = st.""Id""
                  AND COALESCE(ps.""bHabilitado"", 1) = 1
                ORDER BY ps.""PeriodoAnio"" DESC, ps.""PeriodoMes"" DESC, ps.""Id"" DESC
                LIMIT 1
            ) lp ON TRUE
            WHERE COALESCE(t.""bHabilitado"", 1) = 1
            ORDER BY ""NombreEmpresa"", t.""Id""";

        var rows = await _session.Connection.QueryAsync<PagoEmpresaFacturaListDto>(
            new CommandDefinition(sql, transaction: _session.Transaction, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<PagoEmpresaFacturaListDto>> ListarHistorialAnioAsync(
        int idTenant,
        int anio,
        CancellationToken cancellationToken = default)
    {
        var ext = await TenantTieneCalendarioPagoExtendidoAsync(cancellationToken).ConfigureAwait(false);
        var exprPlan = ext
            ? @"UPPER(TRIM(COALESCE(NULLIF(TRIM(t.""TipoPagoDefault""), ''), 'MENSUAL')))"
            : @"'MENSUAL'::varchar(20)";
        var exprDia = ext
            ? @"COALESCE(t.""DiaPagoDefault"", st.""DiaCobro"", 5)"
            : @"COALESCE(st.""DiaCobro"", 5)";
        var exprMes = ext
            ? @"COALESCE(t.""MesPagoDefault"", EXTRACT(MONTH FROM st.""FechaInicio"" AT TIME ZONE 'UTC')::int, 1)"
            : @"COALESCE(EXTRACT(MONTH FROM st.""FechaInicio"" AT TIME ZONE 'UTC')::int, 1)";

        var tieneIniCol = await SuscripcionTieneCobroPrimerMesInmediatoAsync(cancellationToken).ConfigureAwait(false);
        var exprSusIniInner = tieneIniCol
            ? @"COALESCE(x.""CobroPrimerMesInmediato"", 0) AS ""CobroPrimerMesInmediato"""
            : @"0::smallint AS ""CobroPrimerMesInmediato""";
        var exprSusIniOuter = tieneIniCol
            ? @"(COALESCE(st.""CobroPrimerMesInmediato"", 0) <> 0)"
            : @"FALSE";

        var sql = $@"
            SELECT
                ps.""Id"" AS ""IdPagoEmpresa"",
                NULL::int AS ""IdFactura"",
                t.""Id""::int AS ""IdEmpresa"",
                COALESCE(t.""Slug"", '') AS ""CodigoEmpresa"",
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS ""NombreEmpresa"",
                '' AS ""NumeroFactura"",
                CASE
                    WHEN st.""Id"" IS NOT NULL
                     AND UPPER(TRIM(COALESCE(st.""Estado"", ''))) = 'ACTIVA'
                     AND st.""FechaInicio"" <= CURRENT_TIMESTAMP
                     AND (st.""FechaFin"" IS NULL OR st.""FechaFin"" >= CURRENT_TIMESTAMP)
                    THEN 1 ELSE 0
                END AS ""TienePlanActivo"",
                COALESCE(ps.""MontoFacturado"", st.""MontoMensual"", 0::numeric) AS ""Monto"",
                CASE
                    WHEN UPPER(TRIM(COALESCE(ps.""Estado"", ''))) = 'PAGADO' THEN 'PAGADA'
                    ELSE 'POR_PAGAR'
                END AS ""EstadoPago"",
                {exprPlan} AS ""PlanPago"",
                ({exprDia})::int AS ""DiaPagoDefault"",
                ({exprMes})::int AS ""MesPagoDefault"",
                NULL::date AS ""FechaFactura"",
                ps.""FechaVencimiento""::date AS ""FechaVencimiento"",
                (ps.""FechaPago"" AT TIME ZONE 'UTC')::date AS ""FechaPago"",
                (
                    make_date(ps.""PeriodoAnio"", ps.""PeriodoMes"", 1)
                    + (
                        LEAST(
                            ({exprDia}),
                            EXTRACT(DAY FROM (
                                DATE_TRUNC(
                                    'month',
                                    make_date(ps.""PeriodoAnio"", ps.""PeriodoMes"", 1)::timestamp
                                    + INTERVAL '1 month - 1 day'
                                )
                            ))::integer
                        ) - 1
                    ) * INTERVAL '1 day'
                )::date AS ""Periodo"",
                COALESCE(ps.""MetodoPago"", '') AS ""MetodoPago"",
                COALESCE(ps.""Referencia"", '') AS ""NumeroComprobante"",
                COALESCE(ps.""Notas"", '') AS ""Observacion"",
                (st.""FechaInicio"" AT TIME ZONE 'UTC')::date AS ""FechaInicioSuscripcion"",
                {exprSusIniOuter} AS ""CobroPrimerMesInmediato""
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT ranked.*
                FROM (
                    SELECT
                        x.""Id"",
                        x.""TenantId"",
                        x.""Plan"",
                        x.""MontoMensual"",
                        x.""DiaCobro"",
                        x.""FechaInicio"",
                        x.""FechaFin"",
                        x.""Estado"",
                        {exprSusIniInner},
                        ROW_NUMBER() OVER (ORDER BY x.""FechaInicio"" DESC NULLS LAST, x.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" x
                    WHERE x.""TenantId"" = t.""Id""
                      AND COALESCE(x.""bHabilitado"", 1) = 1
                ) ranked
                WHERE ranked.rn = 1
            ) st ON TRUE
            INNER JOIN public.""PagoSuscripcion"" ps
                ON ps.""TenantId"" = t.""Id""
               AND COALESCE(ps.""bHabilitado"", 1) = 1
               AND ps.""PeriodoAnio"" = @Anio
               AND st.""Id"" IS NOT NULL
               AND ps.""SuscripcionTenantId"" = st.""Id""
            WHERE COALESCE(t.""bHabilitado"", 1) = 1
              AND t.""Id"" = @IdTenant
            ORDER BY ps.""PeriodoMes"" ASC, ps.""Id"" ASC";

        var rows = await _session.Connection.QueryAsync<PagoEmpresaFacturaListDto>(
            new CommandDefinition(sql, new { IdTenant = (long)idTenant, Anio = anio }, _session.Transaction, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<int> GuardarCalendarioTenantAsync(
        int idTenant,
        string tipoPagoDefault,
        int diaPagoDefault,
        int mesPagoDefault,
        bool cobroPrimerMesInmediato,
        long usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        const string sqlTenant = @"
            UPDATE public.""Tenant"" t
               SET ""TipoPagoDefault"" = @Tipo,
                   ""DiaPagoDefault"" = @Dia,
                   ""MesPagoDefault"" = @Mes,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @Usuario
             WHERE t.""Id"" = @Id
               AND COALESCE(t.""bHabilitado"", 1) = 1";

        var diaCobro = Math.Clamp(Math.Min(diaPagoDefault, 28), 1, 28);

        var tieneIniCol = await SuscripcionTieneCobroPrimerMesInmediatoAsync(cancellationToken).ConfigureAwait(false);
        const string sqlSubConIni = @"
            UPDATE public.""SuscripcionTenant"" s
               SET ""DiaCobro"" = @DiaCobro,
                   ""CobroPrimerMesInmediato"" = @Ini,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @Usuario
             FROM (
                 SELECT x.""Id"",
                        ROW_NUMBER() OVER (ORDER BY x.""FechaInicio"" DESC NULLS LAST, x.""Id"" DESC) AS rn
                   FROM public.""SuscripcionTenant"" x
                  WHERE x.""TenantId"" = @Id
                    AND COALESCE(x.""bHabilitado"", 1) = 1
             ) cur
             WHERE s.""Id"" = cur.""Id""
               AND cur.rn = 1";

        const string sqlSubSinIni = @"
            UPDATE public.""SuscripcionTenant"" s
               SET ""DiaCobro"" = @DiaCobro,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @Usuario
             FROM (
                 SELECT x.""Id"",
                        ROW_NUMBER() OVER (ORDER BY x.""FechaInicio"" DESC NULLS LAST, x.""Id"" DESC) AS rn
                   FROM public.""SuscripcionTenant"" x
                  WHERE x.""TenantId"" = @Id
                    AND COALESCE(x.""bHabilitado"", 1) = 1
             ) cur
             WHERE s.""Id"" = cur.""Id""
               AND cur.rn = 1";

        var sqlSub = tieneIniCol ? sqlSubConIni : sqlSubSinIni;

        var subRows = tieneIniCol
            ? await _session.Connection.ExecuteAsync(
                new CommandDefinition(
                    sqlSub,
                    new { Id = (long)idTenant, DiaCobro = diaCobro, Ini = cobroPrimerMesInmediato ? 1 : 0, Usuario = usuarioModificacion },
                    _session.Transaction,
                    cancellationToken: cancellationToken))
            : await _session.Connection.ExecuteAsync(
                new CommandDefinition(sqlSub, new { Id = (long)idTenant, DiaCobro = diaCobro, Usuario = usuarioModificacion }, _session.Transaction, cancellationToken: cancellationToken));

        if (subRows <= 0)
        {
            return 0;
        }

        var ext = await TenantTieneCalendarioPagoExtendidoAsync(cancellationToken).ConfigureAwait(false);
        if (ext)
        {
            await _session.Connection.ExecuteAsync(
                new CommandDefinition(
                    sqlTenant,
                    new { Id = (long)idTenant, Tipo = tipoPagoDefault, Dia = diaPagoDefault, Mes = mesPagoDefault, Usuario = usuarioModificacion },
                    _session.Transaction,
                    cancellationToken: cancellationToken));
        }

        return subRows;
    }

    private readonly record struct SuscripcionEconomicaRow(long SuscripcionTenantId, long TenantId, decimal MontoMensual);

    public async Task<(long SuscripcionTenantId, long TenantId, decimal MontoMensual)?> ObtenerSuscripcionActivaEconomicaAsync(
        int idTenant,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT cur.""SuscripcionTenantId"",
                   cur.""TenantId"",
                   COALESCE(cur.""MontoMensual"", 0)::numeric AS ""MontoMensual""
              FROM (
                  SELECT s.""Id"" AS ""SuscripcionTenantId"",
                         s.""TenantId"",
                         s.""MontoMensual"",
                         ROW_NUMBER() OVER (ORDER BY s.""FechaInicio"" DESC NULLS LAST, s.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" s
                   WHERE s.""TenantId"" = @TenantId
                     AND COALESCE(s.""bHabilitado"", 1) = 1
              ) cur
             WHERE cur.rn = 1";

        var row = await _session.Connection.QueryFirstOrDefaultAsync<SuscripcionEconomicaRow>(
            new CommandDefinition(sql, new { TenantId = (long)idTenant }, _session.Transaction, cancellationToken: cancellationToken));

        if (row.TenantId <= 0 || row.SuscripcionTenantId <= 0)
        {
            return null;
        }

        return (row.SuscripcionTenantId, row.TenantId, row.MontoMensual);
    }

    public async Task<int> UpsertMarcarPagadaAsync(
        long tenantId,
        long suscripcionTenantId,
        DateOnly periodo,
        DateOnly fechaPago,
        string metodoPago,
        string? numeroComprobante,
        string? observacion,
        decimal montoFacturado,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        var vencimiento = VencimientoPeriodo(periodo.Year, periodo.Month, periodo.Day);
        var fechaPagoTs = fechaPago.ToDateTime(TimeOnly.MinValue).ToUniversalTime();

        const string upsert = @"
            INSERT INTO public.""PagoSuscripcion"" (
                ""TenantId"",
                ""SuscripcionTenantId"",
                ""PeriodoAnio"",
                ""PeriodoMes"",
                ""MontoFacturado"",
                ""Estado"",
                ""FechaVencimiento"",
                ""FechaPago"",
                ""MetodoPago"",
                ""Referencia"",
                ""Notas"",
                ""bHabilitado"",
                ""FechaCreacion"",
                ""UsuarioCreacion"")
            VALUES (
                @TenantId,
                @SubId,
                @Anio,
                @Mes,
                @Monto,
                'Pagado',
                @Vencimiento,
                @FechaPago,
                @Metodo,
                @Ref,
                @Notas,
                1,
                NOW(),
                @Usuario)
            ON CONFLICT (""SuscripcionTenantId"", ""PeriodoAnio"", ""PeriodoMes"") WHERE (""bHabilitado"" = 1)
            DO UPDATE SET
                ""TenantId"" = EXCLUDED.""TenantId"",
                ""MontoFacturado"" = EXCLUDED.""MontoFacturado"",
                ""Estado"" = EXCLUDED.""Estado"",
                ""FechaVencimiento"" = EXCLUDED.""FechaVencimiento"",
                ""FechaPago"" = EXCLUDED.""FechaPago"",
                ""MetodoPago"" = EXCLUDED.""MetodoPago"",
                ""Referencia"" = EXCLUDED.""Referencia"",
                ""Notas"" = EXCLUDED.""Notas"",
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = EXCLUDED.""UsuarioCreacion""";

        return await _session.Connection.ExecuteAsync(
            new CommandDefinition(
                upsert,
                new
                {
                    TenantId = tenantId,
                    SubId = suscripcionTenantId,
                    Anio = periodo.Year,
                    Mes = periodo.Month,
                    Monto = montoFacturado,
                    Vencimiento = vencimiento,
                    FechaPago = fechaPagoTs,
                    Metodo = metodoPago,
                    Ref = numeroComprobante,
                    Notas = observacion,
                    Usuario = usuarioAccion,
                },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }

    public async Task<int> MarcarPorPagarAsync(
        int idTenant,
        DateOnly periodo,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        const string lookup = @"
            SELECT ps.""Id""
              FROM public.""PagoSuscripcion"" ps
             WHERE ps.""TenantId"" = @TenantId
               AND ps.""PeriodoAnio"" = @Anio
               AND ps.""PeriodoMes"" = @Mes
               AND COALESCE(ps.""bHabilitado"", 1) = 1
             ORDER BY ps.""Id"" DESC
             LIMIT 1";

        var idRow = await _session.Connection.QuerySingleOrDefaultAsync<long?>(
            new CommandDefinition(
                lookup,
                new { TenantId = (long)idTenant, Anio = periodo.Year, Mes = periodo.Month },
                _session.Transaction,
                cancellationToken: cancellationToken));

        if (!idRow.HasValue || idRow.Value <= 0)
        {
            return 0;
        }

        const string upd = @"
            UPDATE public.""PagoSuscripcion""
               SET ""Estado"" = 'Pendiente',
                   ""FechaPago"" = NULL,
                   ""MetodoPago"" = NULL,
                   ""Referencia"" = NULL,
                   ""Notas"" = NULL,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @Usuario
             WHERE ""Id"" = @Id";

        return await _session.Connection.ExecuteAsync(
            new CommandDefinition(
                upd,
                new { Id = idRow.Value, Usuario = usuarioAccion },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }

    private static DateOnly VencimientoPeriodo(int año, int mes, int díaDeseado)
    {
        var último = DateTime.DaysInMonth(año, mes);
        var día = Math.Clamp(díaDeseado, 1, último);
        return new DateOnly(año, mes, día);
    }
}
