using Dapper;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class CotizacionRepositorio : ICotizacionRepositorio
{
    private readonly IDbSession _session;

    public CotizacionRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<CotizacionListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        var sql = await SoportaClienteEnCotizacionAsync(cancellationToken)
            ? @"
            SELECT
                c.""Id"" AS IdCotizacion,
                c.""Codigo"",
                c.""Titulo"",
                c.""OrigenCotizacion"",
                op.""Codigo"" AS OportunidadCodigo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""Version"",
                c.""FechaEmision"",
                c.""FechaVencimiento"",
                c.""Estado"",
                c.""SubtotalLineas"",
                c.""MontoIVA"",
                c.""TotalConIVA"",
                (SELECT COUNT(*) FROM public.""LineaCotizacion"" l WHERE l.""TenantId"" = c.""TenantId"" AND l.""CotizacionId"" = c.""Id"" AND COALESCE(l.""bHabilitado"", 1) = 1)::int AS CantidadLineas,
                pry.""Id"" AS ProyectoId
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Cliente"" cli ON cli.""Id"" = COALESCE(op.""ClienteId"", c.""ClienteId"") AND cli.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""FechaCreacion"" DESC"
            : @"
            SELECT
                c.""Id"" AS IdCotizacion,
                c.""Codigo"",
                c.""Titulo"",
                c.""OrigenCotizacion"",
                op.""Codigo"" AS OportunidadCodigo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""Version"",
                c.""FechaEmision"",
                c.""FechaVencimiento"",
                c.""Estado"",
                c.""SubtotalLineas"",
                c.""MontoIVA"",
                c.""TotalConIVA"",
                (SELECT COUNT(*) FROM public.""LineaCotizacion"" l WHERE l.""TenantId"" = c.""TenantId"" AND l.""CotizacionId"" = c.""Id"" AND COALESCE(l.""bHabilitado"", 1) = 1)::int AS CantidadLineas,
                pry.""Id"" AS ProyectoId
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""FechaCreacion"" DESC";

        var rows = await _session.Connection.QueryAsync<CotizacionListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<CotizacionDetalleDto?> ObtenerAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default)
    {
        var soporteFormaPagoId = await SoportaFormaPagoIdAsync(cancellationToken).ConfigureAwait(false);
        var exprFormaPagoId = soporteFormaPagoId ? @"c.""FormaPagoId""" : @"NULL::bigint";
        var cabeceraSql = await SoportaClienteEnCotizacionAsync(cancellationToken)
            ? $@"
            SELECT
                c.""Id"" AS IdCotizacion,
                c.""Codigo"",
                c.""OrigenCotizacion"",
                c.""OportunidadId"",
                COALESCE(op.""ClienteId"", c.""ClienteId"") AS ClienteId,
                op.""Codigo"" AS OportunidadCodigo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""Version"",
                c.""Titulo"",
                c.""Descripcion"",
                c.""FechaEmision"",
                c.""ValidezDias"",
                c.""FechaVencimiento"",
                c.""PlazoEjecucionDiasHabiles"",
                c.""FechaEstimadaInicio"",
                c.""FechaEstimadaEntrega"",
                {exprFormaPagoId} AS ""FormaPagoId"",
                c.""FormaPago"",
                c.""CondicionesComerciales"",
                c.""NotasInternas"",
                c.""NotasCliente"",
                c.""SubtotalLineas"",
                c.""SubtotalFinal"",
                CASE WHEN c.""bEsExentoIVA"" = 1 THEN true ELSE false END AS EsExentoIVA,
                c.""TasaIVA"",
                c.""MontoIVA"",
                c.""TotalConIVA"",
                c.""Estado"",
                pry.""Id"" AS ProyectoId
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Cliente"" cli ON cli.""Id"" = COALESCE(op.""ClienteId"", c.""ClienteId"") AND cli.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND COALESCE(c.""bHabilitado"", 1) = 1"
            : $@"
            SELECT
                c.""Id"" AS IdCotizacion,
                c.""Codigo"",
                c.""OrigenCotizacion"",
                c.""OportunidadId"",
                op.""ClienteId"" AS ClienteId,
                op.""Codigo"" AS OportunidadCodigo,
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS Cliente,
                c.""Version"",
                c.""Titulo"",
                c.""Descripcion"",
                c.""FechaEmision"",
                c.""ValidezDias"",
                c.""FechaVencimiento"",
                c.""PlazoEjecucionDiasHabiles"",
                c.""FechaEstimadaInicio"",
                c.""FechaEstimadaEntrega"",
                {exprFormaPagoId} AS ""FormaPagoId"",
                c.""FormaPago"",
                c.""CondicionesComerciales"",
                c.""NotasInternas"",
                c.""NotasCliente"",
                c.""SubtotalLineas"",
                c.""SubtotalFinal"",
                CASE WHEN c.""bEsExentoIVA"" = 1 THEN true ELSE false END AS EsExentoIVA,
                c.""TasaIVA"",
                c.""MontoIVA"",
                c.""TotalConIVA"",
                c.""Estado"",
                pry.""Id"" AS ProyectoId
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Cliente"" cli ON cli.""Id"" = op.""ClienteId"" AND cli.""TenantId"" = c.""TenantId""
            LEFT JOIN public.""Proyecto"" pry ON pry.""CotizacionId"" = c.""Id"" AND pry.""TenantId"" = c.""TenantId"" AND COALESCE(pry.""bHabilitado"", 1) = 1
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        const string lineasSql = @"
            SELECT
                l.""Id"" AS IdLineaCotizacion,
                l.""CotizacionId"",
                l.""Orden"",
                l.""TipoLinea"",
                l.""Descripcion"",
                l.""MaterialId"",
                m.""Nombre"" AS MaterialNombre,
                l.""CategoriaManoObraId"",
                cmo.""Nombre"" AS CategoriaManoObraNombre,
                l.""ProveedorId"",
                COALESCE(NULLIF(TRIM(p.""NombreFantasia""), ''), p.""RazonSocial"") AS ProveedorNombre,
                l.""UnidadMedidaId"",
                um.""Codigo"" AS UnidadMedidaCodigo,
                l.""Cantidad"",
                l.""PrecioUnitario"",
                l.""MermaPorcentaje"",
                l.""DescuentoPorcentaje"",
                l.""Subtotal"",
                l.""FuentePrecio"",
                l.""Supuestos"",
                l.""Notas""
            FROM public.""LineaCotizacion"" l
            LEFT JOIN public.""Material"" m ON m.""Id"" = l.""MaterialId"" AND m.""TenantId"" = l.""TenantId""
            LEFT JOIN public.""CategoriaManoObra"" cmo ON cmo.""Id"" = l.""CategoriaManoObraId"" AND cmo.""TenantId"" = l.""TenantId""
            LEFT JOIN public.""Proveedor"" p ON p.""Id"" = l.""ProveedorId"" AND p.""TenantId"" = l.""TenantId""
            INNER JOIN public.""UnidadMedida"" um ON um.""Id"" = l.""UnidadMedidaId"" AND um.""TenantId"" = l.""TenantId""
            WHERE l.""TenantId"" = @TenantId
              AND l.""CotizacionId"" = @CotizacionId
              AND COALESCE(l.""bHabilitado"", 1) = 1
            ORDER BY l.""Orden"", l.""Id""";

        var cabecera = await _session.Connection.QueryFirstOrDefaultAsync<CotizacionDetalleDto>(
            cabeceraSql,
            new { TenantId = tenantId, CotizacionId = cotizacionId },
            _session.Transaction);
        if (cabecera is null) return null;

        var lineas = (await _session.Connection.QueryAsync<LineaCotizacionDto>(
            lineasSql,
            new { TenantId = tenantId, CotizacionId = cotizacionId },
            _session.Transaction)).ToList();

        return cabecera.WithLineas(lineas);
    }

    public async Task<CotizacionCatalogosDto> ObtenerCatalogosAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        var tieneFormaPago = await SoportaFormaPagoTablaAsync(cancellationToken).ConfigureAwait(false);
        const string materialesSql = @"
            SELECT m.""Id"" AS Id, m.""Nombre"", m.""Sku"" AS Codigo, m.""PrecioReferencia"" AS Precio, m.""UnidadMedidaId""
            FROM public.""Material"" m
            WHERE m.""TenantId"" = @TenantId AND COALESCE(m.""bHabilitado"", 1) = 1
            ORDER BY m.""Sku"", m.""Nombre""";
        const string manoObraSql = @"
            SELECT c.""Id"" AS Id, c.""Nombre"", c.""Codigo"", c.""TarifaBase"" AS Precio, NULL::bigint AS UnidadMedidaId
            FROM public.""CategoriaManoObra"" c
            WHERE c.""TenantId"" = @TenantId AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""Nombre""";
        const string proveedoresSql = @"
            SELECT p.""Id"" AS Id, COALESCE(NULLIF(TRIM(p.""NombreFantasia""), ''), p.""RazonSocial"") AS Nombre, p.""Rut"" AS Codigo, NULL::numeric AS Precio, NULL::bigint AS UnidadMedidaId
            FROM public.""Proveedor"" p
            WHERE p.""TenantId"" = @TenantId AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY Nombre";
        const string unidadesSql = @"
            SELECT u.""Id"" AS Id, u.""Nombre"", u.""Codigo"", NULL::numeric AS Precio, NULL::bigint AS UnidadMedidaId
            FROM public.""UnidadMedida"" u
            WHERE u.""TenantId"" = @TenantId AND COALESCE(u.""bHabilitado"", 1) = 1
            ORDER BY u.""Codigo""";
        const string usuariosSql = @"
            SELECT u.""Id"" AS Id, u.""NombreCompleto"" AS Nombre, u.""Email"" AS Codigo, NULL::numeric AS Precio, NULL::bigint AS UnidadMedidaId
            FROM public.""Usuario"" u
            WHERE u.""TenantId"" = @TenantId AND COALESCE(u.""bHabilitado"", 1) = 1
            ORDER BY u.""NombreCompleto""";
        const string formasPagoSql = @"
            SELECT fp.""Id"" AS Id, fp.""Nombre"", fp.""Codigo"", NULL::numeric AS Precio, NULL::bigint AS UnidadMedidaId
            FROM public.""FormaPago"" fp
            WHERE fp.""TenantId"" = @TenantId AND COALESCE(fp.""bHabilitado"", 1) = 1
            ORDER BY fp.""Orden"", fp.""Nombre""";

        var cn = _session.Connection;
        return new CotizacionCatalogosDto
        {
            Materiales = (await cn.QueryAsync<CotizacionSelectorDto>(materialesSql, new { TenantId = tenantId }, _session.Transaction)).ToList(),
            CategoriasManoObra = (await cn.QueryAsync<CotizacionSelectorDto>(manoObraSql, new { TenantId = tenantId }, _session.Transaction)).ToList(),
            Proveedores = (await cn.QueryAsync<CotizacionSelectorDto>(proveedoresSql, new { TenantId = tenantId }, _session.Transaction)).ToList(),
            UnidadesMedida = (await cn.QueryAsync<CotizacionSelectorDto>(unidadesSql, new { TenantId = tenantId }, _session.Transaction)).ToList(),
            Usuarios = (await cn.QueryAsync<CotizacionSelectorDto>(usuariosSql, new { TenantId = tenantId }, _session.Transaction)).ToList(),
            FormasPago = tieneFormaPago
                ? (await cn.QueryAsync<CotizacionSelectorDto>(formasPagoSql, new { TenantId = tenantId }, _session.Transaction)).ToList()
                : Array.Empty<CotizacionSelectorDto>()
        };
    }

    public async Task<int> ActualizarCabeceraAsync(CotizacionSaveRow row, CancellationToken cancellationToken = default)
    {
        var soporteFormaPagoId = await SoportaFormaPagoIdAsync(cancellationToken).ConfigureAwait(false);
        var setFormaPagoId = soporteFormaPagoId ? @"
                ""FormaPagoId"" = @FormaPagoId," : string.Empty;
        var sql = $@"
            UPDATE public.""Cotizacion""
            SET ""Titulo"" = @Titulo,
                ""Descripcion"" = @Descripcion,
                ""FechaEmision"" = @FechaEmision,
                ""ValidezDias"" = @ValidezDias,
                ""FechaVencimiento"" = (@FechaEmision::date + @ValidezDias::int),
                ""PlazoEjecucionDiasHabiles"" = @PlazoEjecucionDiasHabiles,
                ""FechaEstimadaInicio"" = @FechaEstimadaInicio,
                ""FechaEstimadaEntrega"" = @FechaEstimadaEntrega,
                {setFormaPagoId}
                ""FormaPago"" = @FormaPago,
                ""CondicionesComerciales"" = @CondicionesComerciales,
                ""NotasInternas"" = @NotasInternas,
                ""NotasCliente"" = @NotasCliente,
                ""bEsExentoIVA"" = CASE WHEN @EsExentoIVA THEN 1 ELSE 0 END,
                ""TasaIVA"" = @TasaIVA,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @IdCotizacion
              AND ""Estado"" IN ('Borrador', 'EnEvaluacion')
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<long> GuardarLineaAsync(LineaCotizacionSaveRow row, CancellationToken cancellationToken = default)
    {
        if (row.IdLineaCotizacion <= 0)
        {
            const string insertSql = @"
                INSERT INTO public.""LineaCotizacion"" (
                    ""TenantId"", ""CotizacionId"", ""Orden"", ""TipoLinea"", ""Descripcion"",
                    ""MaterialId"", ""CategoriaManoObraId"", ""ProveedorId"", ""UnidadMedidaId"",
                    ""Cantidad"", ""PrecioUnitario"", ""MermaPorcentaje"", ""DescuentoPorcentaje"",
                    ""Subtotal"", ""Moneda"", ""FuentePrecio"", ""Supuestos"", ""Notas"",
                    ""bHabilitado"", ""UsuarioCreacion""
                )
                VALUES (
                    @TenantId, @CotizacionId, @Orden, @TipoLinea, @Descripcion,
                    @MaterialId, @CategoriaManoObraId, @ProveedorId, @UnidadMedidaId,
                    @Cantidad, @PrecioUnitario, @MermaPorcentaje, @DescuentoPorcentaje,
                    @Subtotal, 'CLP', @FuentePrecio, @Supuestos, @Notas,
                    1, @UsuarioAccion
                )
                RETURNING ""Id""";
            return await _session.Connection.ExecuteScalarAsync<long>(insertSql, row, _session.Transaction);
        }

        const string updateSql = @"
            UPDATE public.""LineaCotizacion""
            SET ""Orden"" = @Orden,
                ""TipoLinea"" = @TipoLinea,
                ""Descripcion"" = @Descripcion,
                ""MaterialId"" = @MaterialId,
                ""CategoriaManoObraId"" = @CategoriaManoObraId,
                ""ProveedorId"" = @ProveedorId,
                ""UnidadMedidaId"" = @UnidadMedidaId,
                ""Cantidad"" = @Cantidad,
                ""PrecioUnitario"" = @PrecioUnitario,
                ""MermaPorcentaje"" = @MermaPorcentaje,
                ""DescuentoPorcentaje"" = @DescuentoPorcentaje,
                ""Subtotal"" = @Subtotal,
                ""FuentePrecio"" = @FuentePrecio,
                ""Supuestos"" = @Supuestos,
                ""Notas"" = @Notas,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""CotizacionId"" = @CotizacionId
              AND ""Id"" = @IdLineaCotizacion
              AND COALESCE(""bHabilitado"", 1) = 1";
        await _session.Connection.ExecuteAsync(updateSql, row, _session.Transaction);
        return row.IdLineaCotizacion;
    }

    public Task<int> EliminarLineaAsync(long tenantId, long lineaId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""LineaCotizacion""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId AND ""Id"" = @LineaId AND COALESCE(""bHabilitado"", 1) = 1";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, LineaId = lineaId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public Task RecalcularTotalesAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            WITH tot AS (
                SELECT COALESCE(SUM(l.""Subtotal""), 0) AS subtotal
                FROM public.""LineaCotizacion"" l
                WHERE l.""TenantId"" = @TenantId
                  AND l.""CotizacionId"" = @CotizacionId
                  AND COALESCE(l.""bHabilitado"", 1) = 1
            )
            UPDATE public.""Cotizacion"" c
            SET ""SubtotalLineas"" = tot.subtotal,
                ""SubtotalFinal"" = tot.subtotal,
                ""MontoIVA"" = CASE WHEN c.""bEsExentoIVA"" = 1 THEN 0 ELSE ROUND(tot.subtotal * COALESCE(c.""TasaIVA"", 19) / 100, 2) END,
                ""TotalConIVA"" = CASE WHEN c.""bEsExentoIVA"" = 1 THEN tot.subtotal ELSE ROUND(tot.subtotal + (tot.subtotal * COALESCE(c.""TasaIVA"", 19) / 100), 2) END,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            FROM tot
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public Task<int> CambiarEstadoAsync(long tenantId, long cotizacionId, string estado, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cotizacion""
            SET ""Estado"" = @Estado,
                ""FechaEnvioCliente"" = CASE WHEN @Estado = 'Enviada' THEN NOW() ELSE ""FechaEnvioCliente"" END,
                ""FechaRespuestaCliente"" = CASE WHEN @Estado IN ('Adjudicada', 'Perdida') THEN CURRENT_DATE ELSE ""FechaRespuestaCliente"" END,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @CotizacionId
              AND COALESCE(""bHabilitado"", 1) = 1";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, Estado = estado, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public Task<int> EnviarAEvaluacionAsync(long tenantId, long cotizacionId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cotizacion""
            SET ""Estado"" = 'EnEvaluacion',
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @CotizacionId
              AND ""Estado"" = 'Borrador'
              AND COALESCE(""bHabilitado"", 1) = 1";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public Task<int> AprobarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cotizacion""
            SET ""AprobadorInternoId"" = @UsuarioAccion,
                ""FechaAprobacionInterna"" = NOW(),
                ""ComentarioAprobacionInterna"" = @Comentario,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @CotizacionId
              AND ""Estado"" = 'EnEvaluacion'
              AND COALESCE(""bHabilitado"", 1) = 1";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, UsuarioAccion = usuarioAccion, Comentario = comentario }, _session.Transaction);
    }

    public Task<int> RechazarInternaAsync(long tenantId, long cotizacionId, long usuarioAccion, string? comentario, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cotizacion""
            SET ""Estado"" = 'Borrador',
                ""AprobadorInternoId"" = NULL,
                ""FechaAprobacionInterna"" = NULL,
                ""ComentarioAprobacionInterna"" = @Comentario,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @CotizacionId
              AND ""Estado"" = 'EnEvaluacion'
              AND COALESCE(""bHabilitado"", 1) = 1";
        return _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, CotizacionId = cotizacionId, UsuarioAccion = usuarioAccion, Comentario = comentario }, _session.Transaction);
    }

    public async Task<bool> TieneAprobacionInternaAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT 1
            FROM public.""Cotizacion""
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @CotizacionId
              AND ""AprobadorInternoId"" IS NOT NULL
              AND ""FechaAprobacionInterna"" IS NOT NULL
              AND COALESCE(""bHabilitado"", 1) = 1
            LIMIT 1";
        var result = await _session.Connection.QueryFirstOrDefaultAsync<int?>(sql, new { TenantId = tenantId, CotizacionId = cotizacionId }, _session.Transaction);
        return result.HasValue && result.Value == 1;
    }

    public async Task CerrarOportunidadComoGanadaAsync(long tenantId, long oportunidadId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Oportunidad""
            SET ""Estado"" = 'Ganada',
                ""MotivoCierreId"" = (
                    SELECT ""Id"" FROM public.""MotivoCierreOportunidad""
                    WHERE ""TenantId"" = @TenantId
                      AND ""Nombre"" = 'Adjudicada y firmada'
                      AND COALESCE(""bHabilitado"", 1) = 1
                    LIMIT 1
                ),
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @OportunidadId
              AND COALESCE(""bHabilitado"", 1) = 1
              AND EXISTS (
                  SELECT 1 FROM public.""MotivoCierreOportunidad""
                  WHERE ""TenantId"" = @TenantId
                    AND ""Nombre"" = 'Adjudicada y firmada'
                    AND COALESCE(""bHabilitado"", 1) = 1
              )";

        await _session.Connection.ExecuteAsync(sql, new { TenantId = tenantId, OportunidadId = oportunidadId, UsuarioAccion = usuarioAccion }, _session.Transaction);
    }

    public async Task<long?> ObtenerProyectoPorCotizacionAsync(long tenantId, long cotizacionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT p.""Id""
            FROM public.""Proyecto"" p
            WHERE p.""TenantId"" = @TenantId
              AND p.""CotizacionId"" = @CotizacionId
              AND COALESCE(p.""bHabilitado"", 1) = 1
            LIMIT 1";
        return await _session.Connection.QueryFirstOrDefaultAsync<long?>(sql, new { TenantId = tenantId, CotizacionId = cotizacionId }, _session.Transaction);
    }

    public async Task<long> CrearProyectoDesdeCotizacionAsync(long tenantId, long cotizacionId, long jefeProyectoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        var sql = await SoportaClienteEnCotizacionAsync(cancellationToken)
            ? @"
            INSERT INTO public.""Proyecto"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""CotizacionId"", ""OportunidadId"",
                ""ClienteId"", ""JefeProyectoId"", ""DepartamentoId"", ""FechaInicioPlanificada"",
                ""FechaTerminoPlanificada"", ""EstadoProyectoId"", ""MontoAdjudicado"", ""Moneda"",
                ""bEsExentoIVA"", ""EstadoPagoCliente"", ""MontoCobrado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                c.""TenantId"",
                COALESCE(c.""ExpedienteComercialId"", op.""ExpedienteComercialId""),
                @Codigo,
                c.""Titulo"",
                c.""Descripcion"",
                c.""Id"",
                c.""OportunidadId"",
                COALESCE(op.""ClienteId"", c.""ClienteId""),
                @JefeProyectoId,
                op.""DepartamentoId"",
                c.""FechaEstimadaInicio"",
                c.""FechaEstimadaEntrega"",
                ep.""Id"",
                c.""TotalConIVA"",
                'CLP',
                c.""bEsExentoIVA"",
                'Pendiente',
                0,
                1,
                @UsuarioAccion
            FROM public.""Cotizacion"" c
            LEFT JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            INNER JOIN public.""EstadoProyecto"" ep ON ep.""TenantId"" = c.""TenantId"" AND UPPER(REPLACE(ep.""Codigo"", '_', '')) IN ('PLANIFICACION', 'BORRADOR', 'PENDIENTE')
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND c.""Estado"" = 'Adjudicada'
              AND COALESCE(c.""bHabilitado"", 1) = 1
              AND COALESCE(ep.""bHabilitado"", 1) = 1
              AND COALESCE(op.""ClienteId"", c.""ClienteId"") IS NOT NULL
            ORDER BY ep.""Orden""
            LIMIT 1
            RETURNING ""Id"""
            : @"
            INSERT INTO public.""Proyecto"" (
                ""TenantId"", ""ExpedienteComercialId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""CotizacionId"", ""OportunidadId"",
                ""ClienteId"", ""JefeProyectoId"", ""DepartamentoId"", ""FechaInicioPlanificada"",
                ""FechaTerminoPlanificada"", ""EstadoProyectoId"", ""MontoAdjudicado"", ""Moneda"",
                ""bEsExentoIVA"", ""EstadoPagoCliente"", ""MontoCobrado"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                c.""TenantId"",
                COALESCE(c.""ExpedienteComercialId"", op.""ExpedienteComercialId""),
                @Codigo,
                c.""Titulo"",
                c.""Descripcion"",
                c.""Id"",
                c.""OportunidadId"",
                op.""ClienteId"",
                @JefeProyectoId,
                op.""DepartamentoId"",
                c.""FechaEstimadaInicio"",
                c.""FechaEstimadaEntrega"",
                ep.""Id"",
                c.""TotalConIVA"",
                'CLP',
                c.""bEsExentoIVA"",
                'Pendiente',
                0,
                1,
                @UsuarioAccion
            FROM public.""Cotizacion"" c
            INNER JOIN public.""Oportunidad"" op ON op.""Id"" = c.""OportunidadId"" AND op.""TenantId"" = c.""TenantId""
            INNER JOIN public.""EstadoProyecto"" ep ON ep.""TenantId"" = c.""TenantId"" AND UPPER(REPLACE(ep.""Codigo"", '_', '')) IN ('PLANIFICACION', 'BORRADOR', 'PENDIENTE')
            WHERE c.""TenantId"" = @TenantId
              AND c.""Id"" = @CotizacionId
              AND c.""OrigenCotizacion"" = 'Oportunidad'
              AND c.""Estado"" = 'Adjudicada'
              AND COALESCE(c.""bHabilitado"", 1) = 1
              AND COALESCE(ep.""bHabilitado"", 1) = 1
            ORDER BY ep.""Orden""
            LIMIT 1
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(
            sql,
            new
            {
                TenantId = tenantId,
                CotizacionId = cotizacionId,
                JefeProyectoId = jefeProyectoId,
                Codigo = "TMP-PRY-" + Guid.NewGuid().ToString("N")[..12],
                UsuarioAccion = usuarioAccion
            },
            _session.Transaction);
    }

    public async Task<int> SembrarPlanificacionInicialAsync(long tenantId, long proyectoId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string codigoProyectoSql = @"
            UPDATE public.""Proyecto""
            SET ""Codigo"" = @Codigo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId AND ""Id"" = @ProyectoId";

        const string tareasSql = @"
            INSERT INTO public.""TareaProyecto"" (
                ""TenantId"", ""ProyectoId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""Orden"",
                ""FechaInicioPlanificada"", ""FechaTerminoPlanificada"", ""HorasEstimadas"", ""Estado"",
                ""bEsHito"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                p.""TenantId"",
                p.""Id"",
                'TAR-' || LPAD(ROW_NUMBER() OVER (ORDER BY l.""Orden"", l.""Id"")::text, 3, '0'),
                LEFT(l.""Descripcion"", 220),
                'Generada desde linea de cotizacion ' || c.""Codigo"",
                ROW_NUMBER() OVER (ORDER BY l.""Orden"", l.""Id""),
                p.""FechaInicioPlanificada"",
                p.""FechaTerminoPlanificada"",
                CASE WHEN l.""TipoLinea"" = 'ManoObra' THEN l.""Cantidad"" ELSE NULL END,
                'Pendiente',
                0,
                1,
                @UsuarioAccion
            FROM public.""Proyecto"" p
            INNER JOIN public.""Cotizacion"" c ON c.""Id"" = p.""CotizacionId"" AND c.""TenantId"" = p.""TenantId""
            INNER JOIN public.""LineaCotizacion"" l ON l.""CotizacionId"" = c.""Id"" AND l.""TenantId"" = c.""TenantId""
            WHERE p.""TenantId"" = @TenantId
              AND p.""Id"" = @ProyectoId
              AND COALESCE(l.""bHabilitado"", 1) = 1
              AND NOT EXISTS (SELECT 1 FROM public.""TareaProyecto"" t WHERE t.""TenantId"" = p.""TenantId"" AND t.""ProyectoId"" = p.""Id"" AND COALESCE(t.""bHabilitado"", 1) = 1)";

        const string odtSql = @"
            INSERT INTO public.""OrdenTrabajo"" (
                ""TenantId"", ""Codigo"", ""TareaProyectoId"", ""ProyectoId"", ""Titulo"", ""Descripcion"",
                ""EstadoOrdenTrabajoId"", ""Prioridad"", ""FechaInicioPlanificada"", ""FechaTerminoPlanificada"",
                ""HorasEstimadas"", ""ResponsablePrincipalId"", ""bEsHito"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                t.""TenantId"",
                'ODT-' || p.""Id"" || '-' || LPAD(ROW_NUMBER() OVER (ORDER BY t.""Orden"", t.""Id"")::text, 3, '0'),
                t.""Id"",
                t.""ProyectoId"",
                t.""Nombre"",
                t.""Descripcion"",
                eot.""Id"",
                'Normal',
                t.""FechaInicioPlanificada"",
                t.""FechaTerminoPlanificada"",
                t.""HorasEstimadas"",
                p.""JefeProyectoId"",
                t.""bEsHito"",
                1,
                @UsuarioAccion
            FROM public.""TareaProyecto"" t
            INNER JOIN public.""Proyecto"" p ON p.""Id"" = t.""ProyectoId"" AND p.""TenantId"" = t.""TenantId""
            INNER JOIN LATERAL (
                SELECT e.""Id""
                FROM public.""EstadoOrdenTrabajo"" e
                WHERE e.""TenantId"" = t.""TenantId""
                  AND COALESCE(e.""bHabilitado"", 1) = 1
                ORDER BY CASE WHEN UPPER(REPLACE(e.""Codigo"", '_', '')) IN ('PENDIENTE', 'BORRADOR') THEN 0 ELSE 1 END, e.""Orden""
                LIMIT 1
            ) eot ON TRUE
            WHERE t.""TenantId"" = @TenantId
              AND t.""ProyectoId"" = @ProyectoId
              AND COALESCE(t.""bHabilitado"", 1) = 1
              AND NOT EXISTS (SELECT 1 FROM public.""OrdenTrabajo"" ot WHERE ot.""TenantId"" = t.""TenantId"" AND ot.""TareaProyectoId"" = t.""Id"" AND COALESCE(ot.""bHabilitado"", 1) = 1)";

        const string bitacoraSql = @"
            INSERT INTO public.""BitacoraProyecto"" (
                ""TenantId"", ""ProyectoId"", ""Fecha"", ""AutorId"", ""RegistradoPorId"",
                ""TipoEntradaBitacoraId"", ""Visibilidad"", ""Titulo"", ""Contenido"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                p.""TenantId"", p.""Id"", CURRENT_DATE, @UsuarioAccion, @UsuarioAccion,
                teb.""Id"", 'Proyecto', 'Proyecto creado desde cotizacion',
                'Se genero planificacion inicial con tareas y ODT desde la cotizacion adjudicada.',
                1, @UsuarioAccion
            FROM public.""Proyecto"" p
            INNER JOIN LATERAL (
                SELECT t.""Id""
                FROM public.""TipoEntradaBitacora"" t
                WHERE t.""TenantId"" = p.""TenantId""
                  AND COALESCE(t.""bHabilitado"", 1) = 1
                ORDER BY CASE WHEN UPPER(t.""Codigo"") IN ('AVANCE', 'GENERAL') THEN 0 ELSE 1 END
                LIMIT 1
            ) teb ON TRUE
            WHERE p.""TenantId"" = @TenantId
              AND p.""Id"" = @ProyectoId
              AND NOT EXISTS (
                SELECT 1 FROM public.""BitacoraProyecto"" b
                WHERE b.""TenantId"" = p.""TenantId"" AND b.""ProyectoId"" = p.""Id"" AND b.""Titulo"" = 'Proyecto creado desde cotizacion'
              )";

        await _session.Connection.ExecuteAsync(codigoProyectoSql, new { TenantId = tenantId, ProyectoId = proyectoId, Codigo = $"PRY-{DateTime.Now:yyyy}-{proyectoId:D8}", UsuarioAccion = usuarioAccion }, _session.Transaction);
        var tareas = await _session.Connection.ExecuteAsync(tareasSql, new { TenantId = tenantId, ProyectoId = proyectoId, UsuarioAccion = usuarioAccion }, _session.Transaction);
        await _session.Connection.ExecuteAsync(odtSql, new { TenantId = tenantId, ProyectoId = proyectoId, UsuarioAccion = usuarioAccion }, _session.Transaction);
        await _session.Connection.ExecuteAsync(bitacoraSql, new { TenantId = tenantId, ProyectoId = proyectoId, UsuarioAccion = usuarioAccion }, _session.Transaction);
        return tareas;
    }

    private Task<bool> SoportaClienteEnCotizacionAsync(CancellationToken cancellationToken = default)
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

    private Task<bool> SoportaFormaPagoIdAsync(CancellationToken cancellationToken = default) =>
        PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
            _session.Connection,
            _session.Transaction,
            "Cotizacion",
            "FormaPagoId",
            cancellationToken);

    private async Task<bool> SoportaFormaPagoTablaAsync(CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_class c
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = 'FormaPago'
               AND c.relkind = 'r'";

        var count = await _session.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, transaction: _session.Transaction, cancellationToken: cancellationToken));
        return count > 0;
    }
}

internal static class CotizacionDetalleDtoExtensions
{
    public static CotizacionDetalleDto WithLineas(this CotizacionDetalleDto dto, IReadOnlyList<LineaCotizacionDto> lineas) => new()
    {
        IdCotizacion = dto.IdCotizacion,
        Codigo = dto.Codigo,
        OrigenCotizacion = dto.OrigenCotizacion,
        OportunidadId = dto.OportunidadId,
        ClienteId = dto.ClienteId,
        OportunidadCodigo = dto.OportunidadCodigo,
        Cliente = dto.Cliente,
        Version = dto.Version,
        Titulo = dto.Titulo,
        Descripcion = dto.Descripcion,
        FechaEmision = dto.FechaEmision,
        ValidezDias = dto.ValidezDias,
        FechaVencimiento = dto.FechaVencimiento,
        PlazoEjecucionDiasHabiles = dto.PlazoEjecucionDiasHabiles,
        FechaEstimadaInicio = dto.FechaEstimadaInicio,
        FechaEstimadaEntrega = dto.FechaEstimadaEntrega,
        FormaPagoId = dto.FormaPagoId,
        FormaPago = dto.FormaPago,
        CondicionesComerciales = dto.CondicionesComerciales,
        NotasInternas = dto.NotasInternas,
        NotasCliente = dto.NotasCliente,
        SubtotalLineas = dto.SubtotalLineas,
        SubtotalFinal = dto.SubtotalFinal,
        EsExentoIVA = dto.EsExentoIVA,
        TasaIVA = dto.TasaIVA,
        MontoIVA = dto.MontoIVA,
        TotalConIVA = dto.TotalConIVA,
        Estado = dto.Estado,
        ProyectoId = dto.ProyectoId,
        Lineas = lineas
    };
}
