using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class OportunidadRepositorio : IOportunidadRepositorio
{
    private readonly IDbSession _session;

    public OportunidadRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<OportunidadOrigenDto>> ListarOrigenesPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                o.""Id"" AS Id,
                o.""Nombre"" AS Nombre
            FROM public.""OrigenOportunidad"" o
            WHERE o.""TenantId"" = @TenantId
              AND COALESCE(o.""bHabilitado"", 1) = 1
            ORDER BY o.""Nombre""";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<OportunidadOrigenDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);
        return rows.ToList();
    }

    public async Task<IReadOnlyList<OportunidadListItemDto>> ListarRecientesPorTenantAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"" AS Id,
                p.""Codigo"" AS Codigo,
                p.""Titulo"" AS Titulo,
                p.""EstadoOportunidadId"" AS EstadoOportunidadId,
                eo.""Nombre"" AS Estado,
                p.""FechaCreacion"" AS FechaCreacion
            FROM public.""Oportunidad"" p
            LEFT JOIN public.""EstadoOportunidad"" eo ON eo.""Id"" = p.""EstadoOportunidadId""
            WHERE p.""TenantId"" = @TenantId
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY p.""FechaCreacion"" DESC
            LIMIT @Max";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<OportunidadListItemDto>(
            sql,
            new { TenantId = tenantId, Max = maxFilas },
            _session.Transaction);
        return rows.ToList();
    }

    public Task<bool> ExisteClienteEnTenantAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Cliente"" c
                WHERE c.""Id"" = @ClienteId
                  AND c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
            )";

        return ExisteIntAsync(sql, new { ClienteId = clienteId, TenantId = tenantId }, cancellationToken);
    }

    public Task<bool> ExisteOrigenEnTenantAsync(long origenOportunidadId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""OrigenOportunidad"" o
                WHERE o.""Id"" = @Id
                  AND o.""TenantId"" = @TenantId
                  AND COALESCE(o.""bHabilitado"", 1) = 1
            )";

        return ExisteIntAsync(sql, new { Id = origenOportunidadId, TenantId = tenantId }, cancellationToken);
    }

    public async Task<OportunidadEconomicoSnapshot?> ObtenerEconomicoSnapshotAsync(
        long id,
        long tenantId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""MontoEstimadoCliente"" AS MontoEstimadoCliente,
                p.""CostoEstimadoInterno"" AS CostoEstimadoInterno,
                p.""Moneda"" AS Moneda
            FROM public.""Oportunidad"" p
            WHERE p.""Id"" = @Id
              AND p.""TenantId"" = @TenantId
              AND COALESCE(p.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QuerySingleOrDefaultAsync<OportunidadEconomicoSnapshot>(
            sql,
            new { Id = id, TenantId = tenantId },
            _session.Transaction);
    }

    private async Task<bool> ExisteIntAsync(string sql, object param, CancellationToken cancellationToken)
    {
        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            param,
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(OportunidadInsertar fila, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Oportunidad"" (
                ""TenantId"", ""Codigo"", ""Titulo"", ""Descripcion"", ""ClienteId"", ""ContactoClienteId"",
                ""TelefonoContacto"", ""CodigoReferencia"", ""OrigenOportunidadId"", ""OrigenDetalle"",
                ""MontoEstimadoCliente"", ""CostoEstimadoInterno"", ""MargenEstimado"", ""MargenPorcentaje"",
                ""Moneda"", ""PlazoRespuesta"", ""PlazoEjecucionDiasHabiles"", ""FechaEstimadaInicio"", ""FechaEstimadaEntrega"",
                ""EstadoOportunidadId"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Codigo, @Titulo, @Descripcion, @ClienteId, @ContactoClienteId,
                @TelefonoContacto, @CodigoReferencia, @OrigenOportunidadId, @OrigenDetalle,
                @MontoEstimadoCliente, @CostoEstimadoInterno, @MargenEstimado, @MargenPorcentaje,
                @Moneda, @PlazoRespuesta, @PlazoEjecucionDiasHabiles, @FechaEstimadaInicio, @FechaEstimadaEntrega,
                @EstadoOportunidadId, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        var codigoTmp = ("TMP-" + Guid.NewGuid().ToString("N"));
        if (codigoTmp.Length > 40)
        {
            codigoTmp = codigoTmp[..40];
        }

        var id = await cn.ExecuteScalarAsync<long>(
            sql,
            new
            {
                fila.TenantId,
                Codigo = codigoTmp,
                fila.Titulo,
                fila.Descripcion,
                fila.ClienteId,
                fila.ContactoClienteId,
                fila.TelefonoContacto,
                fila.CodigoReferencia,
                fila.OrigenOportunidadId,
                fila.OrigenDetalle,
                fila.MontoEstimadoCliente,
                fila.CostoEstimadoInterno,
                fila.MargenEstimado,
                fila.MargenPorcentaje,
                fila.Moneda,
                PlazoRespuesta = fila.PlazoRespuesta,
                fila.PlazoEjecucionDiasHabiles,
                FechaEstimadaInicio = fila.FechaEstimadaInicio,
                FechaEstimadaEntrega = fila.FechaEstimadaEntrega,
                fila.EstadoOportunidadId,
                fila.UsuarioCreacion
            },
            _session.Transaction);

        return id;
    }

    public async Task ActualizarCodigoAsync(long id, long tenantId, string codigo, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Oportunidad""
            SET ""Codigo"" = @Codigo,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id AND ""TenantId"" = @TenantId";

        var cn = _session.Connection;
        await cn.ExecuteAsync(
            sql,
            new { Id = id, TenantId = tenantId, Codigo = codigo, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }

    public async Task<bool> ActualizarAsync(OportunidadActualizar fila, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Oportunidad""
            SET ""Titulo"" = @Titulo,
                ""Descripcion"" = @Descripcion,
                ""ClienteId"" = @ClienteId,
                ""ContactoClienteId"" = @ContactoClienteId,
                ""TelefonoContacto"" = @TelefonoContacto,
                ""CodigoReferencia"" = @CodigoReferencia,
                ""OrigenOportunidadId"" = @OrigenOportunidadId,
                ""OrigenDetalle"" = @OrigenDetalle,
                ""MontoEstimadoCliente"" = @MontoEstimadoCliente,
                ""CostoEstimadoInterno"" = @CostoEstimadoInterno,
                ""MargenEstimado"" = @MargenEstimado,
                ""MargenPorcentaje"" = @MargenPorcentaje,
                ""Moneda"" = @Moneda,
                ""PlazoRespuesta"" = @PlazoRespuesta,
                ""PlazoEjecucionDiasHabiles"" = @PlazoEjecucionDiasHabiles,
                ""FechaEstimadaInicio"" = @FechaEstimadaInicio,
                ""FechaEstimadaEntrega"" = @FechaEstimadaEntrega,
                ""EstadoOportunidadId"" = @EstadoOportunidadId,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        var filas = await cn.ExecuteAsync(
            sql,
            new
            {
                fila.Id,
                fila.TenantId,
                fila.Titulo,
                fila.Descripcion,
                fila.ClienteId,
                fila.ContactoClienteId,
                fila.TelefonoContacto,
                fila.CodigoReferencia,
                fila.OrigenOportunidadId,
                fila.OrigenDetalle,
                fila.MontoEstimadoCliente,
                fila.CostoEstimadoInterno,
                fila.MargenEstimado,
                fila.MargenPorcentaje,
                fila.Moneda,
                PlazoRespuesta = fila.PlazoRespuesta,
                fila.PlazoEjecucionDiasHabiles,
                FechaEstimadaInicio = fila.FechaEstimadaInicio,
                FechaEstimadaEntrega = fila.FechaEstimadaEntrega,
                fila.EstadoOportunidadId,
                fila.UsuarioModificacion
            },
            _session.Transaction);

        return filas > 0;
    }
}
