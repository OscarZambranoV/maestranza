using Dapper;
using Maestranza.Compartido.Autenticacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class EmpresaConsultaRepositorio : IEmpresaConsultaRepositorio
{
    private readonly IDbSession _session;

    public EmpresaConsultaRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<LoginEmpresaDto>> ListarActivasParaSuperAdminAsync()
    {
        const string sql = @"
            SELECT
                t.""Id""::int AS IdEmpresa,
                COALESCE(t.""Slug"", '') AS Codigo,
                COALESCE(NULLIF(TRIM(t.""NombreFantasia""), ''), t.""RazonSocial"") AS Nombre,
                t.""LogoUrl"" AS LogoUrl,
                1 AS EsAdminEmpresa,
                st.""Plan"" AS NombrePlan,
                st.""Estado"" AS EstadoSuscripcion,
                COALESCE(st.puede_operar, 1) AS PuedeOperar,
                st.motivo_bloqueo AS MotivoBloqueo
            FROM public.""Tenant"" t
            LEFT JOIN LATERAL (
                SELECT
                    s.""Plan"",
                    s.""Estado"",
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
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'PAUSADA' THEN 'Suscripcion pausada.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'SUSPENDIDA' THEN 'Suscripcion suspendida.'
                        WHEN UPPER(TRIM(COALESCE(s.""Estado"", ''))) = 'CANCELADA' THEN 'Suscripcion cancelada.'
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
