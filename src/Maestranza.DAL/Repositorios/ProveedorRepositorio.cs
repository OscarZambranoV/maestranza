using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class ProveedorRepositorio : IProveedorRepositorio
{
    private readonly IDbSession _session;

    public ProveedorRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<ProveedorListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"" AS IdProveedor,
                CASE
                    WHEN COALESCE(TRIM(p.""Rut""), '') = '' THEN ''
                    ELSE TRIM(p.""Rut"") || '-' || UPPER(COALESCE(p.""DigitoVerificador"", ''))
                END AS Rut,
                p.""RazonSocial"" AS RazonSocial,
                p.""NombreFantasia"" AS NombreFantasia,
                COALESCE(g.""Nombre"", p.""Giro"") AS Giro,
                p.""Telefono"" AS Telefono,
                p.""Email"" AS Email,
                p.""TipoProveedor"" AS TipoProveedor
            FROM public.""Proveedor"" p
            LEFT JOIN public.""Giro"" g
                   ON g.""Id"" = p.""GiroId""
                  AND g.""TenantId"" = p.""TenantId""
                  AND COALESCE(g.""bHabilitado"", 1) = 1
            WHERE p.""TenantId"" = @TenantId
              AND COALESCE(p.""bHabilitado"", 1) = 1
            ORDER BY p.""RazonSocial"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<ProveedorListaItemDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);

        return rows.ToList();
    }

    public async Task<ProveedorDetalleDto?> ObtenerPorTenantAsync(long idProveedor, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                p.""Id"" AS IdProveedor,
                CASE
                    WHEN COALESCE(TRIM(p.""Rut""), '') = '' THEN ''
                    ELSE TRIM(p.""Rut"") || '-' || UPPER(COALESCE(p.""DigitoVerificador"", ''))
                END AS Rut,
                p.""RazonSocial"" AS RazonSocial,
                p.""NombreFantasia"" AS NombreFantasia,
                p.""GiroId"" AS GiroId,
                COALESCE(g.""Nombre"", p.""Giro"") AS Giro,
                p.""TipoProveedor"" AS TipoProveedor,
                p.""Telefono"" AS Telefono,
                p.""Email"" AS Email,
                p.""SitioWeb"" AS SitioWeb,
                p.""Notas"" AS Notas
            FROM public.""Proveedor"" p
            LEFT JOIN public.""Giro"" g
                   ON g.""Id"" = p.""GiroId""
                  AND g.""TenantId"" = p.""TenantId""
                  AND COALESCE(g.""bHabilitado"", 1) = 1
            WHERE p.""Id"" = @Id
              AND p.""TenantId"" = @TenantId
              AND COALESCE(p.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<ProveedorDetalleDto>(
            sql,
            new { Id = idProveedor, TenantId = tenantId },
            _session.Transaction);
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
                FROM public.""Proveedor"" p
                WHERE p.""TenantId"" = @TenantId
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                  AND TRIM(COALESCE(p.""Rut"", '')) = @Rut
                  AND UPPER(TRIM(COALESCE(p.""DigitoVerificador"", ''))) = @Dv
                  AND (@ExcluirId IS NULL OR p.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Rut = rutSinDv.Trim(), Dv = digitoVerificador.Trim().ToUpperInvariant(), ExcluirId = excluirId },
            _session.Transaction);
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
                FROM public.""Proveedor"" p
                WHERE p.""TenantId"" = @TenantId
                  AND COALESCE(p.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(p.""RazonSocial"")) = @Razon
                  AND (@ExcluirId IS NULL OR p.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Razon = razonSocialNormalizada, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> TieneOrdenCompraActivaAsync(long proveedorId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""OrdenCompra"" o
                WHERE o.""ProveedorId"" = @ProveedorId
                  AND o.""TenantId"" = @TenantId
                  AND COALESCE(o.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { ProveedorId = proveedorId, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(ProveedorInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Proveedor"" (
                ""TenantId"", ""Rut"", ""DigitoVerificador"", ""RazonSocial"", ""NombreFantasia"",
                ""GiroId"", ""Giro"", ""TipoProveedor"", ""Email"", ""Telefono"", ""SitioWeb"", ""Notas"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Rut, @DigitoVerificador, @RazonSocial, @NombreFantasia,
                @GiroId, @Giro, @TipoProveedor, @Email, @Telefono, @SitioWeb, @Notas,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(
            sql,
            row,
            _session.Transaction);
    }

    public async Task<int> ActualizarAsync(ProveedorUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Proveedor""
            SET ""Rut"" = @Rut,
                ""DigitoVerificador"" = @DigitoVerificador,
                ""RazonSocial"" = @RazonSocial,
                ""NombreFantasia"" = @NombreFantasia,
                ""GiroId"" = @GiroId,
                ""Giro"" = @Giro,
                ""TipoProveedor"" = @TipoProveedor,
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
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long proveedorId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Proveedor""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @ProveedorId
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { ProveedorId = proveedorId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }
}
