using Dapper;
using Maestranza.Compartido.Proyecto;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class AprobacionOportunidadRepositorio : IAprobacionOportunidadRepositorio
{
    private readonly IDbSession _session;

    public AprobacionOportunidadRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<EtapaAprobacionOportunidadDto>> ListarEtapasAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                e.""Id"" AS IdEtapa,
                e.""Orden"" AS Orden,
                e.""DepartamentoId"" AS DepartamentoId,
                d.""Nombre"" AS Departamento,
                jefe.""NombreCompleto"" AS JefeDepartamento,
                e.""RolRequeridoId"" AS RolRequeridoId,
                r.""Nombre"" AS RolRequerido,
                COALESCE(e.""bEsObligatoria"", 1)::int = 1 AS bEsObligatoria,
                e.""PlazoMaxHoras"" AS PlazoMaxHoras
            FROM public.""EtapaAprobacionPlantilla"" e
            INNER JOIN public.""Departamento"" d ON d.""Id"" = e.""DepartamentoId""
            LEFT JOIN public.""Usuario"" jefe ON jefe.""Id"" = d.""JefeDepartamentoId""
            LEFT JOIN public.""Rol"" r ON r.""Id"" = e.""RolRequeridoId""
            WHERE e.""TenantId"" = @TenantId
              AND COALESCE(e.""bHabilitado"", 1) = 1
            ORDER BY e.""Orden"", e.""Id""";

        var rows = await _session.Connection.QueryAsync<EtapaAprobacionOportunidadDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<EtapaAprobacionOportunidadDto?> ObtenerEtapaAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                e.""Id"" AS IdEtapa,
                e.""Orden"" AS Orden,
                e.""DepartamentoId"" AS DepartamentoId,
                d.""Nombre"" AS Departamento,
                jefe.""NombreCompleto"" AS JefeDepartamento,
                e.""RolRequeridoId"" AS RolRequeridoId,
                r.""Nombre"" AS RolRequerido,
                COALESCE(e.""bEsObligatoria"", 1)::int = 1 AS bEsObligatoria,
                e.""PlazoMaxHoras"" AS PlazoMaxHoras
            FROM public.""EtapaAprobacionPlantilla"" e
            INNER JOIN public.""Departamento"" d ON d.""Id"" = e.""DepartamentoId""
            LEFT JOIN public.""Usuario"" jefe ON jefe.""Id"" = d.""JefeDepartamentoId""
            LEFT JOIN public.""Rol"" r ON r.""Id"" = e.""RolRequeridoId""
            WHERE e.""TenantId"" = @TenantId
              AND e.""Id"" = @Id
              AND COALESCE(e.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<EtapaAprobacionOportunidadDto>(
            sql,
            new { TenantId = tenantId, Id = idEtapa },
            _session.Transaction);
    }

    public async Task<IReadOnlyList<DepartamentoSelectorDto>> ListarDepartamentosAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS Id,
                d.""Nombre"" AS Nombre,
                d.""Codigo"" AS Codigo,
                jefe.""NombreCompleto"" AS JefeDepartamento
            FROM public.""Departamento"" d
            LEFT JOIN public.""Usuario"" jefe ON jefe.""Id"" = d.""JefeDepartamentoId""
            WHERE d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1
            ORDER BY d.""Nombre""";

        var rows = await _session.Connection.QueryAsync<DepartamentoSelectorDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<RolSelectorDto>> ListarRolesAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT r.""Id"" AS Id, r.""Nombre"" AS Nombre, r.""Codigo"" AS Codigo
            FROM public.""Rol"" r
            WHERE r.""TenantId"" = @TenantId
              AND COALESCE(r.""bHabilitado"", 1) = 1
            ORDER BY r.""Nombre""";

        var rows = await _session.Connection.QueryAsync<RolSelectorDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public Task<bool> ExisteDepartamentoAsync(long tenantId, long departamentoId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""Departamento"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, departamentoId);

    public Task<bool> ExisteRolAsync(long tenantId, long rolId, CancellationToken cancellationToken = default) =>
        ExisteAsync(@"SELECT EXISTS (SELECT 1 FROM public.""Rol"" WHERE ""TenantId"" = @TenantId AND ""Id"" = @Id AND COALESCE(""bHabilitado"", 1) = 1)", tenantId, rolId);

    public async Task<bool> ExisteOrdenOtroAsync(long tenantId, int orden, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""EtapaAprobacionPlantilla""
                WHERE ""TenantId"" = @TenantId
                  AND ""Orden"" = @Orden
                  AND COALESCE(""bHabilitado"", 1) = 1
                  AND (@ExcluirId IS NULL OR ""Id"" <> @ExcluirId)
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Orden = orden, ExcluirId = excluirId },
            _session.Transaction);
    }

    public Task<bool> EstaUsadaEnFlujoAsync(long tenantId, long idEtapa, CancellationToken cancellationToken = default) =>
        Task.FromResult(false);

    public async Task<long> InsertarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""EtapaAprobacionPlantilla"" (
                ""TenantId"", ""Orden"", ""DepartamentoId"", ""RolRequeridoId"",
                ""bEsObligatoria"", ""PlazoMaxHoras"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Orden, @DepartamentoId, @RolRequeridoId,
                @bEsObligatoria, @PlazoMaxHoras, 1, @UsuarioAccion
            )
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(sql, Normalizar(p), _session.Transaction);
    }

    public async Task<int> ActualizarEtapaAsync(EtapaAprobacionOportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""EtapaAprobacionPlantilla""
            SET ""Orden"" = @Orden,
                ""DepartamentoId"" = @DepartamentoId,
                ""RolRequeridoId"" = @RolRequeridoId,
                ""bEsObligatoria"" = @bEsObligatoria,
                ""PlazoMaxHoras"" = @PlazoMaxHoras,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @IdEtapa
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(sql, Normalizar(p), _session.Transaction);
    }

    public async Task<int> EliminarEtapaAsync(long tenantId, long idEtapa, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""EtapaAprobacionPlantilla""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioAccion
            WHERE ""TenantId"" = @TenantId
              AND ""Id"" = @IdEtapa
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { TenantId = tenantId, IdEtapa = idEtapa, UsuarioAccion = usuarioAccion },
            _session.Transaction);
    }

    private Task<bool> ExisteAsync(string sql, long tenantId, long id) =>
        _session.Connection.QuerySingleAsync<bool>(sql, new { TenantId = tenantId, Id = id }, _session.Transaction);

    private static object Normalizar(EtapaAprobacionOportunidadGuardarParametros p) => new
    {
        p.IdEtapa,
        p.TenantId,
        p.UsuarioAccion,
        p.Orden,
        p.DepartamentoId,
        RolRequeridoId = p.RolRequeridoId.GetValueOrDefault() <= 0 ? null : p.RolRequeridoId,
        bEsObligatoria = p.bEsObligatoria ? 1 : 0,
        p.PlazoMaxHoras
    };
}
