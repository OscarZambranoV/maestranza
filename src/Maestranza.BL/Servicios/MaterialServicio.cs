using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IMaterialServicio
{
    Task<IReadOnlyList<MaterialListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<MaterialDetalleDto?> ObtenerAsync(long idMaterial, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(MaterialGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idMaterial, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class MaterialGuardarParametros
{
    public long IdMaterial { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Sku { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long? CategoriaId { get; init; }
    public long UnidadMedidaId { get; init; }
    public string? FotoUrl { get; init; }
    public string? Norma { get; init; }
    public string? MaterialTipo { get; init; }
    public decimal? Espesor { get; init; }
    public decimal? Largo { get; init; }
    public decimal? Ancho { get; init; }
    public decimal? Alto { get; init; }
    public decimal? Diametro { get; init; }
    public decimal PrecioReferencia { get; init; }
    public string MonedaReferencia { get; init; } = "CLP";
    public decimal MermaPorcentaje { get; init; }
    public bool EsConsumible { get; init; }
    public bool EsInventariable { get; init; } = true;
}

public sealed class MaterialServicio : IMaterialServicio
{
    private readonly IMaterialRepositorio _repo;
    private readonly ICategoriaMaterialRepositorio _categoriaRepo;
    private readonly IUnidadMedidaRepositorio _unidadMedidaRepo;
    private readonly IMaterialProveedorRepositorio _materialProveedorRepo;
    private readonly IDbSession _session;

    public MaterialServicio(
        IMaterialRepositorio repo,
        ICategoriaMaterialRepositorio categoriaRepo,
        IUnidadMedidaRepositorio unidadMedidaRepo,
        IMaterialProveedorRepositorio materialProveedorRepo,
        IDbSession session)
    {
        _repo = repo;
        _categoriaRepo = categoriaRepo;
        _unidadMedidaRepo = unidadMedidaRepo;
        _materialProveedorRepo = materialProveedorRepo;
        _session = session;
    }

    public Task<IReadOnlyList<MaterialListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarPorTenantAsync(tenantId, cancellationToken);

    public async Task<MaterialDetalleDto?> ObtenerAsync(long idMaterial, long tenantId, CancellationToken cancellationToken = default)
    {
        var material = await _repo.ObtenerPorTenantAsync(idMaterial, tenantId, cancellationToken);
        if (material is null) return null;

        var proveedores = await _materialProveedorRepo.ListarPorMaterialAsync(idMaterial, tenantId, cancellationToken);
        return material with { Proveedores = proveedores };
    }

    public async Task<ResultadoServicio<long>> GuardarAsync(MaterialGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var sku = (p.Sku ?? string.Empty).Trim();
        if (sku.Length == 0)
            return ResultadoServicio<long>.Fail("El SKU es obligatorio.");
        if (sku.Length > 80)
            return ResultadoServicio<long>.Fail("El SKU supera los 80 caracteres.");

        var nombre = (p.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
            return ResultadoServicio<long>.Fail("El nombre es obligatorio.");
        if (nombre.Length > 200)
            return ResultadoServicio<long>.Fail("El nombre supera los 200 caracteres.");

        if (p.UnidadMedidaId <= 0)
            return ResultadoServicio<long>.Fail("Debe seleccionar una unidad de medida.");

        var unidad = await _unidadMedidaRepo.ObtenerPorTenantAsync(p.UnidadMedidaId, p.TenantId, cancellationToken);
        if (unidad is null)
            return ResultadoServicio<long>.Fail("La unidad de medida no existe o no pertenece a esta empresa.");

        if (p.CategoriaId.HasValue && p.CategoriaId.Value > 0)
        {
            var cat = await _categoriaRepo.ObtenerPorTenantAsync(p.CategoriaId.Value, p.TenantId, cancellationToken);
            if (cat is null)
                return ResultadoServicio<long>.Fail("La categoria no existe o no pertenece a esta empresa.");
        }

        if (await _repo.ExisteSkuOtroAsync(p.TenantId, sku.ToLowerInvariant(), p.IdMaterial <= 0 ? null : p.IdMaterial, cancellationToken))
            return ResultadoServicio<long>.Fail("Ya existe un material con ese SKU en esta empresa.");

        if (p.PrecioReferencia < 0)
            return ResultadoServicio<long>.Fail("El precio de referencia no puede ser negativo.");

        if (p.MermaPorcentaje < 0 || p.MermaPorcentaje > 100)
            return ResultadoServicio<long>.Fail("El porcentaje de merma debe estar entre 0 y 100.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdMaterial <= 0)
            {
                var inserted = await _repo.InsertarAsync(new MaterialInsertRow
                {
                    TenantId = p.TenantId,
                    Sku = sku,
                    Nombre = nombre,
                    Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                    CategoriaId = p.CategoriaId,
                    UnidadMedidaId = p.UnidadMedidaId,
                    FotoUrl = string.IsNullOrWhiteSpace(p.FotoUrl) ? null : p.FotoUrl.Trim(),
                    Norma = string.IsNullOrWhiteSpace(p.Norma) ? null : p.Norma.Trim(),
                    Material = string.IsNullOrWhiteSpace(p.MaterialTipo) ? null : p.MaterialTipo.Trim(),
                    Espesor = p.Espesor,
                    Largo = p.Largo,
                    Ancho = p.Ancho,
                    Alto = p.Alto,
                    Diametro = p.Diametro,
                    PrecioReferencia = p.PrecioReferencia,
                    MonedaReferencia = p.MonedaReferencia ?? "CLP",
                    MermaPorcentaje = p.MermaPorcentaje,
                    EsConsumible = p.EsConsumible ? 1 : 0,
                    EsInventariable = p.EsInventariable ? 1 : 0,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);

                if (inserted <= 0)
                {
                    if (started) { _session.Rollback(); started = false; }
                    return ResultadoServicio<long>.Fail("No se pudo guardar el material.");
                }

                if (started) _session.Commit();
                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repo.ActualizarAsync(new MaterialUpdateRow
            {
                Id = p.IdMaterial,
                TenantId = p.TenantId,
                Sku = sku,
                Nombre = nombre,
                Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                CategoriaId = p.CategoriaId,
                UnidadMedidaId = p.UnidadMedidaId,
                FotoUrl = string.IsNullOrWhiteSpace(p.FotoUrl) ? null : p.FotoUrl.Trim(),
                Norma = string.IsNullOrWhiteSpace(p.Norma) ? null : p.Norma.Trim(),
                Material = string.IsNullOrWhiteSpace(p.MaterialTipo) ? null : p.MaterialTipo.Trim(),
                Espesor = p.Espesor,
                Largo = p.Largo,
                Ancho = p.Ancho,
                Alto = p.Alto,
                Diametro = p.Diametro,
                PrecioReferencia = p.PrecioReferencia,
                MonedaReferencia = p.MonedaReferencia ?? "CLP",
                MermaPorcentaje = p.MermaPorcentaje,
                EsConsumible = p.EsConsumible ? 1 : 0,
                EsInventariable = p.EsInventariable ? 1 : 0,
                UsuarioModificacion = p.UsuarioAccion
            }, cancellationToken);

            if (actualizado <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<long>.Fail("No se encontro el material o ya no esta disponible.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<long>.Ok(p.IdMaterial);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(long idMaterial, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idMaterial <= 0)
            return ResultadoServicio<bool>.Fail("Identificador invalido.");

        if (await _repo.TieneMovimientoStockActivoAsync(idMaterial, tenantId, cancellationToken))
            return ResultadoServicio<bool>.Fail("No se puede eliminar el material porque tiene movimientos de stock asociados.");

        if (await _repo.TieneMaterialProveedorActivoAsync(idMaterial, tenantId, cancellationToken))
            return ResultadoServicio<bool>.Fail("No se puede eliminar el material porque tiene proveedores asociados. Elimine primero los proveedores del material.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var filas = await _repo.MarcarInhabilitadoAsync(idMaterial, tenantId, usuarioAccion, cancellationToken);
            if (filas <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<bool>.Fail("No se encontro el material o no pertenece a esta empresa.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<bool>.Ok(true);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }
}
