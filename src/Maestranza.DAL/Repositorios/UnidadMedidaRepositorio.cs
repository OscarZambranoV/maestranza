using Dapper;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class UnidadMedidaRepositorio : IUnidadMedidaRepositorio
{
    private readonly IDbSession _session;

    public UnidadMedidaRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<UnidadMedidaListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                u.""Id"" AS IdUnidadMedida,
                u.""Codigo"" AS Codigo,
                u.""Nombre"" AS Nombre,
                u.""Tipo"" AS Tipo,
                u.""Decimales"" AS Decimales
            FROM public.""UnidadMedida"" u
            WHERE u.""TenantId"" = @TenantId
              AND COALESCE(u.""bHabilitado"", 1) = 1
            ORDER BY u.""Codigo"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<UnidadMedidaListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<UnidadMedidaListaItemDto?> ObtenerPorTenantAsync(long idUnidadMedida, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                u.""Id"" AS IdUnidadMedida,
                u.""Codigo"" AS Codigo,
                u.""Nombre"" AS Nombre,
                u.""Tipo"" AS Tipo,
                u.""Decimales"" AS Decimales
            FROM public.""UnidadMedida"" u
            WHERE u.""Id"" = @Id
              AND u.""TenantId"" = @TenantId
              AND COALESCE(u.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<UnidadMedidaListaItemDto>(
            sql,
            new { Id = idUnidadMedida, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""UnidadMedida"" u
                WHERE u.""TenantId"" = @TenantId
                  AND COALESCE(u.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(BOTH FROM u.""Codigo"")) = LOWER(TRIM(BOTH FROM @Codigo))
                  AND (@ExcluirId IS NULL OR u.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Codigo = codigo, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(UnidadMedidaInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""UnidadMedida"" (
                ""TenantId"", ""Codigo"", ""Nombre"", ""Tipo"", ""Decimales"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Nombre, @Tipo, @Decimales,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(UnidadMedidaUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""UnidadMedida""
            SET ""Nombre"" = @Nombre,
                ""Tipo"" = @Tipo,
                ""Decimales"" = @Decimales,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idUnidadMedida, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""UnidadMedida""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idUnidadMedida, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}
