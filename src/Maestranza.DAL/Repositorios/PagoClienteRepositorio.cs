using Dapper;
using Maestranza.Compartido.PagosCliente;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class PagoClienteRepositorio : IPagoClienteRepositorio
{
    private readonly IDbSession _session;

    public PagoClienteRepositorio(IDbSession session) =>
        _session = session;

    public async Task<IReadOnlyList<PagoClienteFacturaListDto>> ListarCobranzaAsync(
        long tenantId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                fc.""Id"" AS ""IdFacturaCliente"",
                fc.""Codigo"",
                fc.""NumeroDocumento"",
                fc.""TipoFactura"",
                fc.""TipoDocumento"",
                fc.""ProyectoId"",
                p.""Codigo"" AS ""ProyectoCodigo"",
                p.""Nombre"" AS ""ProyectoNombre"",
                fc.""ClienteId"",
                COALESCE(NULLIF(TRIM(cli.""NombreFantasia""), ''), cli.""RazonSocial"") AS ""Cliente"",
                cot.""Codigo"" AS ""CotizacionCodigo"",
                fc.""FechaEmision"",
                fc.""FechaVencimiento"",
                fc.""FechaEnvioCliente"",
                fc.""FechaPago"",
                fc.""Moneda"",
                COALESCE(fc.""MontoTotal"", 0)::numeric AS ""MontoTotal"",
                COALESCE(fc.""MontoPagado"", 0)::numeric AS ""MontoPagado"",
                GREATEST(COALESCE(fc.""MontoTotal"", 0) - COALESCE(fc.""MontoPagado"", 0), 0)::numeric AS ""SaldoPendiente"",
                fc.""Estado"",
                COALESCE(fc.""MetodoPago"", '') AS ""MetodoPago"",
                COALESCE(fc.""ReferenciaPago"", '') AS ""ReferenciaPago"",
                COALESCE(fc.""NotasPago"", '') AS ""NotasPago""
            FROM public.""FacturaCliente"" fc
            INNER JOIN public.""Proyecto"" p
                ON p.""Id"" = fc.""ProyectoId""
               AND p.""TenantId"" = fc.""TenantId""
            INNER JOIN public.""Cliente"" cli
                ON cli.""Id"" = fc.""ClienteId""
               AND cli.""TenantId"" = fc.""TenantId""
            LEFT JOIN public.""Cotizacion"" cot
                ON cot.""Id"" = fc.""CotizacionId""
               AND cot.""TenantId"" = fc.""TenantId""
            WHERE fc.""TenantId"" = @TenantId
              AND COALESCE(fc.""bHabilitado"", 1) = 1
              AND COALESCE(p.""bHabilitado"", 1) = 1
              AND COALESCE(cli.""bHabilitado"", 1) = 1
              AND fc.""Estado"" <> 'Anulada'
            ORDER BY
                CASE WHEN fc.""Estado"" IN ('Pagada', 'PagadaParcial') THEN 1 ELSE 0 END,
                fc.""FechaVencimiento"" NULLS LAST,
                fc.""FechaEmision"" DESC,
                fc.""Id"" DESC";

        var rows = await _session.Connection.QueryAsync<PagoClienteFacturaListDto>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId },
                _session.Transaction,
                cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<PagoClienteFacturaSnapshotDto?> ObtenerFacturaParaPagoAsync(
        long tenantId,
        long idFacturaCliente,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                fc.""Id"" AS ""IdFacturaCliente"",
                fc.""ProyectoId"",
                COALESCE(fc.""MontoTotal"", 0)::numeric AS ""MontoTotal"",
                COALESCE(fc.""MontoPagado"", 0)::numeric AS ""MontoPagado"",
                GREATEST(COALESCE(fc.""MontoTotal"", 0) - COALESCE(fc.""MontoPagado"", 0), 0)::numeric AS ""SaldoPendiente"",
                fc.""Estado"",
                fc.""FechaEnvioCliente""
            FROM public.""FacturaCliente"" fc
            WHERE fc.""TenantId"" = @TenantId
              AND fc.""Id"" = @IdFacturaCliente
              AND COALESCE(fc.""bHabilitado"", 1) = 1
              AND fc.""Estado"" <> 'Anulada'
            LIMIT 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<PagoClienteFacturaSnapshotDto>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, IdFacturaCliente = idFacturaCliente },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }

    public Task<int> MarcarPagadaAsync(
        long tenantId,
        long idFacturaCliente,
        DateOnly fechaPago,
        string metodoPago,
        string? referenciaPago,
        string? notasPago,
        decimal montoPagado,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""FacturaCliente""
               SET ""MontoPagado"" = @MontoPagado,
                   ""SaldoPendiente"" = GREATEST(COALESCE(""MontoTotal"", 0) - @MontoPagado, 0),
                   ""Estado"" = CASE
                       WHEN @MontoPagado >= COALESCE(""MontoTotal"", 0) THEN 'Pagada'
                       ELSE 'PagadaParcial'
                   END,
                   ""FechaPago"" = @FechaPago,
                   ""MetodoPago"" = @MetodoPago,
                   ""ReferenciaPago"" = @ReferenciaPago,
                   ""NotasPago"" = @NotasPago,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @UsuarioAccion
             WHERE ""TenantId"" = @TenantId
               AND ""Id"" = @IdFacturaCliente
               AND COALESCE(""bHabilitado"", 1) = 1
               AND ""Estado"" IN ('Emitida', 'EnviadaCliente', 'PagadaParcial', 'Pagada')";

        return _session.Connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    TenantId = tenantId,
                    IdFacturaCliente = idFacturaCliente,
                    FechaPago = fechaPago,
                    MetodoPago = metodoPago,
                    ReferenciaPago = referenciaPago,
                    NotasPago = notasPago,
                    MontoPagado = montoPagado,
                    UsuarioAccion = usuarioAccion
                },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }

    public Task<int> MarcarPorPagarAsync(
        long tenantId,
        long idFacturaCliente,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""FacturaCliente""
               SET ""MontoPagado"" = 0,
                   ""SaldoPendiente"" = COALESCE(""MontoTotal"", 0),
                   ""Estado"" = CASE
                       WHEN ""FechaEnvioCliente"" IS NOT NULL THEN 'EnviadaCliente'
                       ELSE 'Emitida'
                   END,
                   ""FechaPago"" = NULL,
                   ""MetodoPago"" = NULL,
                   ""ReferenciaPago"" = NULL,
                   ""NotasPago"" = NULL,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @UsuarioAccion
             WHERE ""TenantId"" = @TenantId
               AND ""Id"" = @IdFacturaCliente
               AND COALESCE(""bHabilitado"", 1) = 1
               AND ""Estado"" IN ('Pagada', 'PagadaParcial')";

        return _session.Connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, IdFacturaCliente = idFacturaCliente, UsuarioAccion = usuarioAccion },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }

    public Task<int> RecalcularResumenProyectoAsync(
        long tenantId,
        long proyectoId,
        string? notasPago,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            WITH resumen AS (
                SELECT
                    COALESCE(SUM(COALESCE(fc.""MontoTotal"", 0)), 0)::numeric AS ""TotalFacturado"",
                    COALESCE(SUM(COALESCE(fc.""MontoPagado"", 0)), 0)::numeric AS ""TotalPagado"",
                    MAX(fc.""FechaPago"") FILTER (WHERE COALESCE(fc.""MontoPagado"", 0) > 0) AS ""UltimaFechaPago"",
                    COUNT(*)::int AS ""CantidadFacturas""
                FROM public.""FacturaCliente"" fc
                WHERE fc.""TenantId"" = @TenantId
                  AND fc.""ProyectoId"" = @ProyectoId
                  AND COALESCE(fc.""bHabilitado"", 1) = 1
                  AND fc.""Estado"" <> 'Anulada'
            )
            UPDATE public.""Proyecto"" p
               SET ""MontoCobrado"" = r.""TotalPagado"",
                   ""EstadoPagoCliente"" = CASE
                       WHEN r.""TotalPagado"" <= 0 THEN 'Pendiente'
                       WHEN r.""TotalPagado"" >= r.""TotalFacturado"" THEN 'Pagado'
                       ELSE 'PagadoParcial'
                   END,
                   ""FechaPagoCliente"" = CASE
                       WHEN r.""TotalPagado"" > 0 THEN r.""UltimaFechaPago""
                       ELSE NULL
                   END,
                   ""NotasPago"" = CASE
                       WHEN r.""TotalPagado"" <= 0 THEN NULL
                       ELSE COALESCE(NULLIF(TRIM(@NotasPago), ''), p.""NotasPago"")
                   END,
                   ""FechaModificacion"" = NOW(),
                   ""UsuarioModificacion"" = @UsuarioAccion
              FROM resumen r
             WHERE p.""TenantId"" = @TenantId
               AND p.""Id"" = @ProyectoId
               AND COALESCE(p.""bHabilitado"", 1) = 1
               AND r.""CantidadFacturas"" > 0";

        return _session.Connection.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    TenantId = tenantId,
                    ProyectoId = proyectoId,
                    NotasPago = notasPago,
                    UsuarioAccion = usuarioAccion
                },
                _session.Transaction,
                cancellationToken: cancellationToken));
    }
}
