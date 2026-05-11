using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class GiroRepositorio : IGiroRepositorio
{
    private readonly IDbSession _session;
    private bool? _giroTieneFavoritos;

    public GiroRepositorio(IDbSession session)
    {
        _session = session;
    }

    private async Task<bool> GiroTieneFavoritosAsync()
    {
        if (_giroTieneFavoritos.HasValue)
        {
            return _giroTieneFavoritos.Value;
        }

        var tieneFavorito = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                _session.Connection,
                _session.Transaction,
                "Giro",
                "bFavorito")
            .ConfigureAwait(false);

        var tieneOrdenFavorito = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                _session.Connection,
                _session.Transaction,
                "Giro",
                "OrdenFavorito")
            .ConfigureAwait(false);

        _giroTieneFavoritos = tieneFavorito && tieneOrdenFavorito;
        return _giroTieneFavoritos.Value;
    }

    public async Task<IReadOnlyList<GiroListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        var tieneFavoritos = await GiroTieneFavoritosAsync().ConfigureAwait(false);
        var sql = tieneFavoritos
            ? @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden,
                COALESCE(g.""bFavorito"", 0) = 1 AS EsFavorito,
                COALESCE(g.""OrdenFavorito"", 0)::int AS OrdenFavorito
            FROM public.""Giro"" g
            WHERE g.""TenantId"" = @TenantId
              AND COALESCE(g.""bHabilitado"", 1) = 1
            ORDER BY
                COALESCE(g.""bFavorito"", 0) DESC,
                CASE WHEN COALESCE(g.""bFavorito"", 0) = 1 THEN COALESCE(g.""OrdenFavorito"", 0) ELSE 0 END,
                COALESCE(g.""Orden"", 0),
                g.""Nombre"" ASC"
            : @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden,
                false AS EsFavorito,
                0::int AS OrdenFavorito
            FROM public.""Giro"" g
            WHERE g.""TenantId"" = @TenantId
              AND COALESCE(g.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(g.""Orden"", 0), g.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<GiroListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<GiroListaItemDto?> ObtenerPorTenantAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default)
    {
        var tieneFavoritos = await GiroTieneFavoritosAsync().ConfigureAwait(false);
        var sql = tieneFavoritos
            ? @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden,
                COALESCE(g.""bFavorito"", 0) = 1 AS EsFavorito,
                COALESCE(g.""OrdenFavorito"", 0)::int AS OrdenFavorito
            FROM public.""Giro"" g
            WHERE g.""Id"" = @Id
              AND g.""TenantId"" = @TenantId
              AND COALESCE(g.""bHabilitado"", 1) = 1"
            : @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden,
                false AS EsFavorito,
                0::int AS OrdenFavorito
            FROM public.""Giro"" g
            WHERE g.""Id"" = @Id
              AND g.""TenantId"" = @TenantId
              AND COALESCE(g.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<GiroListaItemDto>(
            sql,
            new { Id = idGiro, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Giro"" g
                WHERE g.""TenantId"" = @TenantId
                  AND COALESCE(g.""bHabilitado"", 1) = 1
                  AND lower(trim(g.""Nombre"")) = @Nombre
                  AND (@ExcluirId IS NULL OR g.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombreNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> ExisteActivoAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Giro"" g
                WHERE g.""Id"" = @Id
                  AND g.""TenantId"" = @TenantId
                  AND COALESCE(g.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(sql, new { Id = idGiro, TenantId = tenantId }, _session.Transaction);
    }

    public async Task<bool> EstaUsadoPorProveedorAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Proveedor"" p
                WHERE p.""TenantId"" = @TenantId
                  AND p.""GiroId"" = @Id
                  AND COALESCE(p.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(sql, new { Id = idGiro, TenantId = tenantId }, _session.Transaction);
    }

    public async Task<long> InsertarAsync(GiroInsertRow row, CancellationToken cancellationToken = default)
    {
        var tieneFavoritos = await GiroTieneFavoritosAsync().ConfigureAwait(false);
        if (!tieneFavoritos)
        {
            const string sqlSinFavoritos = @"
            INSERT INTO public.""Giro"" (
                ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""Orden"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Codigo, @Descripcion, @Orden,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

            var cnSinFavoritos = _session.Connection;
            return await cnSinFavoritos.ExecuteScalarAsync<long>(sqlSinFavoritos, row, _session.Transaction);
        }

        const string sql = @"
            INSERT INTO public.""Giro"" (
                ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""Orden"",
                ""bFavorito"", ""OrdenFavorito"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Codigo, @Descripcion, @Orden,
                @EsFavoritoSmallint, @OrdenFavorito, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(
            sql,
            new
            {
                row.TenantId,
                row.Nombre,
                row.Codigo,
                row.Descripcion,
                row.Orden,
                EsFavoritoSmallint = row.EsFavorito ? 1 : 0,
                row.OrdenFavorito,
                row.UsuarioCreacion
            },
            _session.Transaction);
    }

    public async Task<int> ActualizarAsync(GiroUpdateRow row, CancellationToken cancellationToken = default)
    {
        var tieneFavoritos = await GiroTieneFavoritosAsync().ConfigureAwait(false);
        if (!tieneFavoritos)
        {
            const string sqlSinFavoritos = @"
            UPDATE public.""Giro""
            SET ""Nombre"" = @Nombre,
                ""Codigo"" = @Codigo,
                ""Descripcion"" = @Descripcion,
                ""Orden"" = @Orden,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

            var cnSinFavoritos = _session.Connection;
            return await cnSinFavoritos.ExecuteAsync(sqlSinFavoritos, row, _session.Transaction);
        }

        const string sql = @"
            UPDATE public.""Giro""
            SET ""Nombre"" = @Nombre,
                ""Codigo"" = @Codigo,
                ""Descripcion"" = @Descripcion,
                ""Orden"" = @Orden,
                ""bFavorito"" = @EsFavoritoSmallint,
                ""OrdenFavorito"" = @OrdenFavorito,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new
            {
                row.Id,
                row.TenantId,
                row.Nombre,
                row.Codigo,
                row.Descripcion,
                row.Orden,
                EsFavoritoSmallint = row.EsFavorito ? 1 : 0,
                row.OrdenFavorito,
                row.UsuarioModificacion
            },
            _session.Transaction);
    }

    public async Task<int> ActualizarFavoritoAsync(GiroFavoritoUpdateRow row, CancellationToken cancellationToken = default)
    {
        if (!await GiroTieneFavoritosAsync().ConfigureAwait(false))
        {
            return 0;
        }

        const string sql = @"
            UPDATE public.""Giro""
            SET ""bFavorito"" = @EsFavoritoSmallint,
                ""OrdenFavorito"" = @OrdenFavorito,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new
            {
                row.Id,
                row.TenantId,
                EsFavoritoSmallint = row.EsFavorito ? 1 : 0,
                row.OrdenFavorito,
                row.UsuarioModificacion
            },
            _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idGiro, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Giro""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idGiro, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}
