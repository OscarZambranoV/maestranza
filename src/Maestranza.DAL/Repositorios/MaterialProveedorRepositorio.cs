using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class MaterialProveedorRepositorio : IMaterialProveedorRepositorio
{
    private readonly IDbSession _session;

    public MaterialProveedorRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<MaterialProveedorItemDto>> ListarPorMaterialAsync(long materialId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                mp.""Id"",
                mp.""ProveedorId"",
                p.""RazonSocial"" AS ProveedorRazonSocial,
                mp.""PrecioActual"",
                mp.""Moneda"",
                mp.""CodigoProveedor"",
                mp.""LeadTimeDias"",
                CASE WHEN mp.""bEsPreferido"" = 1 THEN true ELSE false END AS EsPreferido,
                mp.""Notas""
            FROM public.""MaterialProveedor"" mp
            INNER JOIN public.""Proveedor"" p
                    ON p.""Id"" = mp.""ProveedorId""
                   AND p.""TenantId"" = mp.""TenantId""
                   AND COALESCE(p.""bHabilitado"", 1) = 1
            WHERE mp.""MaterialId"" = @MaterialId
              AND mp.""TenantId"" = @TenantId
              AND COALESCE(mp.""bHabilitado"", 1) = 1
            ORDER BY mp.""bEsPreferido"" DESC, p.""RazonSocial"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<MaterialProveedorItemDto>(
            sql,
            new { MaterialId = materialId, TenantId = tenantId },
            _session.Transaction);

        return rows.ToList();
    }

    public async Task<MaterialProveedorItemDto?> ObtenerAsync(long id, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                mp.""Id"",
                mp.""ProveedorId"",
                p.""RazonSocial"" AS ProveedorRazonSocial,
                mp.""PrecioActual"",
                mp.""Moneda"",
                mp.""CodigoProveedor"",
                mp.""LeadTimeDias"",
                CASE WHEN mp.""bEsPreferido"" = 1 THEN true ELSE false END AS EsPreferido,
                mp.""Notas""
            FROM public.""MaterialProveedor"" mp
            INNER JOIN public.""Proveedor"" p
                    ON p.""Id"" = mp.""ProveedorId""
                   AND p.""TenantId"" = mp.""TenantId""
                   AND COALESCE(p.""bHabilitado"", 1) = 1
            WHERE mp.""Id"" = @Id
              AND mp.""TenantId"" = @TenantId
              AND COALESCE(mp.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<MaterialProveedorItemDto>(
            sql,
            new { Id = id, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteCombinacionMaterialProveedorAsync(long tenantId, long materialId, long proveedorId, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""MaterialProveedor"" mp
                WHERE mp.""TenantId"" = @TenantId
                  AND mp.""MaterialId"" = @MaterialId
                  AND mp.""ProveedorId"" = @ProveedorId
                  AND COALESCE(mp.""bHabilitado"", 1) = 1
                  AND (@ExcluirId IS NULL OR mp.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, MaterialId = materialId, ProveedorId = proveedorId, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<int> DesmarcarPreferidosAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""MaterialProveedor""
            SET ""bEsPreferido"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""MaterialId"" = @MaterialId
              AND ""TenantId"" = @TenantId
              AND ""bEsPreferido"" = 1
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { MaterialId = materialId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(MaterialProveedorInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""MaterialProveedor"" (
                ""TenantId"", ""MaterialId"", ""ProveedorId"",
                ""PrecioActual"", ""Moneda"", ""FechaActualizacion"", ""CodigoProveedor"",
                ""LeadTimeDias"", ""bEsPreferido"", ""Notas"",
                ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @MaterialId, @ProveedorId,
                @PrecioActual, @Moneda, NOW(), @CodigoProveedor,
                @LeadTimeDias, @EsPreferido, @Notas,
                1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(MaterialProveedorUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""MaterialProveedor""
            SET ""PrecioActual"" = @PrecioActual,
                ""Moneda"" = @Moneda,
                ""FechaActualizacion"" = NOW(),
                ""CodigoProveedor"" = @CodigoProveedor,
                ""LeadTimeDias"" = @LeadTimeDias,
                ""bEsPreferido"" = @EsPreferido,
                ""Notas"" = @Notas,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""MaterialId"" = @MaterialId
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long id, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""MaterialProveedor""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { Id = id, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }
}
