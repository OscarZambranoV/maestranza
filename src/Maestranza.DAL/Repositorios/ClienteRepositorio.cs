using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class ClienteRepositorio : IClienteRepositorio
{
    private readonly IDbSession _session;

    public ClienteRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<ClienteListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCliente,
                CASE
                    WHEN COALESCE(TRIM(c.""Rut""), '') = '' THEN ''
                    ELSE TRIM(c.""Rut"") || '-' || UPPER(COALESCE(c.""DigitoVerificador"", ''))
                END AS Rut,
                c.""RazonSocial"" AS RazonSocial,
                c.""NombreFantasia"" AS NombreFantasia,
                c.""Telefono"" AS Telefono,
                c.""Email"" AS Email,
                c.""TipoCliente"" AS TipoCliente
            FROM public.""Cliente"" c
            WHERE c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1
            ORDER BY c.""RazonSocial"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<ClienteListaItemDto>(
                sql,
                new { TenantId = tenantId },
                _session.Transaction)
            .ConfigureAwait(false);

        return rows.ToList();
    }

    public async Task<ClienteDetalleDto?> ObtenerPorTenantAsync(long idCliente, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                c.""Id"" AS IdCliente,
                CASE
                    WHEN COALESCE(TRIM(c.""Rut""), '') = '' THEN ''
                    ELSE TRIM(c.""Rut"") || '-' || UPPER(COALESCE(c.""DigitoVerificador"", ''))
                END AS Rut,
                c.""RazonSocial"" AS RazonSocial,
                c.""NombreFantasia"" AS NombreFantasia,
                c.""Giro"" AS Giro,
                c.""TipoCliente"" AS TipoCliente,
                c.""SegmentoComercial"" AS SegmentoComercial,
                c.""Telefono"" AS Telefono,
                c.""Email"" AS Email,
                c.""SitioWeb"" AS SitioWeb,
                c.""Notas"" AS Notas
            FROM public.""Cliente"" c
            WHERE c.""Id"" = @Id
              AND c.""TenantId"" = @TenantId
              AND COALESCE(c.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn
            .QueryFirstOrDefaultAsync<ClienteDetalleDto>(
                sql,
                new { Id = idCliente, TenantId = tenantId },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExisteRutOtroAsync(
        long tenantId,
        string rutSinDv,
        string digitoVerificador,
        long? excluirId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Cliente"" c
                WHERE c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                  AND TRIM(COALESCE(c.""Rut"", '')) = @Rut
                  AND UPPER(TRIM(COALESCE(c.""DigitoVerificador"", ''))) = @Dv
                  AND (@ExcluirId IS NULL OR c.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn
            .QuerySingleAsync<bool>(
                sql,
                new
                {
                    TenantId = tenantId,
                    Rut = rutSinDv.Trim(),
                    Dv = digitoVerificador.Trim().ToUpperInvariant(),
                    ExcluirId = excluirId
                },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<bool> ExisteRazonSocialOtroAsync(
        long tenantId,
        string razonSocialNormalizada,
        long? excluirId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Cliente"" c
                WHERE c.""TenantId"" = @TenantId
                  AND COALESCE(c.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(c.""RazonSocial"")) = @Razon
                  AND (@ExcluirId IS NULL OR c.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn
            .QuerySingleAsync<bool>(
                sql,
                new { TenantId = tenantId, Razon = razonSocialNormalizada, ExcluirId = excluirId },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<bool> TieneReferenciasActivasAsync(long clienteId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                EXISTS (
                    SELECT 1 FROM public.""Oportunidad"" o
                    WHERE o.""ClienteId"" = @ClienteId AND o.""TenantId"" = @TenantId
                      AND COALESCE(o.""bHabilitado"", 1) = 1
                )
                OR EXISTS (
                    SELECT 1 FROM public.""Proyecto"" p
                    WHERE p.""ClienteId"" = @ClienteId AND p.""TenantId"" = @TenantId
                      AND COALESCE(p.""bHabilitado"", 1) = 1
                )
                OR EXISTS (
                    SELECT 1 FROM public.""FacturaCliente"" f
                    WHERE f.""ClienteId"" = @ClienteId AND f.""TenantId"" = @TenantId
                      AND COALESCE(f.""bHabilitado"", 1) = 1
                )";

        var cn = _session.Connection;
        return await cn
            .QuerySingleAsync<bool>(
                sql,
                new { ClienteId = clienteId, TenantId = tenantId },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<long> InsertarAsync(ClienteInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Cliente"" (
                ""TenantId"", ""Rut"", ""DigitoVerificador"", ""RazonSocial"", ""NombreFantasia"",
                ""Giro"", ""TipoCliente"", ""SegmentoComercial"", ""Email"", ""Telefono"", ""SitioWeb"", ""Notas"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Rut, @DigitoVerificador, @RazonSocial, @NombreFantasia,
                @Giro, @TipoCliente, @SegmentoComercial, @Email, @Telefono, @SitioWeb, @Notas,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn
            .ExecuteScalarAsync<long>(sql, row, _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<int> ActualizarAsync(ClienteUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cliente""
            SET ""Rut"" = @Rut,
                ""DigitoVerificador"" = @DigitoVerificador,
                ""RazonSocial"" = @RazonSocial,
                ""NombreFantasia"" = @NombreFantasia,
                ""Giro"" = @Giro,
                ""TipoCliente"" = @TipoCliente,
                ""SegmentoComercial"" = @SegmentoComercial,
                ""Email"" = @Email,
                ""Telefono"" = @Telefono,
                ""SitioWeb"" = @SitioWeb,
                ""Notas"" = @Notas,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction).ConfigureAwait(false);
    }

    public async Task<int> MarcarInhabilitadoAsync(long clienteId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Cliente""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @ClienteId
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn
            .ExecuteAsync(
                sql,
                new { ClienteId = clienteId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DireccionClienteItemDto>> ListarDireccionesPorClienteAsync(
        long clienteId,
        long tenantId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                d.""Id"" AS IdDireccion,
                d.""ClienteId"" AS IdCliente,
                d.""TipoDireccion"" AS TipoDireccion,
                d.""Calle"" AS Calle,
                d.""Numero"" AS Numero,
                d.""Departamento"" AS Departamento,
                d.""Region"" AS Region,
                d.""Comuna"" AS Comuna,
                d.""Pais"" AS Pais,
                d.""bEsPrincipal""::int AS EsPrincipal,
                d.""Notas"" AS Notas
            FROM public.""DireccionCliente"" d
            WHERE d.""ClienteId"" = @ClienteId
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1
            ORDER BY d.""Id""";

        var cn = _session.Connection;
        var rows = await cn
            .QueryAsync<DireccionClienteItemDto>(sql, new { ClienteId = clienteId, TenantId = tenantId }, _session.Transaction)
            .ConfigureAwait(false);
        return rows.ToList();
    }

    public async Task<long> InsertarDireccionAsync(DireccionClienteInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""DireccionCliente"" (
                ""TenantId"", ""ClienteId"", ""TipoDireccion"", ""Calle"", ""Numero"", ""Departamento"",
                ""Region"", ""Comuna"", ""Pais"", ""bEsPrincipal"", ""Notas"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @ClienteId, @TipoDireccion, @Calle, @Numero, @Departamento,
                @Region, @Comuna, COALESCE(TRIM(@Pais), 'Chile'), @EsPrincipal, @Notas,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction).ConfigureAwait(false);
    }

    public async Task<int> ActualizarDireccionAsync(DireccionClienteUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""DireccionCliente"" d
            SET ""TipoDireccion"" = @TipoDireccion,
                ""Calle"" = @Calle,
                ""Numero"" = @Numero,
                ""Departamento"" = @Departamento,
                ""Region"" = @Region,
                ""Comuna"" = @Comuna,
                ""Pais"" = COALESCE(TRIM(@Pais), 'Chile'),
                ""bEsPrincipal"" = @EsPrincipal,
                ""Notas"" = @Notas,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE d.""Id"" = @Id
              AND d.""ClienteId"" = @ClienteId
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction).ConfigureAwait(false);
    }

    public async Task<int> DesmarcarPrincipalOtrasDireccionesAsync(
        long clienteId,
        long tenantId,
        long? exceptoIdDireccion,
        long usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""DireccionCliente"" d
            SET ""bEsPrincipal"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE d.""ClienteId"" = @ClienteId
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1
              AND (@ExceptoId IS NULL OR d.""Id"" <> @ExceptoId)";

        var cn = _session.Connection;
        return await cn
            .ExecuteAsync(
                sql,
                new { ClienteId = clienteId, TenantId = tenantId, ExceptoId = exceptoIdDireccion, UsuarioModificacion = usuarioModificacion },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<int> ReasignarPrincipalPrimeraDireccionPorClienteAsync(
        long clienteId,
        long tenantId,
        long usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
WITH activas AS (
    SELECT d.""Id""
    FROM public.""DireccionCliente"" d
    WHERE d.""ClienteId"" = @ClienteId
      AND d.""TenantId"" = @TenantId
      AND COALESCE(d.""bHabilitado"", 1) = 1
),
primera AS (
    SELECT MIN(""Id"") AS ""MinId"" FROM activas
)
UPDATE public.""DireccionCliente"" d
SET ""bEsPrincipal"" = CASE WHEN d.""Id"" = (SELECT ""MinId"" FROM primera) THEN 1 ELSE 0 END,
    ""FechaModificacion"" = NOW(),
    ""UsuarioModificacion"" = @UsuarioModificacion
WHERE d.""ClienteId"" = @ClienteId
  AND d.""TenantId"" = @TenantId
  AND COALESCE(d.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn
            .ExecuteAsync(sql, new { ClienteId = clienteId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion }, _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<int> MarcarInhabilitadaDireccionAsync(
        long idDireccion,
        long clienteId,
        long tenantId,
        long usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""DireccionCliente"" d
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE d.""Id"" = @Id
              AND d.""ClienteId"" = @ClienteId
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn
            .ExecuteAsync(
                sql,
                new { Id = idDireccion, ClienteId = clienteId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
                _session.Transaction)
            .ConfigureAwait(false);
    }

    public async Task<int> MarcarInhabilitadasTodasDireccionesClienteAsync(
        long clienteId,
        long tenantId,
        long usuarioModificacion,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""DireccionCliente"" d
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE d.""ClienteId"" = @ClienteId
              AND d.""TenantId"" = @TenantId
              AND COALESCE(d.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn
            .ExecuteAsync(
                sql,
                new { ClienteId = clienteId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
                _session.Transaction)
            .ConfigureAwait(false);
    }
}
