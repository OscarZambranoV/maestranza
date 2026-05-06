using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class EstadoOportunidadRepositorio : IEstadoOportunidadRepositorio
{
    private readonly IDbSession _session;

    public EstadoOportunidadRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                e.""Id"" AS IdEstado,
                e.""Codigo"" AS Codigo,
                e.""Nombre"" AS Nombre,
                COALESCE(e.""Orden"", 0)::int AS Orden,
                COALESCE(e.""bEsEstadoSistema"", 0)::int = 1 AS bEsEstadoSistema,
                COALESCE(e.""bEsEstadoFinal"", 0)::int = 1 AS bEsEstadoFinal,
                e.""Color"" AS Color
            FROM public.""EstadoOportunidad"" e
            WHERE e.""TenantId"" = @TenantId
              AND COALESCE(e.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(e.""Orden"", 0), e.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<EstadoOportunidadListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<EstadoOportunidadListaItemDto?> ObtenerPorTenantAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                e.""Id"" AS IdEstado,
                e.""Codigo"" AS Codigo,
                e.""Nombre"" AS Nombre,
                COALESCE(e.""Orden"", 0)::int AS Orden,
                COALESCE(e.""bEsEstadoSistema"", 0)::int = 1 AS bEsEstadoSistema,
                COALESCE(e.""bEsEstadoFinal"", 0)::int = 1 AS bEsEstadoFinal,
                e.""Color"" AS Color
            FROM public.""EstadoOportunidad"" e
            WHERE e.""Id"" = @Id
              AND e.""TenantId"" = @TenantId
              AND COALESCE(e.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<EstadoOportunidadListaItemDto>(
            sql,
            new { Id = idEstado, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""EstadoOportunidad"" e
                WHERE e.""TenantId"" = @TenantId
                  AND COALESCE(e.""bHabilitado"", 1) = 1
                  AND e.""Codigo"" = @Codigo
                  AND (@ExcluirId IS NULL OR e.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Codigo = codigo, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> EstaUsadoPorOportunidadAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Oportunidad"" op
                WHERE op.""TenantId"" = @TenantId
                  AND op.""EstadoOportunidadId"" = @Id
                  AND COALESCE(op.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(sql, new { Id = idEstado, TenantId = tenantId }, _session.Transaction);
    }

    public async Task<long> InsertarAsync(EstadoOportunidadInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""EstadoOportunidad"" (
                ""TenantId"", ""Codigo"", ""Nombre"", ""Orden"",
                ""bEsEstadoSistema"", ""bEsEstadoFinal"", ""Color"", ""Descripcion"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Nombre, @Orden,
                @bEsEstadoSistema, @bEsEstadoFinal, @Color, @Descripcion,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(EstadoOportunidadUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""EstadoOportunidad""
            SET ""Nombre"" = @Nombre,
                ""Orden"" = @Orden,
                ""bEsEstadoFinal"" = @bEsEstadoFinal,
                ""Color"" = @Color,
                ""Descripcion"" = @Descripcion,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idEstado, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""EstadoOportunidad""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idEstado, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}
