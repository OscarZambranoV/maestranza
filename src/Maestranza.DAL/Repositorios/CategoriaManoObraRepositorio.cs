using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class CategoriaManoObraRepositorio : ICategoriaManoObraRepositorio
{
    private readonly IDbSession _session;

    public CategoriaManoObraRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<CategoriaManoObraListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCategoriaManoObra,
                c.""Nombre"",
                c.""Codigo"",
                c.""Descripcion"",
                c.""ModoPago"",
                c.""TarifaBase"",
                c.""Moneda"",
                (SELECT COUNT(*) FROM public.""LineaCotizacion"" l
                  WHERE l.""CategoriaManoObraId"" = c.""Id""
                    AND l.""TenantId"" = c.""TenantId""
                    AND COALESCE(l.""bHabilitado"", 1) = 1) AS CantidadLineasCotizacion,
                (SELECT COUNT(*) FROM public.""LineaChangeOrder"" l
                  WHERE l.""CategoriaManoObraId"" = c.""Id""
                    AND l.""TenantId"" = c.""TenantId""
                    AND COALESCE(l.""bHabilitado"", 1) = 1) AS CantidadLineasChangeOrder,
                (SELECT COUNT(*) FROM public.""UsuarioCategoriaManoObra"" u
                  WHERE u.""CategoriaManoObraId"" = c.""Id""
                    AND u.""TenantId"" = c.""TenantId""
                    AND COALESCE(u.""bHabilitado"", 1) = 1) AS CantidadUsuarios,
                (SELECT COUNT(*) FROM public.""RecargoCategoriaManoObra"" r
                  WHERE r.""CategoriaManoObraId"" = c.""Id""
                    AND r.""TenantId"" = c.""TenantId""
                    AND COALESCE(r.""bHabilitado"", 1) = 1) AS CantidadRecargos
            FROM public.""CategoriaManoObra"" c
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<CategoriaManoObraListaItemDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);

        return rows.ToList();
    }

    public async Task<CategoriaManoObraDetalleDto?> ObtenerPorTenantAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCategoriaManoObra,
                c.""Nombre"",
                c.""Codigo"",
                c.""Descripcion"",
                c.""ModoPago"",
                c.""TarifaBase"",
                c.""Moneda""
            FROM public.""CategoriaManoObra"" c
            WHERE c.""Id"" = @Id
              AND c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<CategoriaManoObraDetalleDto>(
            sql,
            new { Id = idCategoriaManoObra, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""CategoriaManoObra"" c
                WHERE c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(c.""Nombre"")) = @Nombre
                  AND (@ExcluirId IS NULL OR c.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombreNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigoNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""CategoriaManoObra"" c
                WHERE c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(c.""Codigo"")) = @Codigo
                  AND (@ExcluirId IS NULL OR c.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Codigo = codigoNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> TieneUsoAsync(long idCategoriaManoObra, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1 FROM public.""LineaCotizacion"" l
                WHERE l.""CategoriaManoObraId"" = @Id
                  AND l.""TenantId"" = @TenantId
                  AND COALESCE(l.""bHabilitado"", 1) = 1
                UNION ALL
                SELECT 1 FROM public.""LineaChangeOrder"" l
                WHERE l.""CategoriaManoObraId"" = @Id
                  AND l.""TenantId"" = @TenantId
                  AND COALESCE(l.""bHabilitado"", 1) = 1
                UNION ALL
                SELECT 1 FROM public.""UsuarioCategoriaManoObra"" u
                WHERE u.""CategoriaManoObraId"" = @Id
                  AND u.""TenantId"" = @TenantId
                  AND COALESCE(u.""bHabilitado"", 1) = 1
                UNION ALL
                SELECT 1 FROM public.""RecargoCategoriaManoObra"" r
                WHERE r.""CategoriaManoObraId"" = @Id
                  AND r.""TenantId"" = @TenantId
                  AND COALESCE(r.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { Id = idCategoriaManoObra, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(CategoriaManoObraInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""CategoriaManoObra"" (
                ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""ModoPago"",
                ""TarifaBase"", ""Moneda"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Codigo, @Descripcion, @ModoPago,
                @TarifaBase, @Moneda, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(CategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""CategoriaManoObra""
            SET ""Nombre"" = @Nombre,
                ""Codigo"" = @Codigo,
                ""Descripcion"" = @Descripcion,
                ""ModoPago"" = @ModoPago,
                ""TarifaBase"" = @TarifaBase,
                ""Moneda"" = @Moneda,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idCategoriaManoObra, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""CategoriaManoObra""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { Id = idCategoriaManoObra, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }
}
