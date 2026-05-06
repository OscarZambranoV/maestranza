using System.Data;
using Dapper;
using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;
using Npgsql;

namespace Maestranza.DAL.Repositorios;

public sealed class AuthRepositorio : IAuthRepositorio
{
    private readonly IDbSession _session;

    public AuthRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<LoginAuthDto?> LoginAutenticarAsync(string email)
    {
        const string sql = @"
            SELECT
                u.""Id""::int                    AS IdUsuario,
                u.""NombreCompleto""             AS NombreCompleto,
                u.""Email""                      AS Email,
                COALESCE(u.""bDebeCambiarPassword"", 1) AS DebeCambiarPassword,
                u.""PasswordHash""                AS PasswordHash,
                COALESCE(u.""bEsSuperAdmin"", 0) AS EsSuperAdmin
            FROM public.""Usuario"" u
            WHERE LOWER(TRIM(u.""Email"")) = LOWER(TRIM(@Email))
              AND u.""EstadoUsuario"" = 'Activo'
              AND COALESCE(u.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<LoginAuthDto>(sql, new { Email = email }, _session.Transaction);
    }

    public async Task<IReadOnlyList<LoginEmpresaDto>> LoginEmpresasAsync(int idUsuario)
    {
        const string sql = @"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(t.""Slug"", '') AS Codigo,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS Nombre,
                t.""LogoUrl"" AS LogoUrl,
                CASE WHEN BOOL_OR(COALESCE(r.""bEsAdminTenant"", 0) = 1) THEN 1 ELSE 0 END AS EsAdminEmpresa,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 0) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo
            FROM public.""UsuarioRol"" ur
            INNER JOIN public.""Tenant"" t ON t.""Id"" = ur.""TenantId""
            INNER JOIN public.""Rol"" r ON r.""Id"" = ur.""RolId"" AND r.""TenantId"" = ur.""TenantId""
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
                    CASE
                        WHEN s.""Id"" IS NULL THEN 0
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 0
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND s.""FechaInicio"" <= CURRENT_TIMESTAMP
                             AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                            THEN 1
                        ELSE 0
                    END AS puede_operar,
                    CASE
                        WHEN s.""Id"" IS NULL THEN 'Sin suscripcion asignada al tenant.'
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 'Suscripcion deshabilitada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Servicio pausado, póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Servicio suspendido por falta de pago u otro incumplimiento; póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripción cancelada. Póngase en contacto con nubihost.cl.'
                        WHEN s.""FechaFin"" IS NOT NULL AND s.""FechaFin"" < CURRENT_TIMESTAMP THEN 'Suscripcion vencida.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND NOT (
                                 s.""FechaInicio"" <= CURRENT_TIMESTAMP
                                 AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                               )
                            THEN 'Suscripcion fuera de vigencia.'
                        ELSE NULL
                    END AS motivo_bloqueo
                FROM (
                    SELECT s.*,
                           ROW_NUMBER() OVER (ORDER BY s.""FechaInicio"" DESC NULLS LAST, s.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" s
                    WHERE s.""TenantId"" = t.""Id""
                      AND COALESCE(s.""bHabilitado"", 1) = 1
                ) s
                WHERE s.rn = 1
            ) st ON TRUE
            WHERE ur.""UsuarioId"" = @IdUsuario
              AND COALESCE(ur.""bHabilitado"", 1) = 1
              AND COALESCE(r.""bHabilitado"", 1) = 1
              AND COALESCE(t.""bHabilitado"", 1) = 1
            GROUP BY t.""Id"", t.""Slug"", t.""NombreFantasia"", t.""RazonSocial"", t.""LogoUrl"", st.""Plan"", st.""Estado"", st.puede_operar, st.motivo_bloqueo
            ORDER BY Nombre";

        var cn = _session.Connection;
        var result = await cn.QueryAsync<LoginEmpresaDto>(sql, new { IdUsuario = idUsuario }, _session.Transaction);
        return result.ToList();
    }

    public async Task<EmpresaAccessStatusDto?> ObtenerAccesoEmpresaAsync(int idUsuario, int idEmpresa, bool esSuperAdmin)
    {
        const string sqlSuperAdmin = @"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS NombreEmpresa,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 0) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
                    CASE
                        WHEN s.""Id"" IS NULL THEN 0
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 0
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND s.""FechaInicio"" <= CURRENT_TIMESTAMP
                             AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                            THEN 1
                        ELSE 0
                    END AS puede_operar,
                    CASE
                        WHEN s.""Id"" IS NULL THEN 'Sin suscripcion asignada al tenant.'
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 'Suscripcion deshabilitada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Servicio pausado, póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Servicio suspendido por falta de pago u otro incumplimiento; póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripción cancelada. Póngase en contacto con nubihost.cl.'
                        WHEN s.""FechaFin"" IS NOT NULL AND s.""FechaFin"" < CURRENT_TIMESTAMP THEN 'Suscripcion vencida.'
                        ELSE NULL
                    END AS motivo_bloqueo
                FROM (
                    SELECT s.*,
                           ROW_NUMBER() OVER (ORDER BY s.""FechaInicio"" DESC NULLS LAST, s.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" s
                    WHERE s.""TenantId"" = t.""Id""
                      AND COALESCE(s.""bHabilitado"", 1) = 1
                ) s
                WHERE s.rn = 1
            ) st ON TRUE
            WHERE t.""Id"" = @IdEmpresa
              AND COALESCE(t.""bHabilitado"", 1) = 1";

        if (esSuperAdmin)
        {
            return await _session.Connection.QueryFirstOrDefaultAsync<EmpresaAccessStatusDto>(
                sqlSuperAdmin,
                new { IdEmpresa = idEmpresa },
                _session.Transaction);
        }

        const string sql = @"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS NombreEmpresa,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 0) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo
            FROM public.""UsuarioRol"" ur
            INNER JOIN public.""Tenant"" t ON t.""Id"" = ur.""TenantId""
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
                    CASE
                        WHEN s.""Id"" IS NULL THEN 0
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 0
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND s.""FechaInicio"" <= CURRENT_TIMESTAMP
                             AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                            THEN 1
                        ELSE 0
                    END AS puede_operar,
                    CASE
                        WHEN s.""Id"" IS NULL THEN 'Sin suscripcion asignada al tenant.'
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 'Suscripcion deshabilitada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Servicio pausado, póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Servicio suspendido por falta de pago u otro incumplimiento; póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripción cancelada. Póngase en contacto con nubihost.cl.'
                        WHEN s.""FechaFin"" IS NOT NULL AND s.""FechaFin"" < CURRENT_TIMESTAMP THEN 'Suscripcion vencida.'
                        ELSE NULL
                    END AS motivo_bloqueo
                FROM (
                    SELECT s.*,
                           ROW_NUMBER() OVER (ORDER BY s.""FechaInicio"" DESC NULLS LAST, s.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" s
                    WHERE s.""TenantId"" = t.""Id""
                      AND COALESCE(s.""bHabilitado"", 1) = 1
                ) s
                WHERE s.rn = 1
            ) st ON TRUE
            WHERE ur.""UsuarioId"" = @IdUsuario
              AND ur.""TenantId"" = @IdEmpresa
              AND COALESCE(ur.""bHabilitado"", 1) = 1
              AND COALESCE(t.""bHabilitado"", 1) = 1";

        return await _session.Connection.QueryFirstOrDefaultAsync<EmpresaAccessStatusDto>(
            sql,
            new { IdUsuario = idUsuario, IdEmpresa = idEmpresa },
            _session.Transaction);
    }

    public async Task<IReadOnlyList<LoginMenuDto>> LoginMenuAsync(int idUsuario, int idEmpresa, bool esSuperAdmin)
    {
        if (esSuperAdmin)
        {
            const string sqlSuperAdmin = @"
                SELECT
                    p.""Id""::int AS IdModulo,
                    p.""Codigo"" AS Codigo,
                    COALESCE(NULLIF(TRIM(p.""Descripcion""), ''), p.""Codigo"") AS Nombre,
                    '' AS Icono,
                    COALESCE('/' || LOWER(TRIM(p.""Recurso"")), '#') AS Url,
                    ROW_NUMBER() OVER (ORDER BY p.""Recurso"", p.""Codigo"")::int AS Orden,
                    1 AS PuedeVer,
                    CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%create%', '%alta%', '%nuevo%']) THEN 1 ELSE 0 END AS PuedeCrear,
                    CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%update%', '%edit%', '%modif%']) THEN 1 ELSE 0 END AS PuedeEditar,
                    CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%delete%', '%baja%', '%elim%']) THEN 1 ELSE 0 END AS PuedeEliminar
                FROM public.""Permiso"" p
                WHERE COALESCE(p.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(COALESCE(p.""Recurso"", ''))) NOT LIKE '/region%'
                  AND LOWER(TRIM(COALESCE(p.""Recurso"", ''))) NOT LIKE '/comuna%'
                ORDER BY p.""Recurso"", p.""Codigo""";

            var resultSuperAdmin = await _session.Connection.QueryAsync<LoginMenuDto>(sqlSuperAdmin, transaction: _session.Transaction);
            return resultSuperAdmin.ToList();
        }

        const string sql = @"
            SELECT
                p.""Id""::int AS IdModulo,
                p.""Codigo"" AS Codigo,
                COALESCE(NULLIF(TRIM(p.""Descripcion""), ''), p.""Codigo"") AS Nombre,
                '' AS Icono,
                COALESCE('/' || LOWER(TRIM(p.""Recurso"")), '#') AS Url,
                ROW_NUMBER() OVER (ORDER BY p.""Recurso"", p.""Codigo"")::int AS Orden,
                1 AS PuedeVer,
                CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%create%', '%alta%', '%nuevo%']) THEN 1 ELSE 0 END AS PuedeCrear,
                CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%update%', '%edit%', '%modif%']) THEN 1 ELSE 0 END AS PuedeEditar,
                CASE WHEN LOWER(TRIM(p.""Accion"")) LIKE ANY (ARRAY['%delete%', '%baja%', '%elim%']) THEN 1 ELSE 0 END AS PuedeEliminar
            FROM public.""Permiso"" p
            INNER JOIN public.""RolPermiso"" rp ON rp.""PermisoId"" = p.""Id"" AND rp.""TenantId"" = @IdEmpresa
            INNER JOIN public.""UsuarioRol"" ur ON ur.""RolId"" = rp.""RolId""
                AND ur.""TenantId"" = rp.""TenantId""
                AND ur.""UsuarioId"" = @IdUsuario
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
              AND COALESCE(rp.""bHabilitado"", 1) = 1
              AND COALESCE(ur.""bHabilitado"", 1) = 1
              AND LOWER(TRIM(COALESCE(p.""Recurso"", ''))) NOT LIKE '/region%'
              AND LOWER(TRIM(COALESCE(p.""Recurso"", ''))) NOT LIKE '/comuna%'
            GROUP BY p.""Id"", p.""Codigo"", p.""Descripcion"", p.""Recurso"", p.""Accion""
            ORDER BY MIN(p.""Recurso""), MIN(p.""Codigo"")";

        var cn = _session.Connection;
        var result = await cn.QueryAsync<LoginMenuDto>(sql, new { IdUsuario = idUsuario, IdEmpresa = idEmpresa }, _session.Transaction);
        return result.ToList();
    }

    public async Task<string?> ObtenerAlcanceDatosModuloAsync(int idUsuario, int idEmpresa, bool esSuperAdmin, string codigoModulo)
    {
        if (esSuperAdmin)
        {
            return "TODAS";
        }

        const string sql = @"
            SELECT
                CASE
                    WHEN BOOL_OR(LOWER(TRIM(COALESCE(rp.""Scope"", ''))) = 'tenant') THEN 'TODAS'
                    WHEN BOOL_OR(LOWER(TRIM(COALESCE(rp.""Scope"", ''))) = 'department') THEN 'DEPARTAMENTO'
                    ELSE 'PROPIAS'
                END
            FROM public.""Permiso"" p
            INNER JOIN public.""RolPermiso"" rp ON rp.""PermisoId"" = p.""Id"" AND rp.""TenantId"" = @IdEmpresa
            INNER JOIN public.""UsuarioRol"" ur ON ur.""RolId"" = rp.""RolId""
                AND ur.""TenantId"" = rp.""TenantId""
                AND ur.""UsuarioId"" = @IdUsuario
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
              AND COALESCE(rp.""bHabilitado"", 1) = 1
              AND COALESCE(ur.""bHabilitado"", 1) = 1
              AND LOWER(TRIM(COALESCE(p.""Codigo"", ''))) = LOWER(TRIM(@CodigoModulo))";

        var alcance = await _session.Connection.ExecuteScalarAsync<string?>(
            sql,
            new { IdUsuario = idUsuario, IdEmpresa = idEmpresa, CodigoModulo = codigoModulo },
            _session.Transaction);

        return alcance;
    }

    public async Task<bool> TieneAccesoModuloAsync(int idUsuario, int idEmpresa, string codigoModulo, bool esSuperAdmin)
    {
        if (esSuperAdmin)
        {
            const string sqlSuperAdmin = @"
                SELECT 1
                FROM public.""Permiso"" p
                WHERE COALESCE(p.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(COALESCE(p.""Codigo"", ''))) = LOWER(TRIM(@CodigoModulo))
                LIMIT 1";

            var resultSuperAdmin = await _session.Connection.ExecuteScalarAsync<int?>(
                sqlSuperAdmin,
                new { CodigoModulo = codigoModulo },
                _session.Transaction);
            return resultSuperAdmin.HasValue;
        }

        const string sql = @"
            SELECT 1
            FROM public.""Permiso"" p
            INNER JOIN public.""RolPermiso"" rp ON rp.""PermisoId"" = p.""Id"" AND rp.""TenantId"" = @IdEmpresa
            INNER JOIN public.""UsuarioRol"" ur ON ur.""RolId"" = rp.""RolId""
                AND ur.""TenantId"" = rp.""TenantId""
                AND ur.""UsuarioId"" = @IdUsuario
            WHERE COALESCE(p.""bHabilitado"", 1) = 1
              AND COALESCE(rp.""bHabilitado"", 1) = 1
              AND COALESCE(ur.""bHabilitado"", 1) = 1
              AND LOWER(TRIM(COALESCE(p.""Codigo"", ''))) = LOWER(TRIM(@CodigoModulo))
            LIMIT 1";

        var cn = _session.Connection;
        var result = await cn.ExecuteScalarAsync<int?>(
            sql,
            new { IdUsuario = idUsuario, IdEmpresa = idEmpresa, CodigoModulo = codigoModulo },
            _session.Transaction);
        return result.HasValue;
    }

    public async Task<AuthSessionStatusDto?> ObtenerEstadoSesionAsync(int idUsuario)
    {
        const string sql = @"
            SELECT
                u.""Id""::int AS IdUsuario,
                CASE
                    WHEN u.""EstadoUsuario"" = 'Activo' AND COALESCE(u.""bHabilitado"", 1) = 1 THEN 1
                    ELSE 0
                END AS Activo,
                COALESCE(u.""bEsSuperAdmin"", 0) AS EsSuperAdmin
            FROM public.""Usuario"" u
            WHERE u.""Id"" = @IdUsuario";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<AuthSessionStatusDto>(sql, new { IdUsuario = idUsuario }, _session.Transaction);
    }

    public async Task RegistrarLogAccesoAsync(int? idUsuario, int? idEmpresa, string emailIntento, string tipo, string? motivoFallo, string? ipAddress, string? userAgent)
    {
        const string sql = @"
            INSERT INTO public.log_acceso
                (id_usuario, id_empresa, email_intento, tipo, motivo_fallo, ip_address, user_agent)
            VALUES
                (@IdUsuario, @IdEmpresa, @EmailIntento, @Tipo, @MotivoFallo, @IpAddress, @UserAgent)";

        try
        {
            await _session.Connection.ExecuteAsync(
                sql,
                new
                {
                    IdUsuario = idUsuario,
                    IdEmpresa = idEmpresa,
                    EmailIntento = emailIntento,
                    Tipo = tipo,
                    MotivoFallo = motivoFallo,
                    IpAddress = ipAddress,
                    UserAgent = userAgent
                },
                _session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
    }

    public async Task<int> CerrarSesionesActivasAsync(int idUsuario)
    {
        const string sql = @"
            UPDATE public.sesion
            SET activo = 0
            WHERE id_usuario = @IdUsuario
              AND COALESCE(activo, 1) = 1";

        try
        {
            return await _session.Connection.ExecuteAsync(sql, new { IdUsuario = idUsuario }, _session.Transaction);
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            return 0;
        }
    }
}
