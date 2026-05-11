using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class RecargoCategoriaManoObraRepositorio : IRecargoCategoriaManoObraRepositorio
{
    private readonly IDbSession _session;

    public RecargoCategoriaManoObraRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<RecargoCategoriaManoObraListaItemDto>> ListarPorCategoriaAsync(long categoriaManoObraId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.""Id"" AS IdRecargo,
                r.""CategoriaManoObraId"" AS CategoriaManoObraId,
                r.""Nombre"" AS Nombre,
                r.""Porcentaje"" AS Porcentaje,
                r.""Descripcion"" AS Descripcion,
                r.""bEsAutomatico"" AS EsAutomatico
            FROM public.""RecargoCategoriaManoObra"" r
            WHERE r.""CategoriaManoObraId"" = @CategoriaManoObraId
              AND r.""TenantId"" = @TenantId
              AND COALESCE(r.""bHabilitado"", 1) = 1
            ORDER BY r.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<RecargoCategoriaManoObraListaItemDto>(sql, new { CategoriaManoObraId = categoriaManoObraId, TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<RecargoCategoriaManoObraListaItemDto?> ObtenerPorTenantAsync(long idRecargo, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.""Id"" AS IdRecargo,
                r.""CategoriaManoObraId"" AS CategoriaManoObraId,
                r.""Nombre"" AS Nombre,
                r.""Porcentaje"" AS Porcentaje,
                r.""Descripcion"" AS Descripcion,
                r.""bEsAutomatico"" AS EsAutomatico
            FROM public.""RecargoCategoriaManoObra"" r
            WHERE r.""Id"" = @Id
              AND r.""TenantId"" = @TenantId
              AND COALESCE(r.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<RecargoCategoriaManoObraListaItemDto>(
            sql,
            new { Id = idRecargo, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long categoriaManoObraId, long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""RecargoCategoriaManoObra"" r
                WHERE r.""CategoriaManoObraId"" = @CategoriaManoObraId
                  AND r.""TenantId"" = @TenantId
                  AND COALESCE(r.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(BOTH FROM r.""Nombre"")) = LOWER(TRIM(BOTH FROM @Nombre))
                  AND (@ExcluirId IS NULL OR r.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { CategoriaManoObraId = categoriaManoObraId, TenantId = tenantId, Nombre = nombreNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(RecargoCategoriaManoObraInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""RecargoCategoriaManoObra"" (
                ""TenantId"", ""CategoriaManoObraId"", ""Nombre"", ""Porcentaje"", ""Descripcion"",
                ""bEsAutomatico"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @CategoriaManoObraId, @Nombre, @Porcentaje, @Descripcion,
                @EsAutomatico, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(RecargoCategoriaManoObraUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""RecargoCategoriaManoObra""
            SET ""Nombre"" = @Nombre,
                ""Porcentaje"" = @Porcentaje,
                ""Descripcion"" = @Descripcion,
                ""bEsAutomatico"" = @EsAutomatico,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idRecargo, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""RecargoCategoriaManoObra""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idRecargo, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}