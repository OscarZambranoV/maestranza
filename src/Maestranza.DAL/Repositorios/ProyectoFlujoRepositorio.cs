using Dapper;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class ProyectoFlujoRepositorio : IProyectoFlujoRepositorio
{
    private readonly IDbSession _session;

    public ProyectoFlujoRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<ProyectoFlujoListItemDto>> ListarAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default)
    {
        var sql = await SoportaClienteEnCotizacionAsync(cancellationToken)
            ? @"
            WITH cot_opp AS (
                SELECT DISTINCT ON (c.""OportunidadId"")
                    c.*
                FROM public.""Cotizacion"" c
                WHERE c.""TenantId"" = @TenantId
                  AND c.""OrigenCotizacion"" = 'Oportunidad'
                  AND c.""OportunidadId"" IS NOT NULL
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                ORDER BY c.""OportunidadId"", c.""Version"" DESC, c.""FechaCreacion"" DESC
            )
            SELECT
                COALESCE('EXP-' || ec.""Id"", 'OP-' || op.""Id"") AS FlujoId,
                'Oportunidad' AS TipoRaiz,
                ec.""Id"" AS ExpedienteComercialId,
                COALESCE(ec.""Codigo"", '') AS CodigoExpediente,
                COALESCE(ec.""Estado"", '') AS EstadoExpediente,
                op.""Id"" AS OportunidadId,
                fa.""Id"" AS FlujoAprobacionId,
                cot.""Id"" AS CotizacionId,
                pry.""Id"" AS ProyectoId,
                COALESCE(ec.""Codigo"", pry.""Codigo"", cot.""Codigo"", op.""Codigo"") AS Codigo,
                COALESCE(ec.""Titulo"", pry.""Nombre"", cot.""Titulo"", op.""Titulo"") AS Titulo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                'Oportunidad' AS Origen,
                CASE
                    WHEN COALESCE(fac.""CantidadFacturas"", 0) > 0 THEN 'Cobranza'
                    WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                    WHEN cot.""Id"" IS NOT NULL THEN 'Cotizacion'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'EnCurso' THEN 'Aprobacion oportunidad'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'Aprobado' THEN 'Cotizacion'
                    ELSE 'Oportunidad'
                END AS FaseActual,
                COALESCE(ec.""FechaCreacion"", op.""FechaCreacion"") AS FechaInicio,
                COALESCE(pry.""MontoAdjudicado"", cot.""TotalConIVA"", op.""MontoEstimadoCliente"", 0) AS Monto,
                eo.""Nombre"" AS EstadoOportunidad,
                fa.""EstadoFlujo"" AS EstadoFlujoAprobacion,
                cot.""Estado"" AS EstadoCotizacion,
                ep.""Nombre"" AS EstadoProyecto
            FROM public.""Oportunidad"" op
            LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = op.""ExpedienteComercialId"" AND ec.""TenantId"" = op.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            LEFT JOIN LATERAL (
                SELECT f.*
                FROM public.""FlujoAprobacionOportunidad"" f
                WHERE f.""TenantId"" = op.""TenantId""
                  AND f.""OportunidadId"" = op.""Id""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                ORDER BY f.""FechaCreacion"" DESC
                LIMIT 1
            ) fa ON TRUE
            LEFT JOIN cot_opp cot ON cot.""OportunidadId"" = op.""Id""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = cot.""Id"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
            LEFT JOIN LATERAL (
                SELECT COUNT(*)::int AS ""CantidadFacturas""
                FROM public.""FacturaCliente"" f
                WHERE f.""TenantId"" = op.""TenantId""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND (
                      (ec.""Id"" IS NOT NULL AND f.""ExpedienteComercialId"" = ec.""Id"")
                      OR (pry.""Id"" IS NOT NULL AND f.""ProyectoId"" = pry.""Id"")
                  )
            ) fac ON TRUE
            WHERE op.""TenantId"" = @TenantId
              AND COALESCE(op.""bHabilitado"", 1) = 1
            UNION ALL
            SELECT
                COALESCE('EXP-' || ec.""Id"", 'COT-' || c.""Id"") AS FlujoId,
                'Directa' AS TipoRaiz,
                ec.""Id"" AS ExpedienteComercialId,
                COALESCE(ec.""Codigo"", '') AS CodigoExpediente,
                COALESCE(ec.""Estado"", '') AS EstadoExpediente,
                NULL::bigint AS OportunidadId,
                NULL::bigint AS FlujoAprobacionId,
                c.""Id"" AS CotizacionId,
                pry.""Id"" AS ProyectoId,
                COALESCE(ec.""Codigo"", pry.""Codigo"", c.""Codigo"") AS Codigo,
                COALESCE(ec.""Titulo"", pry.""Nombre"", c.""Titulo"") AS Titulo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                'Directa' AS Origen,
                CASE
                    WHEN COALESCE(fac.""CantidadFacturas"", 0) > 0 THEN 'Cobranza'
                    WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                    WHEN c.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                    WHEN c.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                    ELSE 'Cotizacion'
                END AS FaseActual,
                COALESCE(ec.""FechaCreacion"", c.""FechaCreacion"") AS FechaInicio,
                COALESCE(pry.""MontoAdjudicado"", c.""TotalConIVA"", 0) AS Monto,
                'No aplica' AS EstadoOportunidad,
                NULL::text AS EstadoFlujoAprobacion,
                c.""Estado"" AS EstadoCotizacion,
                ep.""Nombre"" AS EstadoProyecto
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = c.""ExpedienteComercialId"" AND ec.""TenantId"" = c.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = c.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
            LEFT JOIN LATERAL (
                SELECT COUNT(*)::int AS ""CantidadFacturas""
                FROM public.""FacturaCliente"" f
                WHERE f.""TenantId"" = c.""TenantId""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND (
                      (ec.""Id"" IS NOT NULL AND f.""ExpedienteComercialId"" = ec.""Id"")
                      OR (pry.""Id"" IS NOT NULL AND f.""ProyectoId"" = pry.""Id"")
                  )
            ) fac ON TRUE
            WHERE c.""TenantId"" = @TenantId
              AND c.""OrigenCotizacion"" = 'Directa'
              AND c.""OportunidadId"" IS NULL
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY FechaInicio DESC
            LIMIT @MaxFilas"
            : @"
            WITH cot_opp AS (
                SELECT DISTINCT ON (c.""OportunidadId"")
                    c.*
                FROM public.""Cotizacion"" c
                WHERE c.""TenantId"" = @TenantId
                  AND c.""OrigenCotizacion"" = 'Oportunidad'
                  AND c.""OportunidadId"" IS NOT NULL
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                ORDER BY c.""OportunidadId"", c.""Version"" DESC, c.""FechaCreacion"" DESC
            )
            SELECT
                COALESCE('EXP-' || ec.""Id"", 'OP-' || op.""Id"") AS FlujoId,
                'Oportunidad' AS TipoRaiz,
                ec.""Id"" AS ExpedienteComercialId,
                COALESCE(ec.""Codigo"", '') AS CodigoExpediente,
                COALESCE(ec.""Estado"", '') AS EstadoExpediente,
                op.""Id"" AS OportunidadId,
                fa.""Id"" AS FlujoAprobacionId,
                cot.""Id"" AS CotizacionId,
                pry.""Id"" AS ProyectoId,
                COALESCE(ec.""Codigo"", pry.""Codigo"", cot.""Codigo"", op.""Codigo"") AS Codigo,
                COALESCE(ec.""Titulo"", pry.""Nombre"", cot.""Titulo"", op.""Titulo"") AS Titulo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                'Oportunidad' AS Origen,
                CASE
                    WHEN COALESCE(fac.""CantidadFacturas"", 0) > 0 THEN 'Cobranza'
                    WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                    WHEN cot.""Id"" IS NOT NULL THEN 'Cotizacion'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'EnCurso' THEN 'Aprobacion oportunidad'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'Aprobado' THEN 'Cotizacion'
                    ELSE 'Oportunidad'
                END AS FaseActual,
                COALESCE(ec.""FechaCreacion"", op.""FechaCreacion"") AS FechaInicio,
                COALESCE(pry.""MontoAdjudicado"", cot.""TotalConIVA"", op.""MontoEstimadoCliente"", 0) AS Monto,
                eo.""Nombre"" AS EstadoOportunidad,
                fa.""EstadoFlujo"" AS EstadoFlujoAprobacion,
                cot.""Estado"" AS EstadoCotizacion,
                ep.""Nombre"" AS EstadoProyecto
            FROM public.""Oportunidad"" op
            LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = op.""ExpedienteComercialId"" AND ec.""TenantId"" = op.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            LEFT JOIN LATERAL (
                SELECT f.*
                FROM public.""FlujoAprobacionOportunidad"" f
                WHERE f.""TenantId"" = op.""TenantId""
                  AND f.""OportunidadId"" = op.""Id""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                ORDER BY f.""FechaCreacion"" DESC
                LIMIT 1
            ) fa ON TRUE
            LEFT JOIN cot_opp cot ON cot.""OportunidadId"" = op.""Id""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = cot.""Id"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
            LEFT JOIN LATERAL (
                SELECT COUNT(*)::int AS ""CantidadFacturas""
                FROM public.""FacturaCliente"" f
                WHERE f.""TenantId"" = op.""TenantId""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND (
                      (ec.""Id"" IS NOT NULL AND f.""ExpedienteComercialId"" = ec.""Id"")
                      OR (pry.""Id"" IS NOT NULL AND f.""ProyectoId"" = pry.""Id"")
                  )
            ) fac ON TRUE
            WHERE op.""TenantId"" = @TenantId
              AND COALESCE(op.""bHabilitado"", 1) = 1
            ORDER BY op.""FechaCreacion"" DESC
            LIMIT @MaxFilas";

        var rows = await _session.Connection.QueryAsync<ProyectoFlujoListItemDto>(
            sql,
            new { TenantId = tenantId, MaxFilas = maxFilas },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<ProyectoDashboardMetricasDto> ObtenerMetricasDashboardAsync(long tenantId, long usuarioId, bool esAdminEmpresa, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            WITH pendiente_actual AS (
                SELECT DISTINCT ON (f.""Id"")
                    f.""Id"" AS ""FlujoAprobacionId"",
                    f.""OportunidadId"",
                    p.""Id"" AS ""PasoId"",
                    p.""DepartamentoId"",
                    p.""RolRequeridoId""
                FROM public.""FlujoAprobacionOportunidad"" f
                INNER JOIN public.""PasoFlujoAprobacion"" p ON p.""FlujoAprobacionOportunidadId"" = f.""Id""
                WHERE f.""TenantId"" = @TenantId
                  AND f.""EstadoFlujo"" = 'EnCurso'
                  AND p.""Estado"" = 'Pendiente'
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                ORDER BY f.""Id"", p.""Orden""
            ),
            pendientes_visibles AS (
                SELECT pa.""OportunidadId""
                FROM pendiente_actual pa
                INNER JOIN public.""Departamento"" d ON d.""Id"" = pa.""DepartamentoId""
                WHERE @EsAdminEmpresa = TRUE
                   OR d.""JefeDepartamentoId"" = @UsuarioId
                   OR EXISTS (
                        SELECT 1
                        FROM public.""UsuarioRol"" ur
                        INNER JOIN public.""Rol"" r ON r.""Id"" = ur.""RolId"" AND r.""TenantId"" = ur.""TenantId""
                        WHERE ur.""TenantId"" = @TenantId
                          AND ur.""UsuarioId"" = @UsuarioId
                          AND COALESCE(ur.""bHabilitado"", 1) = 1
                          AND COALESCE(r.""bHabilitado"", 1) = 1
                          AND COALESCE(r.""bEsAdminTenant"", 0) = 1
                   )
                   OR (
                        pa.""RolRequeridoId"" IS NOT NULL
                        AND EXISTS (
                            SELECT 1
                            FROM public.""UsuarioRol"" ur
                            WHERE ur.""TenantId"" = @TenantId
                              AND ur.""UsuarioId"" = @UsuarioId
                              AND ur.""RolId"" = pa.""RolRequeridoId""
                              AND COALESCE(ur.""bHabilitado"", 1) = 1
                        )
                   )
            )
            SELECT
                COUNT(*)::int AS ""TotalOportunidades"",
                COUNT(*) FILTER (
                    WHERE EXISTS (
                        SELECT 1
                        FROM public.""FlujoAprobacionOportunidad"" f
                        WHERE f.""TenantId"" = op.""TenantId""
                          AND f.""OportunidadId"" = op.""Id""
                          AND f.""EstadoFlujo"" = 'EnCurso'
                          AND COALESCE(f.""bHabilitado"", 1) = 1
                    )
                )::int AS ""EnAprobacion"",
                (SELECT COUNT(*)::int FROM pendientes_visibles) AS ""PendientesAprobacion"",
                COUNT(*) FILTER (
                    WHERE UPPER(REPLACE(COALESCE(eo.""Codigo"", ''), '_', '')) = 'APROBADA'
                       OR EXISTS (
                            SELECT 1
                            FROM public.""FlujoAprobacionOportunidad"" f
                            WHERE f.""TenantId"" = op.""TenantId""
                              AND f.""OportunidadId"" = op.""Id""
                              AND f.""EstadoFlujo"" = 'Aprobado'
                              AND COALESCE(f.""bHabilitado"", 1) = 1
                       )
                )::int AS ""Aprobadas"",
                COUNT(*) FILTER (WHERE UPPER(REPLACE(COALESCE(eo.""Codigo"", ''), '_', '')) = 'BORRADOR')::int AS ""Borradores""
            FROM public.""Oportunidad"" op
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            WHERE op.""TenantId"" = @TenantId
              AND COALESCE(op.""bHabilitado"", 1) = 1";

        return await _session.Connection.QuerySingleAsync<ProyectoDashboardMetricasDto>(
            sql,
            new { TenantId = tenantId, UsuarioId = usuarioId, EsAdminEmpresa = esAdminEmpresa },
            _session.Transaction);
    }

    public async Task<IReadOnlyList<OportunidadPendienteAprobacionDto>> ListarPendientesAprobacionAsync(long tenantId, long usuarioId, bool esAdminEmpresa, int maxFilas, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            WITH pendiente_actual AS (
                SELECT DISTINCT ON (f.""Id"")
                    f.""Id"" AS ""FlujoAprobacionId"",
                    f.""OportunidadId"",
                    f.""FechaInicio"" AS ""FechaInicioFlujo"",
                    p.""Id"" AS ""PasoId"",
                    p.""Orden"",
                    p.""DepartamentoId"",
                    p.""RolRequeridoId""
                FROM public.""FlujoAprobacionOportunidad"" f
                INNER JOIN public.""PasoFlujoAprobacion"" p ON p.""FlujoAprobacionOportunidadId"" = f.""Id""
                WHERE f.""TenantId"" = @TenantId
                  AND f.""EstadoFlujo"" = 'EnCurso'
                  AND p.""Estado"" = 'Pendiente'
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                ORDER BY f.""Id"", p.""Orden""
            )
            SELECT
                ec.""Id"" AS ""ExpedienteComercialId"",
                COALESCE(ec.""Codigo"", '') AS ""CodigoExpediente"",
                op.""Id"" AS ""OportunidadId"",
                COALESCE('EXP-' || ec.""Id"", 'OP-' || op.""Id"") AS ""FlujoId"",
                pa.""FlujoAprobacionId"",
                pa.""PasoId"",
                pa.""Orden"",
                op.""Codigo"",
                op.""Titulo"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS ""Cliente"",
                COALESCE(resp.""NombreCompleto"", 'Sin responsable') AS ""Responsable"",
                d.""Nombre"" AS ""DepartamentoAprobador"",
                r.""Nombre"" AS ""RolRequerido"",
                COALESCE(eo.""Nombre"", 'Sin estado') AS ""EstadoOportunidad"",
                op.""FechaCreacion"",
                pa.""FechaInicioFlujo"",
                op.""PlazoRespuesta"",
                COALESCE(op.""MontoEstimadoCliente"", 0) AS ""MontoEstimado""
            FROM pendiente_actual pa
            INNER JOIN public.""Oportunidad"" op ON op.""Id"" = pa.""OportunidadId""
            LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = op.""ExpedienteComercialId"" AND ec.""TenantId"" = op.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId""
            INNER JOIN public.""Departamento"" d ON d.""Id"" = pa.""DepartamentoId""
            LEFT JOIN public.""Rol"" r ON r.""Id"" = pa.""RolRequeridoId""
            LEFT JOIN public.""Usuario"" resp ON resp.""Id"" = op.""ResponsableId""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            WHERE op.""TenantId"" = @TenantId
              AND COALESCE(op.""bHabilitado"", 1) = 1
              AND (
                   @EsAdminEmpresa = TRUE
                   OR d.""JefeDepartamentoId"" = @UsuarioId
                   OR EXISTS (
                        SELECT 1
                        FROM public.""UsuarioRol"" ur
                        INNER JOIN public.""Rol"" radmin ON radmin.""Id"" = ur.""RolId"" AND radmin.""TenantId"" = ur.""TenantId""
                        WHERE ur.""TenantId"" = @TenantId
                          AND ur.""UsuarioId"" = @UsuarioId
                          AND COALESCE(ur.""bHabilitado"", 1) = 1
                          AND COALESCE(radmin.""bHabilitado"", 1) = 1
                          AND COALESCE(radmin.""bEsAdminTenant"", 0) = 1
                   )
                   OR (
                        pa.""RolRequeridoId"" IS NOT NULL
                        AND EXISTS (
                            SELECT 1
                            FROM public.""UsuarioRol"" ur
                            WHERE ur.""TenantId"" = @TenantId
                              AND ur.""UsuarioId"" = @UsuarioId
                              AND ur.""RolId"" = pa.""RolRequeridoId""
                              AND COALESCE(ur.""bHabilitado"", 1) = 1
                        )
                   )
              )
            ORDER BY pa.""FechaInicioFlujo"", op.""FechaCreacion""
            LIMIT @MaxFilas";

        var rows = await _session.Connection.QueryAsync<OportunidadPendienteAprobacionDto>(
            sql,
            new { TenantId = tenantId, UsuarioId = usuarioId, EsAdminEmpresa = esAdminEmpresa, MaxFilas = maxFilas },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<ProyectoFlujoListItemDto?> ObtenerFlujoAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default)
    {
        var expedienteId = ParseExpedienteId(flujoId);
        if (expedienteId.HasValue)
        {
            return await ObtenerFlujoPorExpedienteAsync(tenantId, expedienteId.Value);
        }

        var cotizacionDirectaId = ParseCotizacionId(flujoId);
        if (cotizacionDirectaId.HasValue && await SoportaClienteEnCotizacionAsync(cancellationToken))
        {
            const string directSql = @"
                SELECT
                    COALESCE('EXP-' || ec.""Id"", 'COT-' || c.""Id"") AS FlujoId,
                    'Directa' AS TipoRaiz,
                    ec.""Id"" AS ExpedienteComercialId,
                    COALESCE(ec.""Codigo"", '') AS CodigoExpediente,
                    COALESCE(ec.""Estado"", '') AS EstadoExpediente,
                    NULL::bigint AS OportunidadId,
                    NULL::bigint AS FlujoAprobacionId,
                    c.""Id"" AS CotizacionId,
                    pry.""Id"" AS ProyectoId,
                    COALESCE(ec.""Codigo"", pry.""Codigo"", c.""Codigo"") AS Codigo,
                    COALESCE(ec.""Titulo"", pry.""Nombre"", c.""Titulo"") AS Titulo,
                    COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                    'Directa' AS Origen,
                    CASE
                        WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                        WHEN c.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                        WHEN c.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                        ELSE 'Cotizacion'
                    END AS FaseActual,
                    c.""FechaCreacion"" AS FechaInicio,
                    COALESCE(pry.""MontoAdjudicado"", c.""TotalConIVA"", 0) AS Monto,
                    'No aplica' AS EstadoOportunidad,
                    NULL::text AS EstadoFlujoAprobacion,
                    c.""Estado"" AS EstadoCotizacion,
                    ep.""Nombre"" AS EstadoProyecto
                FROM public.""Cotizacion"" c
                LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = c.""ExpedienteComercialId"" AND ec.""TenantId"" = c.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
                INNER JOIN public.""Cliente"" cli ON cli.""Id"" = c.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
                LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
                LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
                WHERE c.""TenantId"" = @TenantId
                  AND c.""Id"" = @CotizacionId
                  AND c.""OrigenCotizacion"" = 'Directa'
                  AND c.""OportunidadId"" IS NULL
                  AND COALESCE(c.""bHabilitado"", 1) = 1";

            return await _session.Connection.QueryFirstOrDefaultAsync<ProyectoFlujoListItemDto>(
                directSql,
                new { TenantId = tenantId, CotizacionId = cotizacionDirectaId.Value },
                _session.Transaction);
        }

        var id = ParseOportunidadId(flujoId);
        if (!id.HasValue)
        {
            return null;
        }

        const string sql = @"
            WITH cot_opp AS (
                SELECT DISTINCT ON (c.""OportunidadId"") c.*
                FROM public.""Cotizacion"" c
                WHERE c.""TenantId"" = @TenantId
                  AND c.""OrigenCotizacion"" = 'Oportunidad'
                  AND c.""OportunidadId"" = @OportunidadId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                ORDER BY c.""OportunidadId"", c.""Version"" DESC, c.""FechaCreacion"" DESC
            )
            SELECT
                COALESCE('EXP-' || ec.""Id"", 'OP-' || op.""Id"") AS FlujoId,
                'Oportunidad' AS TipoRaiz,
                ec.""Id"" AS ExpedienteComercialId,
                COALESCE(ec.""Codigo"", '') AS CodigoExpediente,
                COALESCE(ec.""Estado"", '') AS EstadoExpediente,
                op.""Id"" AS OportunidadId,
                fa.""Id"" AS FlujoAprobacionId,
                cot.""Id"" AS CotizacionId,
                pry.""Id"" AS ProyectoId,
                COALESCE(ec.""Codigo"", pry.""Codigo"", cot.""Codigo"", op.""Codigo"") AS Codigo,
                COALESCE(ec.""Titulo"", pry.""Nombre"", cot.""Titulo"", op.""Titulo"") AS Titulo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                'Oportunidad' AS Origen,
                CASE
                    WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                    WHEN cot.""Id"" IS NOT NULL THEN 'Cotizacion'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'EnCurso' THEN 'Aprobacion oportunidad'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'Aprobado' THEN 'Cotizacion'
                    ELSE 'Oportunidad'
                END AS FaseActual,
                op.""FechaCreacion"" AS FechaInicio,
                COALESCE(pry.""MontoAdjudicado"", cot.""TotalConIVA"", op.""MontoEstimadoCliente"", 0) AS Monto,
                eo.""Nombre"" AS EstadoOportunidad,
                fa.""EstadoFlujo"" AS EstadoFlujoAprobacion,
                cot.""Estado"" AS EstadoCotizacion,
                ep.""Nombre"" AS EstadoProyecto
            FROM public.""Oportunidad"" op
            LEFT JOIN public.""ExpedienteComercial"" ec ON ec.""Id"" = op.""ExpedienteComercialId"" AND ec.""TenantId"" = op.""TenantId"" AND COALESCE(ec.""bHabilitado"", 1) = 1
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            LEFT JOIN LATERAL (
                SELECT f.*
                FROM public.""FlujoAprobacionOportunidad"" f
                WHERE f.""TenantId"" = op.""TenantId""
                  AND f.""OportunidadId"" = op.""Id""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                ORDER BY f.""FechaCreacion"" DESC
                LIMIT 1
            ) fa ON TRUE
            LEFT JOIN cot_opp cot ON cot.""OportunidadId"" = op.""Id""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = cot.""Id"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
            WHERE op.""TenantId"" = @TenantId
              AND op.""Id"" = @OportunidadId
              AND COALESCE(op.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<ProyectoFlujoListItemDto>(
            sql,
            new { TenantId = tenantId, OportunidadId = id.Value },
            _session.Transaction);
    }

    private async Task<ProyectoFlujoListItemDto?> ObtenerFlujoPorExpedienteAsync(long tenantId, long expedienteId)
    {
        const string sql = @"
            WITH op_exp AS (
                SELECT DISTINCT ON (op.""ExpedienteComercialId"") op.*
                FROM public.""Oportunidad"" op
                WHERE op.""TenantId"" = @TenantId
                  AND op.""ExpedienteComercialId"" = @ExpedienteId
                  AND COALESCE(op.""bHabilitado"", 1) = 1
                ORDER BY op.""ExpedienteComercialId"", op.""FechaCreacion"" DESC, op.""Id"" DESC
            ),
            cot_exp AS (
                SELECT DISTINCT ON (c.""ExpedienteComercialId"") c.*
                FROM public.""Cotizacion"" c
                WHERE c.""TenantId"" = @TenantId
                  AND c.""ExpedienteComercialId"" = @ExpedienteId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                ORDER BY c.""ExpedienteComercialId"", c.""Version"" DESC, c.""FechaCreacion"" DESC
            )
            SELECT
                ('EXP-' || ec.""Id"") AS FlujoId,
                CASE WHEN op.""Id"" IS NULL THEN 'Directa' ELSE 'Oportunidad' END AS TipoRaiz,
                ec.""Id"" AS ExpedienteComercialId,
                ec.""Codigo"" AS CodigoExpediente,
                ec.""Estado"" AS EstadoExpediente,
                op.""Id"" AS OportunidadId,
                fa.""Id"" AS FlujoAprobacionId,
                cot.""Id"" AS CotizacionId,
                pry.""Id"" AS ProyectoId,
                ec.""Codigo"" AS Codigo,
                ec.""Titulo"" AS Titulo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"", 'Cliente sin nombre') AS Cliente,
                CASE WHEN op.""Id"" IS NULL THEN 'Directa' ELSE 'Oportunidad' END AS Origen,
                CASE
                    WHEN COALESCE(fac.""CantidadFacturas"", 0) > 0 THEN 'Cobranza'
                    WHEN pry.""Id"" IS NOT NULL THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Adjudicada' THEN 'Planificacion / OT'
                    WHEN cot.""Id"" IS NOT NULL AND cot.""Estado"" = 'Enviada' THEN 'Aceptacion cliente'
                    WHEN cot.""Id"" IS NOT NULL THEN 'Cotizacion'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'EnCurso' THEN 'Aprobacion oportunidad'
                    WHEN fa.""Id"" IS NOT NULL AND fa.""EstadoFlujo"" = 'Aprobado' THEN 'Cotizacion'
                    WHEN op.""Id"" IS NOT NULL THEN 'Oportunidad'
                    ELSE 'Expediente'
                END AS FaseActual,
                ec.""FechaCreacion"" AS FechaInicio,
                COALESCE(pry.""MontoAdjudicado"", cot.""TotalConIVA"", op.""MontoEstimadoCliente"", 0) AS Monto,
                COALESCE(eo.""Nombre"", CASE WHEN op.""Id"" IS NULL THEN 'No aplica' ELSE 'Sin estado' END) AS EstadoOportunidad,
                fa.""EstadoFlujo"" AS EstadoFlujoAprobacion,
                cot.""Estado"" AS EstadoCotizacion,
                ep.""Nombre"" AS EstadoProyecto
            FROM public.""ExpedienteComercial"" ec
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = ec.""ClienteId"" AND cli.""TenantId"" = ec.""TenantId""
            LEFT JOIN op_exp op ON op.""ExpedienteComercialId"" = ec.""Id""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            LEFT JOIN LATERAL (
                SELECT f.*
                FROM public.""FlujoAprobacionOportunidad"" f
                WHERE f.""TenantId"" = ec.""TenantId""
                  AND op.""Id"" IS NOT NULL
                  AND f.""OportunidadId"" = op.""Id""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                ORDER BY f.""FechaCreacion"" DESC
                LIMIT 1
            ) fa ON TRUE
            LEFT JOIN cot_exp cot ON cot.""ExpedienteComercialId"" = ec.""Id""
            LEFT JOIN public.""Proyecto"" pry ON pry.""TenantId"" = ec.""TenantId"" AND (
                pry.""ExpedienteComercialId"" = ec.""Id""
                OR (cot.""Id"" IS NOT NULL AND pry.""CotizacionId"" = cot.""Id"")
            ) AND COALESCE(pry.""bHabilitado"", 1) = 1
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = pry.""EstadoProyectoId""
            LEFT JOIN LATERAL (
                SELECT COUNT(*)::int AS ""CantidadFacturas""
                FROM public.""FacturaCliente"" f
                WHERE f.""TenantId"" = ec.""TenantId""
                  AND COALESCE(f.""bHabilitado"", 1) = 1
                  AND (
                      f.""ExpedienteComercialId"" = ec.""Id""
                      OR (pry.""Id"" IS NOT NULL AND f.""ProyectoId"" = pry.""Id"")
                  )
            ) fac ON TRUE
            WHERE ec.""TenantId"" = @TenantId
              AND ec.""Id"" = @ExpedienteId
              AND COALESCE(ec.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<ProyectoFlujoListItemDto>(
            sql,
            new { TenantId = tenantId, ExpedienteId = expedienteId },
            _session.Transaction);
    }

    public async Task<IReadOnlyList<ProyectoFaseResumenDto>> ObtenerFasesAsync(long tenantId, string flujoId, CancellationToken cancellationToken = default)
    {
        var flujo = await ObtenerFlujoAsync(tenantId, flujoId, cancellationToken);
        if (flujo is null)
        {
            return Array.Empty<ProyectoFaseResumenDto>();
        }

        var tieneCotizacion = flujo.CotizacionId.HasValue;
        var tieneProyecto = flujo.ProyectoId.HasValue;
        var cotAdjudicada = string.Equals(flujo.EstadoCotizacion, "Adjudicada", StringComparison.OrdinalIgnoreCase);
        var cotEnviada = string.Equals(flujo.EstadoCotizacion, "Enviada", StringComparison.OrdinalIgnoreCase);
        var flujoAprobado = string.Equals(flujo.EstadoFlujoAprobacion, "Aprobado", StringComparison.OrdinalIgnoreCase);
        var flujoEnCurso = string.Equals(flujo.EstadoFlujoAprobacion, "EnCurso", StringComparison.OrdinalIgnoreCase);
        var resumenExpediente = string.IsNullOrWhiteSpace(flujo.CodigoExpediente) ? flujo.Codigo : flujo.CodigoExpediente;

        if (string.Equals(flujo.TipoRaiz, "Directa", StringComparison.OrdinalIgnoreCase))
        {
            return new[]
            {
                new ProyectoFaseResumenDto
                {
                    Tipo = "Expediente",
                    Nombre = "1. Expediente",
                    EstadoVisual = "curso",
                    Resumen = $"{resumenExpediente} - {flujo.EstadoExpediente}",
                    PuedeAbrir = true
                },
                new ProyectoFaseResumenDto
                {
                    Tipo = "Oportunidad",
                    Nombre = "2. Oportunidad",
                    EstadoVisual = "no_aplica",
                    Resumen = "Cotizacion directa",
                    PuedeAbrir = false
                },
                new ProyectoFaseResumenDto
                {
                    Tipo = "Aprobacion",
                    Nombre = "3. Aprobacion oportunidad",
                    EstadoVisual = "no_aplica",
                    Resumen = "No aplica",
                    PuedeAbrir = false
                },
                new ProyectoFaseResumenDto
                {
                    Tipo = "Cotizacion",
                    Nombre = "4. Cotizacion",
                    EstadoVisual = cotAdjudicada ? "completada" : "curso",
                    Resumen = flujo.EstadoCotizacion ?? "Borrador",
                    PuedeAbrir = true
                },
                new ProyectoFaseResumenDto
                {
                    Tipo = "Planificacion",
                    Nombre = "5. Proyecto / OT",
                    EstadoVisual = tieneProyecto ? "curso" : cotAdjudicada ? "curso" : "pendiente",
                    Resumen = tieneProyecto ? flujo.EstadoProyecto ?? "Proyecto creado" : cotAdjudicada ? "Proyecto pendiente de crear" : "Requiere adjudicacion",
                    PuedeAbrir = cotAdjudicada || tieneProyecto
                },
                new ProyectoFaseResumenDto
                {
                    Tipo = "Cobranza",
                    Nombre = "6. Cobranza",
                    EstadoVisual = tieneProyecto ? "curso" : "pendiente",
                    Resumen = tieneProyecto ? "Facturas y pagos del expediente" : "Disponible al crear proyecto",
                    PuedeAbrir = tieneProyecto
                }
            };
        }

        return new[]
        {
            new ProyectoFaseResumenDto
            {
                Tipo = "Expediente",
                Nombre = "1. Expediente",
                EstadoVisual = "curso",
                Resumen = $"{resumenExpediente} - {flujo.EstadoExpediente}",
                PuedeAbrir = true
            },
            new ProyectoFaseResumenDto
            {
                Tipo = "Oportunidad",
                Nombre = "2. Oportunidad",
                EstadoVisual = flujoEnCurso || flujoAprobado || tieneCotizacion ? "completada" : "curso",
                Resumen = $"{flujo.Codigo} - {flujo.EstadoOportunidad}",
                PuedeAbrir = true
            },
            new ProyectoFaseResumenDto
            {
                Tipo = "Aprobacion",
                Nombre = "3. Aprobacion oportunidad",
                EstadoVisual = flujoAprobado ? "completada" : flujoEnCurso ? "curso" : "pendiente",
                Resumen = flujo.EstadoFlujoAprobacion ?? "Pendiente de enviar a aprobacion",
                PuedeAbrir = true
            },
            new ProyectoFaseResumenDto
            {
                Tipo = "Cotizacion",
                Nombre = "4. Cotizacion",
                EstadoVisual = cotAdjudicada ? "completada" : tieneCotizacion ? "curso" : flujoAprobado ? "curso" : "pendiente",
                Resumen = tieneCotizacion ? $"{flujo.EstadoCotizacion}" : "Pendiente de generar",
                PuedeAbrir = true
            },
            new ProyectoFaseResumenDto
            {
                Tipo = "Planificacion",
                Nombre = "5. Proyecto / OT",
                EstadoVisual = tieneProyecto ? "curso" : cotAdjudicada ? "curso" : "pendiente",
                Resumen = tieneProyecto ? flujo.EstadoProyecto ?? "Proyecto creado" : cotAdjudicada ? "Proyecto pendiente de crear" : "Requiere adjudicacion",
                PuedeAbrir = cotAdjudicada || tieneProyecto
            },
            new ProyectoFaseResumenDto
            {
                Tipo = "Cobranza",
                Nombre = "6. Cobranza",
                EstadoVisual = tieneProyecto ? "curso" : "pendiente",
                Resumen = tieneProyecto ? "Facturas y pagos del expediente" : "Disponible al crear proyecto",
                PuedeAbrir = tieneProyecto
            }
        };
    }

    public async Task<object?> ObtenerDetalleFaseAsync(long tenantId, string flujoId, string tipo, CancellationToken cancellationToken = default)
    {
        var expedienteId = ParseExpedienteId(flujoId);
        if (expedienteId.HasValue)
        {
            var flujo = await ObtenerFlujoAsync(tenantId, flujoId, cancellationToken);
            if (flujo is null)
            {
                return null;
            }

            return tipo switch
            {
                "Expediente" => await ObtenerDetalleExpedienteAsync(tenantId, expedienteId.Value),
                "Oportunidad" when flujo.OportunidadId.HasValue => await ObtenerDetalleOportunidadAsync(tenantId, flujo.OportunidadId.Value),
                "Aprobacion" when flujo.OportunidadId.HasValue => await ObtenerDetalleAprobacionAsync(tenantId, flujo.OportunidadId.Value),
                "Cotizacion" when flujo.OportunidadId.HasValue => await ObtenerDetalleCotizacionAsync(tenantId, flujo.OportunidadId.Value),
                "Cotizacion" when flujo.CotizacionId.HasValue => await ObtenerDetalleCotizacionPorIdAsync(tenantId, flujo.CotizacionId.Value),
                "Planificacion" when flujo.OportunidadId.HasValue => await ObtenerDetalleProyectoAsync(tenantId, flujo.OportunidadId.Value),
                "Planificacion" when flujo.CotizacionId.HasValue => await ObtenerDetalleProyectoPorCotizacionAsync(tenantId, flujo.CotizacionId.Value),
                "Cobranza" => await ObtenerDetalleCobranzaExpedienteAsync(tenantId, expedienteId.Value),
                _ => null
            };
        }

        var cotizacionDirectaId = ParseCotizacionId(flujoId);
        if (cotizacionDirectaId.HasValue)
        {
            if (!await SoportaClienteEnCotizacionAsync(cancellationToken))
            {
                return null;
            }

            return tipo switch
            {
                "Cotizacion" => await ObtenerDetalleCotizacionDirectaAsync(tenantId, cotizacionDirectaId.Value),
                "Aceptacion" => await ObtenerDetalleCotizacionDirectaAsync(tenantId, cotizacionDirectaId.Value),
                "Planificacion" => await ObtenerDetalleProyectoPorCotizacionAsync(tenantId, cotizacionDirectaId.Value),
                _ => null
            };
        }

        var oportunidadId = ParseOportunidadId(flujoId);
        if (!oportunidadId.HasValue)
        {
            return null;
        }

        return tipo switch
        {
            "Oportunidad" => await ObtenerDetalleOportunidadAsync(tenantId, oportunidadId.Value),
            "Aprobacion" => await ObtenerDetalleAprobacionAsync(tenantId, oportunidadId.Value),
            "Cotizacion" => await ObtenerDetalleCotizacionAsync(tenantId, oportunidadId.Value),
            "Aceptacion" => await ObtenerDetalleCotizacionAsync(tenantId, oportunidadId.Value),
            "Planificacion" => await ObtenerDetalleProyectoAsync(tenantId, oportunidadId.Value),
            _ => null
        };
    }

    public async Task<IReadOnlyList<ClienteSelectorProyectoDto>> ListarClientesAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS Id,
                COALESCE(NULLIF(TRIM(c.""NombreFantasia""), ''), c.""RazonSocial"") AS Nombre
            FROM public.""Cliente"" c
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(NULLIF(TRIM(c.""NombreFantasia""), ''), c.""RazonSocial"")";

        var rows = await _session.Connection.QueryAsync<ClienteSelectorProyectoDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OportunidadOrigenProyectoDto>> ListarOrigenesAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT o.""Id"" AS Id, o.""Nombre"" AS Nombre
            FROM public.""OrigenOportunidad"" o
            WHERE o.""TenantId"" = @TenantId
              AND COALESCE(o.""bHabilitado"", 1) = 1
            ORDER BY o.""Nombre""";

        var rows = await _session.Connection.QueryAsync<OportunidadOrigenProyectoDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS Id,
                d.""Nombre"" AS Nombre,
                d.""Codigo"" AS Codigo,
                jefe.""NombreCompleto"" AS JefeDepartamento
            FROM public.""Departamento"" d
            LEFT JOIN public.""Usuario"" jefe ON jefe.""Id"" = d.""JefeDepartamentoId""
            WHERE d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1
            ORDER BY d.""Nombre""";

        var rows = await _session.Connection.QueryAsync<DepartamentoSelectorDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }


    public async Task<IReadOnlyList<UsuarioSelectorProyectoDto>> ListarUsuariosAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                u.""Id"",
                u.""NombreCompleto""
            FROM public.""Usuario"" u
            WHERE u.""TenantId"" = @TenantId
              AND COALESCE(u.""bHabilitado"", 1) = 1
              AND u.""EstadoUsuario"" = 'Activo'
            ORDER BY u.""NombreCompleto""";

        var rows = await _session.Connection.QueryAsync<UsuarioSelectorProyectoDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }
    public async Task<long> CrearExpedienteComercialAsync(ExpedienteComercialCrearRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            WITH lock_scope AS (
                SELECT pg_advisory_xact_lock(hashtext(@TenantId::text || ':' || @Anio::text))
            ),
            siguiente AS (
                SELECT COALESCE(MAX(e.""Correlativo""), 0) + 1 AS ""Correlativo""
                FROM lock_scope
                LEFT JOIN public.""ExpedienteComercial"" e
                    ON e.""TenantId"" = @TenantId
                   AND e.""Anio"" = @Anio
                   AND COALESCE(e.""bHabilitado"", 1) = 1
            )
            INSERT INTO public.""ExpedienteComercial"" (
                ""TenantId"", ""Codigo"", ""Anio"", ""Correlativo"", ""Titulo"", ""Descripcion"",
                ""ClienteId"", ""ResponsableId"", ""Estado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                @TenantId,
                'EXP-' || @Anio::text || '-' || LPAD(s.""Correlativo""::text, 6, '0'),
                @Anio,
                s.""Correlativo"",
                @Titulo,
                @Descripcion,
                @ClienteId,
                @ResponsableId,
                'Abierto',
                1,
                @UsuarioAccion
            FROM siguiente s
            RETURNING ""Id""";

        var anio = DateTime.Now.Year;
        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                row.TenantId,
                Anio = anio,
                row.ClienteId,
                row.ResponsableId,
                Titulo = row.Titulo.Trim(),
                Descripcion = TrimOrNull(row.Descripcion),
                row.UsuarioAccion
            },
            _session.Transaction);
    }

    public Task<bool> ExisteExpedienteComercialAsync(long tenantId, long expedienteComercialId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""ExpedienteComercial"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, expedienteComercialId);

    public async Task<long?> ObtenerEstadoOportunidadIdPorCodigoAsync(long tenantId, string codigo, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT e.""Id""
            FROM public.""EstadoOportunidad"" e
            WHERE e.""TenantId"" = @TenantId
              AND COALESCE(e.""bHabilitado"", 1) = 1
              AND UPPER(REPLACE(e.""Codigo"", '_', '')) = @Codigo
            ORDER BY e.""Orden"", e.""Id""
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<long?>(
            sql,
            new { TenantId = tenantId, Codigo = codigo.ToUpperInvariant().Replace("_", string.Empty) },
            _session.Transaction);
    }

    public async Task<long> InsertarOportunidadAsync(ProyectoIniciarOportunidadParametros p, long estadoOportunidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Oportunidad"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""Titulo"", ""Descripcion"", ""ClienteId"", ""TelefonoContacto"",
                ""CodigoReferencia"", ""OrigenOportunidadId"", ""OrigenDetalle"", ""DepartamentoId"", ""ResponsableId"",
                ""MontoEstimadoCliente"", ""CostoEstimadoInterno"", ""MargenEstimado"", ""MargenPorcentaje"",
                ""Moneda"", ""PlazoRespuesta"", ""PlazoEjecucionDiasHabiles"", ""FechaEstimadaInicio"",
                ""FechaEstimadaEntrega"", ""EstadoOportunidadId"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @ExpedienteComercialId, @Codigo, @Titulo, @Descripcion, @ClienteId, @TelefonoContacto,
                @CodigoReferencia, @OrigenOportunidadId, @OrigenDetalle, @DepartamentoId, @ResponsableId,
                @MontoEstimadoCliente, @CostoEstimadoInterno, @MargenEstimado, @MargenPorcentaje,
                'CLP', @PlazoRespuesta, @PlazoEjecucionDiasHabiles, @FechaEstimadaInicio,
                @FechaEstimadaEntrega, @EstadoOportunidadId, 1, @UsuarioAccion
            )
            RETURNING ""Id""";

        var margen = p.MontoEstimadoCliente.HasValue && p.CostoEstimadoInterno.HasValue
            ? p.MontoEstimadoCliente.Value - p.CostoEstimadoInterno.Value
            : (decimal?)null;
        var margenPct = margen.HasValue && p.MontoEstimadoCliente.GetValueOrDefault() != 0
            ? decimal.Round((margen.Value / p.MontoEstimadoCliente!.Value) * 100m, 4, MidpointRounding.AwayFromZero)
            : (decimal?)null;

        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                p.TenantId,
                p.ExpedienteComercialId,
                Codigo = "TMP-" + Guid.NewGuid().ToString("N")[..16],
                Titulo = p.Titulo.Trim(),
                Descripcion = CombinarDescripcion(p.Descripcion, p.ContactoNombre),
                p.ClienteId,
                TelefonoContacto = TrimOrNull(p.TelefonoContacto),
                CodigoReferencia = TrimOrNull(p.CodigoReferencia),
                p.OrigenOportunidadId,
                OrigenDetalle = TrimOrNull(p.OrigenDetalle),
                p.DepartamentoId,
                ResponsableId = p.UsuarioAccion,
                p.MontoEstimadoCliente,
                p.CostoEstimadoInterno,
                MargenEstimado = margen.HasValue ? decimal.Round(margen.Value, 2, MidpointRounding.AwayFromZero) : (decimal?)null,
                MargenPorcentaje = margenPct,
                PlazoRespuesta = p.PlazoRespuesta,
                p.PlazoEjecucionDiasHabiles,
                FechaEstimadaInicio = p.FechaEstimadaInicio,
                FechaEstimadaEntrega = p.FechaEstimadaEntrega,
                EstadoOportunidadId = estadoOportunidadId,
                p.UsuarioAccion
            },
            _session.Transaction);
    }

    public Task ActualizarCodigoOportunidadAsync(long tenantId, long oportunidadId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Oportunidad""
            SET ""Codigo"" = @Codigo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId AND ""Id"" = @OportunidadId";

        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId, Codigo = codigo, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public Task<bool> ExisteClienteAsync(long tenantId, long clienteId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""Cliente"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, clienteId);

    public Task<bool> ExisteOrigenAsync(long tenantId, long origenId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""OrigenOportunidad"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, origenId);

    public Task<bool> ExisteOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""Oportunidad"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, oportunidadId);

    public Task<bool> SoportaClienteEnCotizacionAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM information_schema.columns
                WHERE table_schema = 'public'
                  AND table_name = 'Cotizacion'
                  AND column_name = 'ClienteId'
            )";

        return _session.Connection.QuerySingleAsync<bool>(sql, transaction: _session.Transaction);
    }

    public async Task<bool> ExisteFlujoAprobacionActivoAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""FlujoAprobacionOportunidad""
                WHERE ""TenantId"" = @TenantId
                  AND ""OportunidadId"" = @OportunidadId
                  AND ""EstadoFlujo"" = 'EnCurso'
                  AND COALESCE(""bHabilitado"", 1) = 1
            )";

        return await _session.Connection.QuerySingleAsync<bool>(sql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction);
    }

    public async Task<IReadOnlyList<ProyectoEtapaAprobacionRow>> ListarEtapasAprobacionAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                e.""Orden"" AS Orden,
                e.""DepartamentoId"" AS DepartamentoId,
                e.""RolRequeridoId"" AS RolRequeridoId,
                COALESCE(e.""bEsObligatoria"", 1)::int = 1 AS bEsObligatoria
            FROM public.""EtapaAprobacionPlantilla"" e
            WHERE e.""TenantId"" = @TenantId
              AND COALESCE(e.""bHabilitado"", 1) = 1
            ORDER BY e.""Orden""";

        var rows = await _session.Connection.QueryAsync<ProyectoEtapaAprobacionRow>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<long?> ObtenerDepartamentoOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT op.""DepartamentoId""
            FROM public.""Oportunidad"" op
            WHERE op.""TenantId"" = @TenantId
              AND op.""Id"" = @OportunidadId
              AND COALESCE(op.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<long?>(
            sql,
            new { TenantId = tenantId, OportunidadId = oportunidadId },
            _session.Transaction);
    }

    public async Task<long> CrearFlujoAprobacionAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""FlujoAprobacionOportunidad"" (
                ""TenantId"", ""OportunidadId"", ""EstadoFlujo"", ""EtapaActualOrden"",
                ""IniciadoPor"", ""FechaInicio"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (@TenantId, @OportunidadId, 'EnCurso', 1, @UsuarioAccion, NOW(), 1, @UsuarioAccion)
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new { TenantId = tenantId, OportunidadId = oportunidadId, UsuarioAccion = usuarioAccion },
            _session.Transaction);
    }

    public async Task InsertarPasosAprobacionAsync(long tenantId, long flujoId, IReadOnlyList<ProyectoEtapaAprobacionRow> etapas, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""PasoFlujoAprobacion"" (
                ""TenantId"", ""FlujoAprobacionOportunidadId"", ""Orden"", ""DepartamentoId"",
                ""RolRequeridoId"", ""Estado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (@TenantId, @FlujoId, @Orden, @DepartamentoId, @RolRequeridoId, @Estado, 1, @UsuarioAccion)";

        var rows = etapas.Select(e => new
        {
            TenantId = tenantId,
            FlujoId = flujoId,
            e.Orden,
            e.DepartamentoId,
            e.RolRequeridoId,
            Estado = e.bEsObligatoria ? "Pendiente" : "Saltado",
            UsuarioAccion = usuarioAccion
        });

        await _session.Connection.ExecuteAsync(sql, rows, _session.Transaction);
    }

    public Task ActualizarEstadoOportunidadAsync(long tenantId, long oportunidadId, long estadoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Oportunidad""
            SET ""EstadoOportunidadId"" = @EstadoId,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @OportunidadId
              AND COALESCE(""bHabilitado"", 1) = 1";

        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId, EstadoId = estadoId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public async Task<ProyectoPasoAprobacionRow?> ObtenerPasoPendienteActualAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"" AS PasoId,
                f.""Id"" AS FlujoId,
                p.""Orden"" AS Orden
            FROM public.""FlujoAprobacionOportunidad"" f
            INNER JOIN public.""PasoFlujoAprobacion"" p ON p.""FlujoAprobacionOportunidadId"" = f.""Id""
            WHERE f.""TenantId"" = @TenantId
              AND f.""OportunidadId"" = @OportunidadId
              AND f.""EstadoFlujo"" = 'EnCurso'
              AND p.""Estado"" = 'Pendiente'
              AND COALESCE(f.""bHabilitado"", 1) = 1
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY p.""Orden""
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<ProyectoPasoAprobacionRow>(
            sql,
            new { TenantId = tenantId, OportunidadId = oportunidadId },
            _session.Transaction);
    }

    public async Task<bool> UsuarioPuedeAprobarPasoAsync(long tenantId, long pasoId, long usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""PasoFlujoAprobacion"" p
                INNER JOIN public.""Departamento"" d ON d.""Id"" = p.""DepartamentoId""
                WHERE p.""TenantId"" = @TenantId
                  AND p.""Id"" = @PasoId
                  AND p.""Estado"" = 'Pendiente'
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                  AND (
                    @EsAdministrador = TRUE
                    OR
                    d.""JefeDepartamentoId"" = @UsuarioId
                    OR EXISTS (
                        SELECT 1
                        FROM public.""UsuarioRol"" ur
                        INNER JOIN public.""Rol"" r ON r.""Id"" = ur.""RolId"" AND r.""TenantId"" = ur.""TenantId""
                        WHERE ur.""TenantId"" = @TenantId
                          AND ur.""UsuarioId"" = @UsuarioId
                          AND COALESCE(ur.""bHabilitado"", 1) = 1
                          AND COALESCE(r.""bHabilitado"", 1) = 1
                          AND COALESCE(r.""bEsAdminTenant"", 0) = 1
                    )
                    OR (
                        p.""RolRequeridoId"" IS NOT NULL
                        AND EXISTS (
                            SELECT 1
                            FROM public.""UsuarioRol"" ur
                            WHERE ur.""TenantId"" = @TenantId
                              AND ur.""UsuarioId"" = @UsuarioId
                              AND ur.""RolId"" = p.""RolRequeridoId""
                              AND COALESCE(ur.""bHabilitado"", 1) = 1
                        )
                    )
                  )
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, PasoId = pasoId, UsuarioId = usuarioId, EsAdministrador = esAdministrador },
            _session.Transaction);
    }

    public Task AprobarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) =>
        ActualizarPasoAsync(tenantId, pasoId, usuarioAccion, comentario, "Aprobado");

    public Task RechazarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default) =>
        ActualizarPasoAsync(tenantId, pasoId, usuarioAccion, comentario, "Rechazado");

    public async Task<bool> TienePasosPendientesAsync(long tenantId, long flujoId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""PasoFlujoAprobacion""
                WHERE ""TenantId"" = @TenantId
                  AND ""FlujoAprobacionOportunidadId"" = @FlujoId
                  AND ""Estado"" = 'Pendiente'
                  AND COALESCE(""bHabilitado"", 1) = 1
            )";

        return await _session.Connection.QuerySingleAsync<bool>(sql, new { TenantId = tenantId, FlujoId = flujoId }, _session.Transaction);
    }

    public Task CerrarFlujoAprobacionAsync(long tenantId, long flujoId, string estadoFlujo, string? comentario, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""FlujoAprobacionOportunidad""
            SET ""EstadoFlujo"" = @EstadoFlujo,
                ""FechaCierre"" = NOW(),
                ""ResultadoComentario"" = @Comentario,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @FlujoId
              AND COALESCE(""bHabilitado"", 1) = 1";

        return _session.Connection.ExecuteAsync(
            sql,
            new { TenantId = tenantId, FlujoId = flujoId, EstadoFlujo = estadoFlujo, Comentario = TrimOrNull(comentario), UsuarioAccion = usuarioAccion },
            _session.Transaction);
    }

    public async Task<long?> ObtenerCotizacionPorOportunidadAsync(long tenantId, long oportunidadId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT c.""Id""
            FROM public.""Cotizacion"" c
            WHERE c.""TenantId"" = @TenantId
              AND c.""OportunidadId"" = @OportunidadId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""Version"" DESC, c.""FechaCreacion"" DESC
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<long?>(
            sql,
            new { TenantId = tenantId, OportunidadId = oportunidadId },
            _session.Transaction);
    }

    public async Task<long> CrearCotizacionDesdeOportunidadAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var sql = await SoportaClienteEnCotizacionAsync(cancellationToken)
            ? @"
            INSERT INTO public.""Cotizacion"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""OrigenCotizacion"", ""OportunidadId"", ""ClienteId"", ""ContactoClienteId"", ""Version"",
                ""bEsBaseline"", ""Titulo"", ""Descripcion"", ""FechaEmision"", ""ValidezDias"",
                ""FechaVencimiento"", ""PlazoEjecucionDiasHabiles"", ""FechaEstimadaInicio"",
                ""FechaEstimadaEntrega"", ""Moneda"", ""SubtotalLineas"", ""SubtotalFinal"",
                ""bEsExentoIVA"", ""TasaIVA"", ""MontoIVA"", ""TotalConIVA"",
                ""Estado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                op.""TenantId"", op.""ExpedienteComercialId"", @Codigo, 'Oportunidad', op.""Id"", op.""ClienteId"", op.""ContactoClienteId"", 1,
                1, op.""Titulo"", op.""Descripcion"", CURRENT_DATE, 15,
                CURRENT_DATE + 15, op.""PlazoEjecucionDiasHabiles"", op.""FechaEstimadaInicio"",
                op.""FechaEstimadaEntrega"", op.""Moneda"", 0, 0,
                0, 19, 0, 0,
                'Borrador', 1, @UsuarioAccion
            FROM public.""Oportunidad"" op
            WHERE op.""TenantId"" = @TenantId
              AND op.""Id"" = @OportunidadId
              AND COALESCE(op.""bHabilitado"", 1) = 1
            RETURNING ""Id"""
            : @"
            INSERT INTO public.""Cotizacion"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""OrigenCotizacion"", ""OportunidadId"", ""Version"",
                ""bEsBaseline"", ""Titulo"", ""Descripcion"", ""FechaEmision"", ""ValidezDias"",
                ""FechaVencimiento"", ""PlazoEjecucionDiasHabiles"", ""FechaEstimadaInicio"",
                ""FechaEstimadaEntrega"", ""Moneda"", ""SubtotalLineas"", ""SubtotalFinal"",
                ""bEsExentoIVA"", ""TasaIVA"", ""MontoIVA"", ""TotalConIVA"",
                ""Estado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                op.""TenantId"", op.""ExpedienteComercialId"", @Codigo, 'Oportunidad', op.""Id"", 1,
                1, op.""Titulo"", op.""Descripcion"", CURRENT_DATE, 15,
                CURRENT_DATE + 15, op.""PlazoEjecucionDiasHabiles"", op.""FechaEstimadaInicio"",
                op.""FechaEstimadaEntrega"", op.""Moneda"", 0, 0,
                0, 19, 0, 0,
                'Borrador', 1, @UsuarioAccion
            FROM public.""Oportunidad"" op
            WHERE op.""TenantId"" = @TenantId
              AND op.""Id"" = @OportunidadId
              AND COALESCE(op.""bHabilitado"", 1) = 1
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                TenantId = tenantId,
                OportunidadId = oportunidadId,
                Codigo = "TMP-" + Guid.NewGuid().ToString("N")[..16],
                UsuarioAccion = usuarioAccion
            },
            _session.Transaction);
    }

    public async Task<long> CrearCotizacionDirectaAsync(ProyectoIniciarCotizacionDirectaParametros p, decimal subtotal, decimal montoIva, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Cotizacion"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""OrigenCotizacion"", ""OportunidadId"", ""ClienteId"", ""Version"",
                ""bEsBaseline"", ""Titulo"", ""Descripcion"", ""FechaEmision"", ""ValidezDias"",
                ""FechaVencimiento"", ""FechaEstimadaInicio"", ""FechaEstimadaEntrega"", ""FormaPago"",
                ""Moneda"", ""SubtotalLineas"", ""SubtotalFinal"", ""bEsExentoIVA"", ""TasaIVA"",
                ""MontoIVA"", ""TotalConIVA"", ""Estado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @ExpedienteComercialId, @Codigo, 'Directa', NULL, @ClienteId, 1,
                1, @Titulo, @Descripcion, CURRENT_DATE, @ValidezDias,
                CURRENT_DATE + @ValidezDias::int, @FechaEstimadaInicio, @FechaEstimadaEntrega, @FormaPago,
                'CLP', @Subtotal, @Subtotal, 0, 19,
                @MontoIva, @TotalEstimado, 'Borrador', 1, @UsuarioAccion
            )
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                p.TenantId,
                p.ExpedienteComercialId,
                Codigo = "TMP-" + Guid.NewGuid().ToString("N")[..16],
                p.ClienteId,
                p.Titulo,
                p.Descripcion,
                p.ValidezDias,
                p.FechaEstimadaInicio,
                p.FechaEstimadaEntrega,
                p.FormaPago,
                Subtotal = subtotal,
                MontoIva = montoIva,
                p.TotalEstimado,
                p.UsuarioAccion
            },
            _session.Transaction);
    }

    public Task ActualizarCodigoCotizacionAsync(long tenantId, long cotizacionId, string codigo, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cotizacion""
            SET ""Codigo"" = @Codigo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId AND ""Id"" = @CotizacionId";

        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, Codigo = codigo, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleExpedienteAsync(long tenantId, long expedienteId)
    {
        const string sql = @"
            SELECT
                ec.""Id"", ec.""Codigo"", ec.""Titulo"", ec.""Descripcion"", ec.""Estado"",
                ec.""Anio"", ec.""Correlativo"", ec.""FechaCreacion"", ec.""FechaCierre"", ec.""MotivoCierre"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                resp.""NombreCompleto"" AS Responsable,
                COALESCE(op.""Codigo"", '-') AS CodigoOportunidad,
                COALESCE(cot.""Codigo"", '-') AS CodigoCotizacion,
                COALESCE(pry.""Codigo"", '-') AS CodigoProyecto
            FROM public.""ExpedienteComercial"" ec
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = ec.""ClienteId"" AND cli.""TenantId"" = ec.""TenantId""
            LEFT JOIN public.""Usuario"" resp ON resp.""Id"" = ec.""ResponsableId""
            LEFT JOIN LATERAL (
                SELECT op.""Codigo""
                FROM public.""Oportunidad"" op
                WHERE op.""TenantId"" = ec.""TenantId""
                  AND op.""ExpedienteComercialId"" = ec.""Id""
                  AND COALESCE(op.""bHabilitado"", 1) = 1
                ORDER BY op.""FechaCreacion"" DESC
                LIMIT 1
            ) op ON TRUE
            LEFT JOIN LATERAL (
                SELECT c.""Codigo""
                FROM public.""Cotizacion"" c
                WHERE c.""TenantId"" = ec.""TenantId""
                  AND c.""ExpedienteComercialId"" = ec.""Id""
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                ORDER BY c.""Version"" DESC, c.""FechaCreacion"" DESC
                LIMIT 1
            ) cot ON TRUE
            LEFT JOIN LATERAL (
                SELECT p.""Codigo""
                FROM public.""Proyecto"" p
                WHERE p.""TenantId"" = ec.""TenantId""
                  AND p.""ExpedienteComercialId"" = ec.""Id""
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                ORDER BY p.""FechaCreacion"" DESC
                LIMIT 1
            ) pry ON TRUE
            WHERE ec.""TenantId"" = @TenantId
              AND ec.""Id"" = @ExpedienteId
              AND COALESCE(ec.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, ExpedienteId = expedienteId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleOportunidadAsync(long tenantId, long oportunidadId)
    {
        const string sql = @"
            SELECT
                op.""Id"", op.""Codigo"", op.""Titulo"", op.""Descripcion"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                oo.""Nombre"" AS Origen,
                dep.""Nombre"" AS Departamento,
                op.""OrigenDetalle"", op.""CodigoReferencia"", op.""TelefonoContacto"",
                op.""MontoEstimadoCliente"", op.""CostoEstimadoInterno"", op.""MargenEstimado"", op.""MargenPorcentaje"",
                op.""Moneda"", op.""PlazoRespuesta"", op.""PlazoEjecucionDiasHabiles"",
                op.""FechaEstimadaInicio"", op.""FechaEstimadaEntrega"",
                eo.""Nombre"" AS Estado, op.""FechaCreacion""
            FROM public.""Oportunidad"" op
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId""
            LEFT JOIN public.""OrigenOportunidad"" oo ON oo.""Id"" = op.""OrigenOportunidadId""
            LEFT JOIN public.""Departamento"" dep ON dep.""Id"" = op.""DepartamentoId""
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = op.""EstadoOportunidadId""
            WHERE op.""TenantId"" = @TenantId
              AND op.""Id"" = @OportunidadId
              AND COALESCE(op.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleAprobacionAsync(long tenantId, long oportunidadId)
    {
        const string flujoSql = @"
            SELECT f.""Id"", f.""EstadoFlujo"", f.""EtapaActualOrden"", f.""FechaInicio"", f.""FechaCierre"", f.""ResultadoComentario""
            FROM public.""FlujoAprobacionOportunidad"" f
            WHERE f.""TenantId"" = @TenantId
              AND f.""OportunidadId"" = @OportunidadId
              AND COALESCE(f.""bHabilitado"", 1) = 1
            ORDER BY f.""FechaCreacion"" DESC
            LIMIT 1";
        const string pasosSql = @"
            SELECT
                p.""Id"", p.""Orden"", d.""Nombre"" AS Departamento, r.""Nombre"" AS RolRequerido,
                p.""Estado"", u.""NombreCompleto"" AS Aprobador, p.""FechaAccion"", p.""Comentario""
            FROM public.""FlujoAprobacionOportunidad"" f
            INNER JOIN public.""PasoFlujoAprobacion"" p ON p.""FlujoAprobacionOportunidadId"" = f.""Id""
            INNER JOIN public.""Departamento"" d ON d.""Id"" = p.""DepartamentoId""
            LEFT JOIN public.""Rol"" r ON r.""Id"" = p.""RolRequeridoId""
            LEFT JOIN public.""Usuario"" u ON u.""Id"" = p.""AprobadorId""
            WHERE f.""TenantId"" = @TenantId
              AND f.""OportunidadId"" = @OportunidadId
              AND COALESCE(f.""bHabilitado"", 1) = 1
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY f.""FechaCreacion"" DESC, p.""Orden""";

        var flujo = await _session.Connection.QueryFirstOrDefaultAsync(flujoSql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction);
        var pasos = (await _session.Connection.QueryAsync(pasosSql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction)).ToList();
        return new { flujo, pasos };
    }

    private async Task<object?> ObtenerDetalleCotizacionAsync(long tenantId, long oportunidadId)
    {
        const string sql = @"
            SELECT
                c.""Id"", c.""Codigo"", c.""OrigenCotizacion"", c.""Version"", c.""Titulo"", c.""Descripcion"",
                c.""FechaEmision"", c.""FechaVencimiento"", c.""ValidezDias"",
                c.""SubtotalLineas"", c.""SubtotalFinal"", c.""TasaIVA"", c.""MontoIVA"", c.""TotalConIVA"",
                c.""Estado"", c.""AprobadorInternoId"", c.""FechaAprobacionInterna"", c.""ComentarioAprobacionInterna"",
                c.""FechaEnvioCliente"", c.""FechaRespuestaCliente""
            FROM public.""Cotizacion"" c
            WHERE c.""TenantId"" = @TenantId
              AND c.""OportunidadId"" = @OportunidadId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""Version"" DESC, c.""FechaCreacion"" DESC
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleCotizacionDirectaAsync(long tenantId, long cotizacionId)
    {
        const string sql = @"
            SELECT
                c.""Id"", c.""Codigo"", c.""OrigenCotizacion"", c.""Version"", c.""Titulo"", c.""Descripcion"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""FechaEmision"", c.""FechaVencimiento"", c.""ValidezDias"",
                c.""SubtotalLineas"", c.""SubtotalFinal"", c.""TasaIVA"", c.""MontoIVA"", c.""TotalConIVA"",
                c.""Estado"", c.""AprobadorInternoId"", c.""FechaAprobacionInterna"", c.""ComentarioAprobacionInterna"",
                c.""FechaEnvioCliente"", c.""FechaRespuestaCliente""
            FROM public.""Cotizacion"" c
            INNER JOIN public.""Cliente"" cli ON cli.""Id"" = c.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND c.""OrigenCotizacion"" = 'Directa'
              AND c.""OportunidadId"" IS NULL
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleCotizacionPorIdAsync(long tenantId, long cotizacionId)
    {
        const string sql = @"
            SELECT
                c.""Id"", c.""Codigo"", c.""OrigenCotizacion"", c.""Version"", c.""Titulo"", c.""Descripcion"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""FechaEmision"", c.""FechaVencimiento"", c.""ValidezDias"",
                c.""SubtotalLineas"", c.""SubtotalFinal"", c.""TasaIVA"", c.""MontoIVA"", c.""TotalConIVA"",
                c.""Estado"", c.""AprobadorInternoId"", c.""FechaAprobacionInterna"", c.""ComentarioAprobacionInterna"",
                c.""FechaEnvioCliente"", c.""FechaRespuestaCliente""
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Cliente"" cli ON cli.""Id"" = c.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleProyectoAsync(long tenantId, long oportunidadId)
    {
        const string sql = @"
            SELECT
                p.""Id"", p.""Codigo"", p.""Nombre"", p.""Descripcion"", p.""FechaInicioPlanificada"",
                p.""FechaTerminoPlanificada"", ep.""Nombre"" AS Estado, p.""MontoAdjudicado"",
                p.""Moneda"", p.""EstadoPagoCliente"", p.""MontoCobrado"", p.""LugarLibre""
            FROM public.""Proyecto"" p
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = p.""EstadoProyectoId""
            WHERE p.""TenantId"" = @TenantId
              AND p.""OportunidadId"" = @OportunidadId
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY p.""FechaCreacion"" DESC
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleProyectoPorCotizacionAsync(long tenantId, long cotizacionId)
    {
        const string sql = @"
            SELECT
                p.""Id"", p.""Codigo"", p.""Nombre"", p.""Descripcion"", p.""FechaInicioPlanificada"",
                p.""FechaTerminoPlanificada"", ep.""Nombre"" AS Estado, p.""MontoAdjudicado"",
                p.""Moneda"", p.""EstadoPagoCliente"", p.""MontoCobrado"", p.""LugarLibre""
            FROM public.""Proyecto"" p
            LEFT JOIN public.""EstadoProyecto"" ep ON ep.""Id"" = p.""EstadoProyectoId""
            WHERE p.""TenantId"" = @TenantId
              AND p.""CotizacionId"" = @CotizacionId
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY p.""FechaCreacion"" DESC
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId }, _session.Transaction);
    }

    private async Task<object?> ObtenerDetalleCobranzaExpedienteAsync(long tenantId, long expedienteId)
    {
        const string resumenSql = @"
            SELECT
                COUNT(f.""Id"")::int AS ""Facturas"",
                COALESCE(SUM(f.""MontoTotal""), 0)::numeric AS ""TotalFacturado"",
                COALESCE(SUM(f.""MontoPagado""), 0)::numeric AS ""TotalPagado"",
                COALESCE(SUM(f.""SaldoPendiente""), 0)::numeric AS ""Saldo""
            FROM public.""FacturaCliente"" f
            LEFT JOIN public.""Proyecto"" p ON p.""Id"" = f.""ProyectoId"" AND p.""TenantId"" = f.""TenantId""
            LEFT JOIN public.""Cotizacion"" c ON c.""Id"" = f.""CotizacionId"" AND c.""TenantId"" = f.""TenantId""
            WHERE f.""TenantId"" = @TenantId
              AND COALESCE(f.""ExpedienteComercialId"", p.""ExpedienteComercialId"", c.""ExpedienteComercialId"") = @ExpedienteId
              AND COALESCE(f.""bHabilitado"", 1) = 1";

        const string facturasSql = @"
            SELECT
                f.""Id"", f.""Codigo"", f.""TipoFactura"", f.""TipoDocumento"", f.""NumeroDocumento"",
                COALESCE(NULLIF(TRIM(f.""NumeroDocumento""), ''), f.""Codigo"") AS ""Numero"",
                f.""FechaEmision"", f.""FechaVencimiento"", f.""MontoTotal"" AS ""Total"", f.""MontoPagado"",
                f.""SaldoPendiente"" AS ""Saldo"", f.""Estado"", f.""EstadoSII"",
                p.""Codigo"" AS ""CodigoProyecto"",
                c.""Codigo"" AS ""CodigoCotizacion""
            FROM public.""FacturaCliente"" f
            INNER JOIN public.""Proyecto"" p ON p.""Id"" = f.""ProyectoId"" AND p.""TenantId"" = f.""TenantId""
            INNER JOIN public.""Cotizacion"" c ON c.""Id"" = f.""CotizacionId"" AND c.""TenantId"" = f.""TenantId""
            WHERE f.""TenantId"" = @TenantId
              AND COALESCE(f.""ExpedienteComercialId"", p.""ExpedienteComercialId"", c.""ExpedienteComercialId"") = @ExpedienteId
              AND COALESCE(f.""bHabilitado"", 1) = 1
            ORDER BY f.""FechaEmision"" DESC, f.""Id"" DESC";

        var param = new { TenantId = tenantId, ExpedienteId = expedienteId };
        var resumen = await _session.Connection.QueryFirstOrDefaultAsync(resumenSql, param, _session.Transaction);
        var facturas = (await _session.Connection.QueryAsync(facturasSql, param, _session.Transaction)).ToList();
        return new { resumen, facturas };
    }

    private Task<bool> ExisteAsync(string sql, long tenantId, long id) =>
        _session.Connection.QuerySingleAsync<bool>(sql, new { TenantId = tenantId, Id = id }, _session.Transaction);

    private Task ActualizarPasoAsync(long tenantId, long pasoId, long usuarioAccion, string? comentario, string estado)
    {
        const string sql = @"
            UPDATE public.""PasoFlujoAprobacion""
            SET ""Estado"" = @Estado,
                ""AprobadorId"" = @UsuarioAccion,
                ""FechaAccion"" = NOW(),
                ""Comentario"" = @Comentario,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @PasoId
              AND ""Estado"" = 'Pendiente'
              AND COALESCE(""bHabilitado"", 1) = 1";

        return _session.Connection.ExecuteAsync(
            sql,
            new { TenantId = tenantId, PasoId = pasoId, UsuarioAccion = usuarioAccion, Comentario = TrimOrNull(comentario), Estado = estado },
            _session.Transaction);
    }

    private static long? ParseOportunidadId(string flujoId)
    {
        if (string.IsNullOrWhiteSpace(flujoId))
        {
            return null;
        }

        var raw = flujoId.Trim();
        if (raw.StartsWith("OP-", StringComparison.OrdinalIgnoreCase))
        {
            raw = raw[3..];
        }

        return long.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    private static long? ParseExpedienteId(string flujoId)
    {
        if (string.IsNullOrWhiteSpace(flujoId))
        {
            return null;
        }

        var raw = flujoId.Trim();
        if (!raw.StartsWith("EXP-", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        raw = raw[4..];
        return long.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    private static long? ParseCotizacionId(string flujoId)
    {
        if (string.IsNullOrWhiteSpace(flujoId))
        {
            return null;
        }

        var raw = flujoId.Trim();
        if (!raw.StartsWith("COT-", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        raw = raw[4..];
        return long.TryParse(raw, out var id) && id > 0 ? id : null;
    }

    private static string? TrimOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string? CombinarDescripcion(string? descripcion, string? contactoNombre)
    {
        var body = (descripcion ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(contactoNombre))
        {
            return string.IsNullOrWhiteSpace(body) ? null : body;
        }

        var prefijo = "Contacto: " + contactoNombre.Trim();
        return string.IsNullOrWhiteSpace(body) ? prefijo : prefijo + "\n\n" + body;
    }
}
