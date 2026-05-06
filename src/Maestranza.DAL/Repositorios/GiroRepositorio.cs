using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class GiroRepositorio : IGiroRepositorio
{
    private readonly IDbSession _session;

    public GiroRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<GiroListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden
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
        const string sql = @"
            SELECT
                g.""Id"" AS IdGiro,
                g.""Nombre"" AS Nombre,
                g.""Codigo"" AS Codigo,
                g.""Descripcion"" AS Descripcion,
                COALESCE(g.""Orden"", 0)::int AS Orden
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
        const string sql = @"
            INSERT INTO public.""Giro"" (
                ""TenantId"", ""Nombre"", ""Codigo"", ""Descripcion"", ""Orden"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Codigo, @Descripcion, @Orden,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(GiroUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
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

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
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
