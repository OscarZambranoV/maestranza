using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IMaterialProveedorServicio
{
    Task<IReadOnlyList<MaterialProveedorItemDto>> ListarPorMaterialAsync(long materialId, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(MaterialProveedorGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long id, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class MaterialProveedorGuardarParametros
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public long MaterialId { get; init; }
    public long ProveedorId { get; init; }
    public decimal PrecioActual { get; init; }
    public string Moneda { get; init; } = "CLP";
    public string? CodigoProveedor { get; init; }
    public int? LeadTimeDias { get; init; }
    public bool EsPreferido { get; init; }
    public string? Notas { get; init; }
}

public sealed class MaterialProveedorServicio : IMaterialProveedorServicio
{
    private readonly IMaterialProveedorRepositorio _repo;
    private readonly IMaterialRepositorio _materialRepo;
    private readonly IProveedorRepositorio _proveedorRepo;
    private readonly IDbSession _session;

    public MaterialProveedorServicio(
        IMaterialProveedorRepositorio repo,
        IMaterialRepositorio materialRepo,
        IProveedorRepositorio proveedorRepo,
        IDbSession session)
    {
        _repo = repo;
        _materialRepo = materialRepo;
        _proveedorRepo = proveedorRepo;
        _session = session;
    }

    public Task<IReadOnlyList<MaterialProveedorItemDto>> ListarPorMaterialAsync(long materialId, long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarPorMaterialAsync(materialId, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(MaterialProveedorGuardarParametros p, CancellationToken cancellationToken = default)
    {
        if (p.MaterialId <= 0)
            return ResultadoServicio<long>.Fail("Debe indicar el material.");

        if (p.ProveedorId <= 0)
            return ResultadoServicio<long>.Fail("Debe indicar el proveedor.");

        var material = await _materialRepo.ObtenerPorTenantAsync(p.MaterialId, p.TenantId, cancellationToken);
        if (material is null)
            return ResultadoServicio<long>.Fail("El material no existe o no pertenece a esta empresa.");

        var proveedor = await _proveedorRepo.ObtenerPorTenantAsync(p.ProveedorId, p.TenantId, cancellationToken);
        if (proveedor is null)
            return ResultadoServicio<long>.Fail("El proveedor no existe o no pertenece a esta empresa.");

        if (p.PrecioActual < 0)
            return ResultadoServicio<long>.Fail("El precio no puede ser negativo.");

        if (p.LeadTimeDias.HasValue && p.LeadTimeDias.Value < 0)
            return ResultadoServicio<long>.Fail("El lead time no puede ser negativo.");

        if (p.Id <= 0)
        {
            if (await _repo.ExisteCombinacionMaterialProveedorAsync(p.TenantId, p.MaterialId, p.ProveedorId, null, cancellationToken))
                return ResultadoServicio<long>.Fail("Ya existe esta combinacion de material y proveedor.");
        }
        else
        {
            if (await _repo.ExisteCombinacionMaterialProveedorAsync(p.TenantId, p.MaterialId, p.ProveedorId, p.Id, cancellationToken))
                return ResultadoServicio<long>.Fail("Ya existe esta combinacion de material y proveedor.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.EsPreferido)
            {
                await _repo.DesmarcarPreferidosAsync(p.MaterialId, p.TenantId, p.UsuarioAccion, cancellationToken);
            }

            if (p.Id <= 0)
            {
                var inserted = await _repo.InsertarAsync(new MaterialProveedorInsertRow
                {
                    TenantId = p.TenantId,
                    MaterialId = p.MaterialId,
                    ProveedorId = p.ProveedorId,
                    PrecioActual = p.PrecioActual,
                    Moneda = p.Moneda ?? "CLP",
                    CodigoProveedor = string.IsNullOrWhiteSpace(p.CodigoProveedor) ? null : p.CodigoProveedor.Trim(),
                    LeadTimeDias = p.LeadTimeDias,
                    EsPreferido = p.EsPreferido ? 1 : 0,
                    Notas = string.IsNullOrWhiteSpace(p.Notas) ? null : p.Notas.Trim(),
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);

                if (inserted <= 0)
                {
                    if (started) { _session.Rollback(); started = false; }
                    return ResultadoServicio<long>.Fail("No se pudo guardar el proveedor del material.");
                }

                if (started) _session.Commit();
                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repo.ActualizarAsync(new MaterialProveedorUpdateRow
            {
                Id = p.Id,
                TenantId = p.TenantId,
                MaterialId = p.MaterialId,
                PrecioActual = p.PrecioActual,
                Moneda = p.Moneda ?? "CLP",
                CodigoProveedor = string.IsNullOrWhiteSpace(p.CodigoProveedor) ? null : p.CodigoProveedor.Trim(),
                LeadTimeDias = p.LeadTimeDias,
                EsPreferido = p.EsPreferido ? 1 : 0,
                Notas = string.IsNullOrWhiteSpace(p.Notas) ? null : p.Notas.Trim(),
                UsuarioModificacion = p.UsuarioAccion
            }, cancellationToken);

            if (actualizado <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<long>.Fail("No se encontro el registro o ya no esta disponible.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<long>.Ok(p.Id);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(long id, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
            return ResultadoServicio<bool>.Fail("Identificador invalido.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var filas = await _repo.MarcarInhabilitadoAsync(id, tenantId, usuarioAccion, cancellationToken);
            if (filas <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<bool>.Fail("No se encontro el registro o no pertenece a esta empresa.");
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
