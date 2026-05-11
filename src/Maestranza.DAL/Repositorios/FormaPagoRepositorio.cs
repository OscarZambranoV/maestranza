using Dapper;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class FormaPagoRepositorio : IFormaPagoRepositorio
{
    private readonly IDbSession _session;
    private bool? _soportaTabla;

    public FormaPagoRepositorio(IDbSession session)
    {
        _session = session;
    }

    private async Task<bool> SoportaTablaAsync(CancellationToken cancellationToken = default)
    {
        if (_soportaTabla.HasValue)
            return _soportaTabla.Value;

        const string sql = @"
            SELECT COUNT(*)::int
              FROM pg_catalog.pg_class c
             INNER JOIN pg_catalog.pg_namespace n ON n.oid = c.relnamespace
             WHERE n.nspname = 'public'
               AND c.relname = 'FormaPago'
               AND c.relkind = 'r'";

        var count = await _session.Connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, transaction: _session.Transaction, cancellationToken: cancellationToken)).ConfigureAwait(false);
        _soportaTabla = count > 0;
        return _soportaTabla.Value;
    }

    public async Task<IReadOnlyList<FormaPagoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return Array.Empty<FormaPagoListaItemDto>();

        const string sql = @"
            SELECT
                fp.""Id"" AS IdFormaPago,
                fp.""Codigo"" AS Codigo,
                fp.""Nombre"" AS Nombre,
                fp.""Descripcion"" AS Descripcion,
                fp.""Tipo"" AS Tipo,
                fp.""DiasVencimiento"" AS DiasVencimiento,
                fp.""PorcentajeAnticipo"" AS PorcentajeAnticipo,
                fp.""NumeroCuotas"" AS NumeroCuotas,
                fp.""IntervaloDiasCuotas"" AS IntervaloDiasCuotas,
                fp.""TextoPlantilla"" AS TextoPlantilla,
                fp.""Orden"" AS Orden,
                fp.""bEsFormaSistema"" AS EsFormaSistema,
                COALESCE(fp.""bHabilitado"", 1) AS Habilitado
            FROM public.""FormaPago"" fp
            WHERE fp.""TenantId"" = @TenantId
              AND COALESCE(fp.""bHabilitado"", 1) = 1
            ORDER BY fp.""Orden"" ASC, fp.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<FormaPagoListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<FormaPagoListaItemDto?> ObtenerPorTenantAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return null;

        const string sql = @"
            SELECT
                fp.""Id"" AS IdFormaPago,
                fp.""Codigo"" AS Codigo,
                fp.""Nombre"" AS Nombre,
                fp.""Descripcion"" AS Descripcion,
                fp.""Tipo"" AS Tipo,
                fp.""DiasVencimiento"" AS DiasVencimiento,
                fp.""PorcentajeAnticipo"" AS PorcentajeAnticipo,
                fp.""NumeroCuotas"" AS NumeroCuotas,
                fp.""IntervaloDiasCuotas"" AS IntervaloDiasCuotas,
                fp.""TextoPlantilla"" AS TextoPlantilla,
                fp.""Orden"" AS Orden,
                fp.""bEsFormaSistema"" AS EsFormaSistema,
                COALESCE(fp.""bHabilitado"", 1) AS Habilitado
            FROM public.""FormaPago"" fp
            WHERE fp.""Id"" = @Id
              AND fp.""TenantId"" = @TenantId
              AND COALESCE(fp.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<FormaPagoListaItemDto>(
            sql,
            new { Id = idFormaPago, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return false;

        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""FormaPago"" fp
                WHERE fp.""TenantId"" = @TenantId
                  AND COALESCE(fp.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(BOTH FROM fp.""Codigo"")) = LOWER(TRIM(BOTH FROM @Codigo))
                  AND (@ExcluirId IS NULL OR fp.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Codigo = codigo, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> EstaUsadaEnCotizacionAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return false;

        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Cotizacion"" c
                WHERE c.""FormaPagoId"" = @IdFormaPago
                  AND c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { IdFormaPago = idFormaPago, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(FormaPagoInsertRow row, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return 0;

        const string sql = @"
            INSERT INTO public.""FormaPago"" (
                ""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"", ""Tipo"",
                ""DiasVencimiento"", ""PorcentajeAnticipo"", ""NumeroCuotas"", ""IntervaloDiasCuotas"",
                ""TextoPlantilla"", ""Orden"", ""bEsFormaSistema"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Nombre, @Descripcion, @Tipo,
                @DiasVencimiento, @PorcentajeAnticipo, @NumeroCuotas, @IntervaloDiasCuotas,
                @TextoPlantilla, @Orden, 0, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(FormaPagoUpdateRow row, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return 0;

        const string sql = @"
            UPDATE public.""FormaPago""
            SET ""Nombre"" = @Nombre,
                ""Descripcion"" = @Descripcion,
                ""Tipo"" = @Tipo,
                ""DiasVencimiento"" = @DiasVencimiento,
                ""PorcentajeAnticipo"" = @PorcentajeAnticipo,
                ""NumeroCuotas"" = @NumeroCuotas,
                ""IntervaloDiasCuotas"" = @IntervaloDiasCuotas,
                ""TextoPlantilla"" = @TextoPlantilla,
                ""Orden"" = @Orden,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idFormaPago, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        if (!await SoportaTablaAsync(cancellationToken).ConfigureAwait(false))
            return 0;

        const string sql = @"
            UPDATE public.""FormaPago""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idFormaPago, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}