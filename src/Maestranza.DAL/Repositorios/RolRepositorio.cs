using Dapper;
using Maestranza.Compartido.Repositorios;
using Maestranza.Compartido.Roles;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class RolRepositorio : IRolRepositorio
{
    private readonly IDbSession _session;

    public RolRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<RolListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.""Id"" AS IdRol,
                COALESCE(r.""Codigo"", '') AS Codigo,
                r.""Nombre"" AS Nombre,
                r.""Descripcion"" AS Descripcion,
                COALESCE(r.""bEsAdminTenant"", 0) AS EsAdminTenant,
                COALESCE(r.""bEsRolSistema"", 0) AS EsRolSistema,
                COALESCE(r.""bHabilitado"", 1) AS Activo,
                (COUNT(DISTINCT rp.""PermisoId"") FILTER (WHERE p.""Id"" IS NOT NULL))::int AS TotalPermisos,
                (COUNT(DISTINCT rp.""PermisoId"") FILTER (WHERE p.""Id"" IS NOT NULL AND rp.""Scope"" = 'own'))::int AS TotalScopeOwn,
                (COUNT(DISTINCT rp.""PermisoId"") FILTER (WHERE p.""Id"" IS NOT NULL AND rp.""Scope"" = 'department'))::int AS TotalScopeDepartment,
                (COUNT(DISTINCT rp.""PermisoId"") FILTER (WHERE p.""Id"" IS NOT NULL AND rp.""Scope"" = 'tenant'))::int AS TotalScopeTenant,
                r.""FechaCreacion"" AS FechaCreacion
            FROM public.""Rol"" r
            LEFT JOIN public.""RolPermiso"" rp
                ON rp.""RolId"" = r.""Id""
               AND rp.""TenantId"" = r.""TenantId""
               AND COALESCE(rp.""bHabilitado"", 1) = 1
            LEFT JOIN public.""Permiso"" p
                ON p.""Id"" = rp.""PermisoId""
               AND COALESCE(p.""bHabilitado"", 1) = 1
            WHERE r.""TenantId"" = @TenantId
              AND COALESCE(r.""bHabilitado"", 1) = 1
            GROUP BY r.""Id"", r.""Codigo"", r.""Nombre"", r.""Descripcion"", r.""bEsAdminTenant"",
                     r.""bEsRolSistema"", r.""bHabilitado"", r.""FechaCreacion""
            ORDER BY r.""Nombre"", r.""Id""";

        var rows = await _session.Connection.QueryAsync<RolListaItemDto>(sql, new { TenantId = tenantId }, _session.Transaction);
        return rows.ToList();
    }

    public async Task<RolDetalleDto?> ObtenerPorTenantAsync(long idRol, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                r.""Id"" AS IdRol,
                r.""TenantId"" AS TenantId,
                COALESCE(r.""Codigo"", '') AS Codigo,
                r.""Nombre"" AS Nombre,
                r.""Descripcion"" AS Descripcion,
                COALESCE(r.""bEsAdminTenant"", 0) AS EsAdminTenant,
                COALESCE(r.""bEsRolSistema"", 0) AS EsRolSistema,
                COALESCE(r.""bHabilitado"", 1) AS Activo,
                r.""FechaCreacion"" AS FechaCreacion
            FROM public.""Rol"" r
            WHERE r.""Id"" = @Id
              AND r.""TenantId"" = @TenantId
              AND COALESCE(r.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<RolDetalleDto>(
            sql,
            new { Id = idRol, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteNombreOtroAsync(long tenantId, string nombre, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Rol"" r
                WHERE r.""TenantId"" = @TenantId
                  AND COALESCE(r.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(r.""Nombre"")) = LOWER(TRIM(@Nombre))
                  AND (@ExcluirId IS NULL OR r.""Id"" <> @ExcluirId)
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Nombre = nombre, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> EstaUsadoPorUsuarioRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""UsuarioRol"" ur
                WHERE ur.""TenantId"" = @TenantId
                  AND ur.""RolId"" = @IdRol
                  AND COALESCE(ur.""bHabilitado"", 1) = 1
            )";

        return await _session.Connection.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, IdRol = idRol },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(RolInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Rol"" (
                ""TenantId"", ""Codigo"", ""Nombre"", ""Descripcion"",
                ""bEsAdminTenant"", ""bEsRolSistema"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Nombre, @Descripcion,
                @EsAdminTenant, 0, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        return await _session.Connection.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(RolUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Rol""
            SET ""Codigo"" = @Codigo,
                ""Nombre"" = @Nombre,
                ""Descripcion"" = @Descripcion,
                ""bEsAdminTenant"" = @EsAdminTenant,
                ""bHabilitado"" = @Activo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Rol""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""Id"" = @IdRol
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { IdRol = idRol, TenantId = tenantId, Usuario = usuarioModificacion },
            _session.Transaction);
    }

    public async Task<IReadOnlyList<RolPermisoDto>> ListarPermisosPorRolAsync(long idRol, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"" AS IdPermiso,
                p.""Codigo"" AS Codigo,
                p.""Recurso"" AS Recurso,
                p.""Accion"" AS Accion,
                p.""Descripcion"" AS Descripcion,
                CASE WHEN rp.""Id"" IS NULL THEN 0 ELSE 1 END AS Asignado,
                COALESCE(rp.""Scope"", 'tenant') AS Scope
            FROM public.""Permiso"" p
            LEFT JOIN LATERAL (
                SELECT rp.""Id"", rp.""Scope""
                FROM public.""RolPermiso"" rp
                WHERE rp.""TenantId"" = @TenantId
                  AND rp.""RolId"" = @IdRol
                  AND rp.""PermisoId"" = p.""Id""
                  AND COALESCE(rp.""bHabilitado"", 1) = 1
                ORDER BY
                    CASE rp.""Scope""
                        WHEN 'tenant' THEN 3
                        WHEN 'department' THEN 2
                        WHEN 'own' THEN 1
                        ELSE 0
                    END DESC,
                    rp.""Id"" DESC
                LIMIT 1
            ) rp ON TRUE
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
              AND EXISTS (
                  SELECT 1
                  FROM public.""Rol"" r
                  WHERE r.""Id"" = @IdRol
                    AND r.""TenantId"" = @TenantId
                    AND COALESCE(r.""bHabilitado"", 1) = 1
              )
            ORDER BY LOWER(TRIM(p.""Recurso"")), LOWER(TRIM(p.""Accion"")), LOWER(TRIM(p.""Codigo"")), p.""Id""";

        var rows = await _session.Connection.QueryAsync<RolPermisoDto>(
            sql,
            new { IdRol = idRol, TenantId = tenantId },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<int> DeshabilitarPermisosRolAsync(long idRol, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""RolPermiso""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @Usuario
            WHERE ""TenantId"" = @TenantId
              AND ""RolId"" = @IdRol
              AND COALESCE(""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(
            sql,
            new { IdRol = idRol, TenantId = tenantId, Usuario = usuarioModificacion },
            _session.Transaction);
    }

    public async Task<int> InsertarPermisoRolAsync(RolPermisoInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""RolPermiso"" (
                ""TenantId"", ""RolId"", ""PermisoId"", ""Scope"", ""bHabilitado"", ""UsuarioCreacion""
            )
            SELECT
                @TenantId, @RolId, p.""Id"", @Scope, 1, @UsuarioCreacion
            FROM public.""Permiso"" p
            WHERE p.""Id"" = @PermisoId
              AND COALESCE(p.""bHabilitado"", 1) = 1";

        return await _session.Connection.ExecuteAsync(sql, row, _session.Transaction);
    }
}
