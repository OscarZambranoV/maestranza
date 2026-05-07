using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface ICategoriaMaterialServicio
{
    Task<IReadOnlyList<CategoriaMaterialListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<CategoriaMaterialDetalleDto?> ObtenerAsync(long idCategoria, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(CategoriaMaterialGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idCategoria, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class CategoriaMaterialGuardarParametros
{
    public long IdCategoria { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public long? CategoriaPadreId { get; init; }
}

public sealed class CategoriaMaterialServicio : ICategoriaMaterialServicio
{
    private readonly ICategoriaMaterialRepositorio _repo;
    private readonly IDbSession _session;

    public CategoriaMaterialServicio(ICategoriaMaterialRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<CategoriaMaterialListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<CategoriaMaterialDetalleDto?> ObtenerAsync(long idCategoria, long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ObtenerPorTenantAsync(idCategoria, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(CategoriaMaterialGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
            return ResultadoServicio<long>.Fail("El nombre es obligatorio.");
        if (nombre.Length > 160)
            return ResultadoServicio<long>.Fail("El nombre supera los 160 caracteres.");

        var codigo = string.IsNullOrWhiteSpace(p.Codigo) ? null : p.Codigo.Trim();
        if (codigo is { Length: > 80 })
            return ResultadoServicio<long>.Fail("El codigo supera los 80 caracteres.");

        if (p.CategoriaPadreId.HasValue && p.CategoriaPadreId.Value > 0 && p.IdCategoria > 0 && p.CategoriaPadreId.Value == p.IdCategoria)
            return ResultadoServicio<long>.Fail("Una categoria no puede ser padre de si misma.");

        if (p.CategoriaPadreId.HasValue && p.CategoriaPadreId.Value > 0)
        {
            var padre = await _repo.ObtenerPorTenantAsync(p.CategoriaPadreId.Value, p.TenantId, cancellationToken);
            if (padre is null)
                return ResultadoServicio<long>.Fail("La categoria padre no existe o no pertenece a esta empresa.");

            if (padre.CategoriaPadreId.HasValue && padre.CategoriaPadreId.Value > 0)
                return ResultadoServicio<long>.Fail("Solo se permiten 2 niveles. Seleccione una categoria principal.");

            if (p.IdCategoria > 0 && await _repo.TieneSubcategoriasAsync(p.IdCategoria, p.TenantId, cancellationToken))
                return ResultadoServicio<long>.Fail("Esta categoria ya tiene subcategorias. No puede convertirse en subcategoria.");
        }

        if (await _repo.ExisteNombreOtroAsync(p.TenantId, nombre.ToLowerInvariant(), p.CategoriaPadreId, p.IdCategoria <= 0 ? null : p.IdCategoria, cancellationToken))
            return ResultadoServicio<long>.Fail("Ya existe una categoria con ese nombre en el mismo nivel.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.IdCategoria <= 0)
            {
                var inserted = await _repo.InsertarAsync(new CategoriaMaterialInsertRow
                {
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Codigo = codigo,
                    Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                    CategoriaPadreId = p.CategoriaPadreId,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);

                if (inserted <= 0)
                {
                    if (started) { _session.Rollback(); started = false; }
                    return ResultadoServicio<long>.Fail("No se pudo guardar la categoria.");
                }

                if (started) _session.Commit();
                return ResultadoServicio<long>.Ok(inserted);
            }

            var actualizado = await _repo.ActualizarAsync(new CategoriaMaterialUpdateRow
            {
                Id = p.IdCategoria,
                TenantId = p.TenantId,
                Nombre = nombre,
                Codigo = codigo,
                Descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim(),
                CategoriaPadreId = p.CategoriaPadreId,
                UsuarioModificacion = p.UsuarioAccion
            }, cancellationToken);

            if (actualizado <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<long>.Fail("No se encontro la categoria o ya no esta disponible.");
            }

            if (started) _session.Commit();
            return ResultadoServicio<long>.Ok(p.IdCategoria);
        }
        catch
        {
            if (started) _session.Rollback();
            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(long idCategoria, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idCategoria <= 0)
            return ResultadoServicio<bool>.Fail("Identificador invalido.");

        if (await _repo.TieneMaterialesAsociadosAsync(idCategoria, tenantId, cancellationToken))
            return ResultadoServicio<bool>.Fail("No se puede eliminar la categoria porque tiene materiales asociados.");

        if (await _repo.TieneSubcategoriasAsync(idCategoria, tenantId, cancellationToken))
            return ResultadoServicio<bool>.Fail("No se puede eliminar la categoria porque tiene subcategorias.");

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var filas = await _repo.MarcarInhabilitadoAsync(idCategoria, tenantId, usuarioAccion, cancellationToken);
            if (filas <= 0)
            {
                if (started) { _session.Rollback(); started = false; }
                return ResultadoServicio<bool>.Fail("No se encontro la categoria o no pertenece a esta empresa.");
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
