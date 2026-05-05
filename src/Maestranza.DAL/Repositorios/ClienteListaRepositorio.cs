using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class ClienteListaRepositorio : IClienteListaRepositorio
{
    private readonly IDbSession _session;

    public ClienteListaRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<ClienteSelectorDto>> ListarActivosPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS Id,
                c.""RazonSocial"" AS RazonSocial,
                c.""NombreFantasia"" AS NombreFantasia
            FROM public.""Cliente"" c
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY COALESCE(NULLIF(TRIM(c.""NombreFantasia""), ''), c.""RazonSocial"")";

        var cn = _session.Connection;
        var result = await cn.QueryAsync<ClienteSelectorDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);
        return result.ToList();
    }
}
