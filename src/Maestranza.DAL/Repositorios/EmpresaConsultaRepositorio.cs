using Dapper;
using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.EmpresaAdmin;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class EmpresaConsultaRepositorio : IEmpresaConsultaRepositorio
{
    private readonly IDbSession _session;
    private bool? _suscripcionTieneLimiteUsuarios;

    public EmpresaConsultaRepositorio(IDbSession session)
    {
        _session = session;
    }

    private async Task<bool> SuscripcionTieneLimiteUsuariosAsync()
    {
        if (_suscripcionTieneLimiteUsuarios.HasValue)
        {
            return _suscripcionTieneLimiteUsuarios.Value;
        }

        var cn = _session.Connection!;
        var ok = await PgTieneColumnaEnRelacion.RelacionTieneColumnaAsync(
                cn,
                _session.Transaction,
                "SuscripcionTenant",
                "LimiteUsuarios")
            .ConfigureAwait(false);

        _suscripcionTieneLimiteUsuarios = ok;
        return ok;
    }

    public async Task<IReadOnlyList<LoginEmpresaDto>> ListarActivasParaSuperAdminAsync()
    {
        var tieneLimCol = await SuscripcionTieneLimiteUsuariosAsync().ConfigureAwait(false);
        var limSelect = tieneLimCol
            ? @"s.""LimiteUsuarios"" AS ""LimiteUsuarios"","
            : @"NULL::int AS ""LimiteUsuarios"",";

        var sql = $@"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(t.""Slug"", '') AS Codigo,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS Nombre,
                t.""LogoUrl"" AS LogoUrl,
                1 AS EsAdminEmpresa,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 1) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo,
                COALESCE(st.""MontoMensualSuscripcion"", 0)::numeric AS ""MontoMensualSuscripcion"",
                st.""LimiteUsuarios"" AS ""LimiteUsuarios"",
                (
                    SELECT COUNT(*)::int
                    FROM public.""Usuario"" u
                    WHERE u.""TenantId"" = t.""Id""
                      AND COALESCE(u.""bHabilitado"", 1) = 1
                      AND COALESCE(u.""bEsSuperAdmin"", 0) = 0
                ) AS UsuariosHabilitadosTenant
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
                    COALESCE(s.""MontoMensual"", 0)::numeric AS ""MontoMensualSuscripcion"",
                    {limSelect}
                    CASE
                        WHEN s.""Id"" IS NULL THEN 1
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 0
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND s.""FechaInicio"" <= CURRENT_TIMESTAMP
                             AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                            THEN 1
                        ELSE 0
                    END AS puede_operar,
                    CASE
                        WHEN s.""Id"" IS NULL THEN NULL
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 'Suscripcion deshabilitada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Servicio pausado, póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Servicio suspendido por falta de pago u otro incumplimiento; póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripción cancelada. Póngase en contacto con nubihost.cl.'
                        WHEN s.""FechaFin"" IS NOT NULL AND s.""FechaFin"" < CURRENT_TIMESTAMP THEN 'Suscripcion vencida.'
                        ELSE NULL
                    END AS motivo_bloqueo
                FROM (
                    SELECT st0.*,
                           ROW_NUMBER() OVER (ORDER BY st0.""FechaInicio"" DESC NULLS LAST, st0.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" st0
                    WHERE st0.""TenantId"" = t.""Id""
                      AND COALESCE(st0.""bHabilitado"", 1) = 1
                ) s
                WHERE s.rn = 1
            ) st ON TRUE
            WHERE COALESCE(t.""bHabilitado"", 1) = 1
            ORDER BY Nombre, t.""Id""";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<LoginEmpresaDto>(sql, transaction: _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<EmpresaPanelListDto>> ListarPanelSuperAdminAsync()
    {
        var tieneLimCol = await SuscripcionTieneLimiteUsuariosAsync().ConfigureAwait(false);
        var limSelect = tieneLimCol
            ? @"s.""LimiteUsuarios"" AS ""LimiteUsuarios"","
            : @"NULL::int AS ""LimiteUsuarios"",";

        var sql = $@"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(t.""Slug"", '') AS Codigo,
                CASE
                    WHEN COALESCE(NULLIF(TRIM(t.""Rut""), ''), '') = '' THEN NULL
                    WHEN COALESCE(NULLIF(TRIM(t.""DigitoVerificador""), ''), '') <> ''
                        THEN TRIM(t.""Rut"") || '-' || TRIM(t.""DigitoVerificador"")
                    ELSE TRIM(t.""Rut"")
                END AS Rut,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS Nombre,
                NULLIF(TRIM(t.""Telefono""), '') AS Telefono,
                NULLIF(TRIM(t.""EmailContacto""), '') AS Email,
                t.""LogoUrl"" AS LogoUrl,
                1 AS EsAdminEmpresa,
                COALESCE(t.""bHabilitado"", 1) AS Activo,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 1) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo,
                COALESCE(st.""MontoMensualSuscripcion"", 0)::numeric AS ""MontoMensualSuscripcion"",
                st.""LimiteUsuarios"" AS ""LimiteUsuarios"",
                (
                    SELECT COUNT(*)::int
                    FROM public.""Usuario"" u
                    WHERE u.""TenantId"" = t.""Id""
                      AND COALESCE(u.""bHabilitado"", 1) = 1
                      AND COALESCE(u.""bEsSuperAdmin"", 0) = 0
                ) AS UsuariosHabilitadosTenant
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
                    COALESCE(s.""MontoMensual"", 0)::numeric AS ""MontoMensualSuscripcion"",
                    {limSelect}
                    CASE
                        WHEN s.""Id"" IS NULL THEN 1
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 0
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'ACTIVA'
                             AND s.""FechaInicio"" <= CURRENT_TIMESTAMP
                             AND (s.""FechaFin"" IS NULL OR s.""FechaFin"" >= CURRENT_TIMESTAMP)
                            THEN 1
                        ELSE 0
                    END AS puede_operar,
                    CASE
                        WHEN s.""Id"" IS NULL THEN NULL
                        WHEN COALESCE(s.""bHabilitado"", 1) <> 1 THEN 'Suscripcion deshabilitada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Servicio pausado, póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Servicio suspendido por falta de pago u otro incumplimiento; póngase en contacto con nubihost.cl.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripción cancelada. Póngase en contacto con nubihost.cl.'
                        WHEN s.""FechaFin"" IS NOT NULL AND s.""FechaFin"" < CURRENT_TIMESTAMP THEN 'Suscripcion vencida.'
                        ELSE NULL
                    END AS motivo_bloqueo
                FROM (
                    SELECT st0.*,
                           ROW_NUMBER() OVER (ORDER BY st0.""FechaInicio"" DESC NULLS LAST, st0.""Id"" DESC) AS rn
                    FROM public.""SuscripcionTenant"" st0
                    WHERE st0.""TenantId"" = t.""Id""
                      AND COALESCE(st0.""bHabilitado"", 1) = 1
                ) s
                WHERE s.rn = 1
            ) st ON TRUE
            ORDER BY COALESCE(t.""bHabilitado"", 1) DESC, Nombre, t.""Id""";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<EmpresaPanelListDto>(sql, transaction: _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<EmpresaAdministradorUsuarioDto>> ListarAdministradoresTenantAsync()
    {
        const string sql = @"
            SELECT DISTINCT
                t.""Id""::int AS ""IdEmpresa"",
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS ""NombreEmpresa"",
                u.""Id"" AS ""IdUsuario"",
                NULLIF(TRIM(u.""Rut""), '') AS ""Rut"",
                COALESCE((regexp_match(trim(COALESCE(u.""NombreCompleto"", '')), '^\\S+'))[1], '') AS ""Nombre"",
                NULLIF(TRIM(regexp_replace(trim(COALESCE(u.""NombreCompleto"", '')), '^\\S+\\s*', '')), '') AS ""Apellido"",
                u.""Email"" AS ""Email"",
                NULLIF(TRIM(u.""Telefono""), '') AS ""Telefono""
            FROM public.""Usuario"" u
            INNER JOIN public.""Tenant"" t ON t.""Id"" = u.""TenantId""
            INNER JOIN public.""UsuarioRol"" ur
                ON ur.""UsuarioId"" = u.""Id""
               AND ur.""TenantId"" = u.""TenantId""
               AND COALESCE(ur.""bHabilitado"", 1) = 1
            INNER JOIN public.""Rol"" r
                ON r.""Id"" = ur.""RolId""
               AND COALESCE(r.""bHabilitado"", 1) = 1
               AND COALESCE(r.""bEsAdminTenant"", 0) = 1
            WHERE COALESCE(u.""bHabilitado"", 1) = 1
              AND COALESCE(u.""bEsSuperAdmin"", 0) = 0
            ORDER BY ""NombreEmpresa"", u.""Id""";

        var cn = _session.Connection!;
        var rows = await cn
            .QueryAsync<EmpresaAdministradorUsuarioDto>(sql, transaction: _session.Transaction)
            .ConfigureAwait(false);

        return rows.ToList();
    }
    public Task<EmpresaCabeceraSesionDto?> ObtenerCabeceraSesionAsync(int idEmpresa)
    {
        const string sql = @"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS Nombre,
                t.""LogoUrl"" AS LogoUrl
            FROM public.""Tenant"" t
            WHERE t.""Id"" = @IdEmpresa
              AND COALESCE(t.""bHabilitado"", 1) = 1";

        return _session.Connection.QueryFirstOrDefaultAsync<EmpresaCabeceraSesionDto>(
            sql,
            new { IdEmpresa = idEmpresa },
            _session.Transaction);
    }
}
