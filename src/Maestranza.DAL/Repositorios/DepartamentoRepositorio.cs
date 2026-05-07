using Dapper;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class DepartamentoRepositorio : IDepartamentoRepositorio
{
    private readonly IDbSession _session;

    public DepartamentoRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<DepartamentoListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS IdDepartamento,
                d.""Codigo"" AS Codigo,
                d.""Nombre"" AS Nombre,
                d.""Descripcion"" AS Descripcion,
                d.""JefeDepartamentoId"" AS JefeDepartamentoId,
                u.""NombreCompleto"" AS JefeDepartamentoNombre
            FROM public.""Departamento"" d
            LEFT JOIN public.""Usuario"" u ON u.""Id"" = d.""JefeDepartamentoId"" AND COALESCE(u.""bHabilitado"", 1) = 1
            WHERE d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1
            ORDER BY d.""Nombre"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<DepartamentoListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<DepartamentoListaItemDto?> ObtenerPorTenantAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS IdDepartamento,
                d.""Codigo"" AS Codigo,
                d.""Nombre"" AS Nombre,
                d.""Descripcion"" AS Descripcion,
                d.""JefeDepartamentoId"" AS JefeDepartamentoId,
                u.""NombreCompleto"" AS JefeDepartamentoNombre
            FROM public.""Departamento"" d
            LEFT JOIN public.""Usuario"" u ON u.""Id"" = d.""JefeDepartamentoId"" AND COALESCE(u.""bHabilitado"", 1) = 1
            WHERE d.""Id"" = @Id
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<DepartamentoListaItemDto>(
            sql,
            new { Id = idDepartamento, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Departamento"" d
                WHERE d.""TenantId"" = @TenantId
                  AND COALESCE(d.""bHabilitado"", 1) = 1
                  AND d.""Nombre"" = @Nombre
                  AND (@ExcluirId IS NULL OR d.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombre, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCodigoOtroAsync(long tenantId, string codigo, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Departamento"" d
                WHERE d.""TenantId"" = @TenantId
                  AND COALESCE(d.""bHabilitado"", 1) = 1
                  AND d.""Codigo"" = @Codigo
                  AND (@ExcluirId IS NULL OR d.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Codigo = codigo, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> EstaUsadoPorUsuarioDepartamentoAsync(long idDepartamento, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""UsuarioDepartamento"" ud
                WHERE ud.""TenantId"" = @TenantId
                  AND ud.""DepartamentoId"" = @Id
                  AND COALESCE(ud.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(sql, new { Id = idDepartamento, TenantId = tenantId }, _session.Transaction);
    }

    public async Task<long> InsertarAsync(DepartamentoInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Departamento"" (
                ""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"",
                ""JefeDepartamentoId"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Nombre, @Descripcion,
                @JefeDepartamentoId, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(DepartamentoUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Departamento""
            SET ""Codigo"" = @Codigo,
                ""Nombre"" = @Nombre,
                ""Descripcion"" = @Descripcion,
                ""JefeDepartamentoId"" = @JefeDepartamentoId,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idDepartamento, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Departamento""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, new { Id = idDepartamento, TenantId = tenantId, Usuario = usuarioModificacion }, _session.Transaction);
    }
}
