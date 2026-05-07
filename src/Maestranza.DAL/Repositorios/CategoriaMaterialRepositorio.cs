using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class CategoriaMaterialRepositorio : ICategoriaMaterialRepositorio
{
    private readonly IDbSession _session;

    public CategoriaMaterialRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<CategoriaMaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCategoria,
                c.""Nombre"",
                c.""Codigo"",
                c.""CategoriaPadreId"",
                padre.""Nombre"" AS CategoriaPadreNombre,
                (SELECT COUNT(*) FROM public.""Material"" m
                  WHERE m.""CategoriaId"" = c.""Id""
                    AND m.""TenantId"" = c.""TenantId""
                    AND COALESCE(m.""bHabilitado"", 1) = 1) AS CantidadMateriales,
                (SELECT COUNT(*) FROM public.""CategoriaMaterial"" h
                  WHERE h.""CategoriaPadreId"" = c.""Id""
                    AND h.""TenantId"" = c.""TenantId""
                    AND COALESCE(h.""bHabilitado"", 1) = 1) AS CantidadSubcategorias
            FROM public.""CategoriaMaterial"" c
            LEFT JOIN public.""CategoriaMaterial"" padre
                   ON padre.""Id"" = c.""CategoriaPadreId""
                  AND padre.""TenantId"" = c.""TenantId""
                  AND COALESCE(padre.""bHabilitado"", 1) = 1
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<CategoriaMaterialListaItemDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);

        return rows.ToList();
    }

    public async Task<CategoriaMaterialDetalleDto?> ObtenerPorTenantAsync(long idCategoria, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCategoria,
                c.""Nombre"",
                c.""Codigo"",
                c.""Descripcion"",
                c.""CategoriaPadreId"",
                padre.""Nombre"" AS CategoriaPadreNombre
            FROM public.""CategoriaMaterial"" c
            LEFT JOIN public.""CategoriaMaterial"" padre
                   ON padre.""Id"" = c.""CategoriaPadreId""
                  AND padre.""TenantId"" = c.""TenantId""
                  AND COALESCE(padre.""bHabilitado"", 1) = 1
            WHERE c.""Id"" = @Id
              AND c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<CategoriaMaterialDetalleDto>(
            sql,
            new { Id = idCategoria, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? categoriaPadreId, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""CategoriaMaterial"" c
                WHERE c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(c.""Nombre"")) = @Nombre
                  AND COALESCE(c.""CategoriaPadreId"", 0) = COALESCE(@CategoriaPadreId, 0)
                  AND (@ExcluirId IS NULL OR c.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombreNormalizado, CategoriaPadreId = categoriaPadreId, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> TieneMaterialesAsociadosAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Material"" m
                WHERE m.""CategoriaId"" = @CategoriaId
                  AND m.""TenantId"" = @TenantId
                  AND COALESCE(m.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { CategoriaId = categoriaId, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> TieneSubcategoriasAsync(long categoriaId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""CategoriaMaterial"" h
                WHERE h.""CategoriaPadreId"" = @CategoriaId
                  AND h.""TenantId"" = @TenantId
                  AND COALESCE(h.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { CategoriaId = categoriaId, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(CategoriaMaterialInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""CategoriaMaterial"" (
                ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""CategoriaPadreId"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Codigo, @Descripcion, @CategoriaPadreId,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(CategoriaMaterialUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""CategoriaMaterial""
            SET ""Nombre"" = @Nombre,
                ""Codigo"" = @Codigo,
                ""Descripcion"" = @Descripcion,
                ""CategoriaPadreId"" = @CategoriaPadreId,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long categoriaId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""CategoriaMaterial""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @CategoriaId
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { CategoriaId = categoriaId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }
}
