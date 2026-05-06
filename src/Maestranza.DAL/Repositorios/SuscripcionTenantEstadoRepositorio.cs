using Dapper;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class SuscripcionTenantEstadoRepositorio : ISuscripcionTenantEstadoRepositorio
{
    private readonly IDbSession _session;

    public SuscripcionTenantEstadoRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<int> ActualizarEstadoSuscripcionVigenteAsync(
        long tenantId,
        string estadoNormalizado,
        string? motivo,
        long usuarioSuperAdminId)
    {
        var sql = $@"
WITH cur AS (
    SELECT z.""Id""
    FROM (
        SELECT s.""Id"",
               ROW_NUMBER() OVER (
                   ORDER BY s.""FechaInicio"" DESC NULLS LAST, s.""Id"" DESC) AS rn
        FROM public.""SuscripcionTenant"" s
        WHERE s.""TenantId"" = @TenantId
          AND COALESCE(s.""bHabilitado"", 1) = 1
    ) z
    WHERE z.rn = 1
)
UPDATE public.""SuscripcionTenant"" u SET
    ""Estado"" = @Estado,
    ""MotivoPausa"" = CASE WHEN UPPER(TRIM(@Estado)) IN ('PAUSADA', 'SUSPENDIDA') THEN @Motivo ELSE NULL END,
    ""FechaPausa"" = CASE WHEN UPPER(TRIM(@Estado)) IN ('PAUSADA', 'SUSPENDIDA') THEN CURRENT_TIMESTAMP ELSE NULL END,
    ""PausadoPor"" = CASE WHEN UPPER(TRIM(@Estado)) IN ('PAUSADA', 'SUSPENDIDA') THEN @PausadoPor ELSE NULL END,
    ""FechaReanudacion"" = CASE WHEN UPPER(TRIM(@Estado)) = 'ACTIVA' THEN CURRENT_TIMESTAMP ELSE NULL END,
    ""FechaModificacion"" = CURRENT_TIMESTAMP,
    ""UsuarioModificacion"" = @PausadoPor
WHERE u.""Id"" IN (SELECT cur.""Id"" FROM cur);";

        return await _session.Connection!.ExecuteAsync(
            sql,
            new
            {
                TenantId = tenantId,
                Estado = estadoNormalizado,
                Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim(),
                PausadoPor = usuarioSuperAdminId
            },
            _session.Transaction).ConfigureAwait(false);
    }
}
