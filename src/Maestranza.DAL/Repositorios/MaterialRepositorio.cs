using Dapper;
using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.DAL.Repositorios;

public sealed class MaterialRepositorio : IMaterialRepositorio
{
    private readonly IDbSession _session;

    public MaterialRepositorio(IDbSession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<MaterialListaItemDto>> ListarPorTenantAsync(long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                m.""Id"" AS IdMaterial,
                m.""Sku"",
                m.""Nombre"",
                cat.""Nombre"" AS CategoriaNombre,
                um.""Codigo"" AS UnidadMedidaCodigo,
                m.""PrecioReferencia"",
                m.""MonedaReferencia"",
                CASE WHEN m.""bEsConsumible"" = 1 THEN true ELSE false END AS EsConsumible,
                CASE WHEN m.""bEsInventariable"" = 1 THEN true ELSE false END AS EsInventariable
            FROM public.""Material"" m
            LEFT JOIN public.""CategoriaMaterial"" cat
                   ON cat.""Id"" = m.""CategoriaId""
                  AND cat.""TenantId"" = m.""TenantId""
                  AND COALESCE(cat.""bHabilitado"", 1) = 1
            LEFT JOIN public.""UnidadMedida"" um
                   ON um.""Id"" = m.""UnidadMedidaId""
                  AND um.""TenantId"" = m.""TenantId""
                  AND COALESCE(um.""bHabilitado"", 1) = 1
            WHERE m.""TenantId"" = @TenantId
              AND COALESCE(m.""bHabilitado"", 1) = 1
            ORDER BY m.""Sku"" ASC";

        var cn = _session.Connection;
        var rows = await cn.QueryAsync<MaterialListaItemDto>(
            sql,
            new { TenantId = tenantId },
            _session.Transaction);

        return rows.ToList();
    }

    public async Task<MaterialDetalleDto?> ObtenerPorTenantAsync(long idMaterial, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT
                m.""Id"" AS IdMaterial,
                m.""Sku"",
                m.""Nombre"",
                m.""Descripcion"",
                m.""CategoriaId"",
                cat.""Nombre"" AS CategoriaNombre,
                m.""UnidadMedidaId"",
                um.""Codigo"" AS UnidadMedidaCodigo,
                um.""Nombre"" AS UnidadMedidaNombre,
                m.""FotoUrl"",
                m.""Norma"",
                m.""Material"" AS MaterialTipo,
                m.""Espesor"",
                m.""Largo"",
                m.""Ancho"",
                m.""Alto"",
                m.""Diametro"",
                m.""PrecioReferencia"",
                m.""MonedaReferencia"",
                m.""MermaPorcentaje"",
                CASE WHEN m.""bEsConsumible"" = 1 THEN true ELSE false END AS EsConsumible,
                CASE WHEN m.""bEsInventariable"" = 1 THEN true ELSE false END AS EsInventariable
            FROM public.""Material"" m
            LEFT JOIN public.""CategoriaMaterial"" cat
                   ON cat.""Id"" = m.""CategoriaId""
                  AND cat.""TenantId"" = m.""TenantId""
                  AND COALESCE(cat.""bHabilitado"", 1) = 1
            LEFT JOIN public.""UnidadMedida"" um
                   ON um.""Id"" = m.""UnidadMedidaId""
                  AND um.""TenantId"" = m.""TenantId""
                  AND COALESCE(um.""bHabilitado"", 1) = 1
            WHERE m.""Id"" = @Id
              AND m.""TenantId"" = @TenantId
              AND COALESCE(m.""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.QueryFirstOrDefaultAsync<MaterialDetalleDto>(
            sql,
            new { Id = idMaterial, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> ExisteSkuOtroAsync(long tenantId, string skuNormalizado, long? excluirId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""Material"" m
                WHERE m.""TenantId"" = @TenantId
                  AND COALESCE(m.""bHabilitado"", 1) = 1
                  AND LOWER(TRIM(m.""Sku"")) = @Sku
                  AND (@ExcluirId IS NULL OR m.""Id"" <> @ExcluirId)
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { TenantId = tenantId, Sku = skuNormalizado, ExcluirId = excluirId },
            _session.Transaction);
    }

    public async Task<bool> TieneMovimientoStockActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""MovimientoStock"" ms
                WHERE ms.""MaterialId"" = @MaterialId
                  AND ms.""TenantId"" = @TenantId
                  AND COALESCE(ms.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { MaterialId = materialId, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<bool> TieneMaterialProveedorActivoAsync(long materialId, long tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT EXISTS (
                SELECT 1
                FROM public.""MaterialProveedor"" mp
                WHERE mp.""MaterialId"" = @MaterialId
                  AND mp.""TenantId"" = @TenantId
                  AND COALESCE(mp.""bHabilitado"", 1) = 1
            )";

        var cn = _session.Connection;
        return await cn.QuerySingleAsync<bool>(
            sql,
            new { MaterialId = materialId, TenantId = tenantId },
            _session.Transaction);
    }

    public async Task<long> InsertarAsync(MaterialInsertRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO public.""Material"" (
                ""TenantId"", ""Sku"", ""Nombre"", ""Descripcion"", ""CategoriaId"", ""UnidadMedidaId"",
                ""FotoUrl"", ""Norma"", ""Material"", ""Espesor"", ""Largo"", ""Ancho"", ""Alto"", ""Diametro"",
                ""PrecioReferencia"", ""MonedaReferencia"", ""MermaPorcentaje"",
                ""bEsConsumible"", ""bEsInventariable"", ""bHabilitado"", ""UsuarioCreacion""
            )
            VALUES (
                @TenantId, @Sku, @Nombre, @Descripcion, @CategoriaId, @UnidadMedidaId,
                @FotoUrl, @Norma, @Material, @Espesor, @Largo, @Ancho, @Alto, @Diametro,
                @PrecioReferencia, @MonedaReferencia, @MermaPorcentaje,
                @EsConsumible, @EsInventariable, 1, @UsuarioCreacion
            )
            RETURNING ""Id""";

        var cn = _session.Connection;
        return await cn.ExecuteScalarAsync<long>(sql, row, _session.Transaction);
    }

    public async Task<int> ActualizarAsync(MaterialUpdateRow row, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Material""
            SET ""Sku"" = @Sku,
                ""Nombre"" = @Nombre,
                ""Descripcion"" = @Descripcion,
                ""CategoriaId"" = @CategoriaId,
                ""UnidadMedidaId"" = @UnidadMedidaId,
                ""FotoUrl"" = @FotoUrl,
                ""Norma"" = @Norma,
                ""Material"" = @Material,
                ""Espesor"" = @Espesor,
                ""Largo"" = @Largo,
                ""Ancho"" = @Ancho,
                ""Alto"" = @Alto,
                ""Diametro"" = @Diametro,
                ""PrecioReferencia"" = @PrecioReferencia,
                ""MonedaReferencia"" = @MonedaReferencia,
                ""MermaPorcentaje"" = @MermaPorcentaje,
                ""bEsConsumible"" = @EsConsumible,
                ""bEsInventariable"" = @EsInventariable,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @Id
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(sql, row, _session.Transaction);
    }

    public async Task<int> MarcarInhabilitadoAsync(long materialId, long tenantId, long usuarioModificacion, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE public.""Material""
            SET ""bHabilitado"" = 0,
                ""FechaModificacion"" = NOW(),
                ""UsuarioModificacion"" = @UsuarioModificacion
            WHERE ""Id"" = @MaterialId
              AND ""TenantId"" = @TenantId
              AND COALESCE(""bHabilitado"", 1) = 1";

        var cn = _session.Connection;
        return await cn.ExecuteAsync(
            sql,
            new { MaterialId = materialId, TenantId = tenantId, UsuarioModificacion = usuarioModificacion },
            _session.Transaction);
    }
}
