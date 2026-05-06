using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class OrigenOportunidadRepositorio : IOrigenOportunidadRepositorio
{
    private readonly IDbSession _session;

    public OrigenOportunidadRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<OrigenOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                o.""Id"" AS IdOrigen,
                o.""Nombre"" AS Nombre,
                o.""Descripcion"" AS Descripcion
            FROM public.""OrigenOportunidad"" o
            WHERE o.""TenantId"" = @TenantId
              AND COALESCE(o.""bHabilitado"", 1) = 1
            ORDER BY o.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<OrigenOportunidadListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<OrigenOportunidadListaItemDto?> ObtenerPorTenantAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                o.""Id"" AS IdOrigen,
                o.""Nombre"" AS Nombre,
                o.""Descripcion"" AS Descripcion
            FROM public.""OrigenOportunidad"" o
            WHERE o.""Id"" = @Id
              AND o.""TenantId"" = @TenantId
              AND COALESCE(o.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<OrigenOportunidadListaItemDto>(
            sql,
            new { Id = idOrigen, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombreNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""OrigenOportunidad"" o
                WHERE o.""TenantId"" = @TenantId
                  AND COALESCE(o.""bHabilitado"", 1) = 1
                  AND lower(trim(o.""Nombre"")) = @Nombre
                  AND (@ExcluirId IS NULL OR o.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombreNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> EstaUsadoPorOportunidadAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Oportunidad"" op
                WHERE op.""TenantId"" = @TenantId
                  AND op.""OrigenOportunidadId"" = @Id
                  AND COALESCE(op.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(sql, new { Id = idOrigen, TenantId = tenantId }, _session.Transaction);
    }

    public async Task<long> InsertarAsync(OrigenOportunidadInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""OrigenOportunidad"" (
                ""TenantId"", ""Nombre"", ""Descripcion"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Nombre, @Descripcion,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(OrigenOportunidadUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""OrigenOportunidad""
            SET ""Nombre"" = @Nombre,
                ""Descripcion"" = @Descripcion,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idOrigen, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""OrigenOportunidad""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idOrigen, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}
