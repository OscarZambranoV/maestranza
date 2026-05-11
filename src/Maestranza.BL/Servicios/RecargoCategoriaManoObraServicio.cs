using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IRecargoCategoriaManoObraServicio
{
    Task<IReadOnlyList<RecargoCategoriaManoObraListaItemDto>> ListarAsync(long categoriaManoObraId, long tenantId, CancellationToken cancellationToken = default);

    Task<RecargoCategoriaManoObraListaItemDto?> ObtenerAsync(long idRecargo, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(RecargoCategoriaManoObraGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idRecargo, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class RecargoCategoriaManoObraGuardarParametros
{
    public long IdRecargo { get; init; }
    public long TenantId { get; init; }
    public long CategoriaManoObraId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal Porcentaje { get; init; }
    public string? Descripcion { get; init; }
    public bool EsAutomatico { get; init; }
}

public sealed class RecargoCategoriaManoObraServicio : IRecargoCategoriaManoObraServicio
{
    private readonly IRecargoCategoriaManoObraRepositorio _repo;
    private readonly IDbSession _session;

    public RecargoCategoriaManoObraServicio(IRecargoCategoriaManoObraRepositorio repo, IDbSession session)
    {
        _repo = repo;
        _session = session;
    }

    public Task<IReadOnlyList<RecargoCategoriaManoObraListaItemDto>> ListarAsync(long categoriaManoObraId, long tenantId, CancellationToken cancellationToken = default) =>
        _repo.ListarPorCategoriaAsync(categoriaManoObraId, tenantId, cancellationToken);

    public Task<RecargoCategoriaManoObraListaItemDto?> ObtenerAsync(long idRecargo, long tenantId, CancellationToken cancellationToken = default) =>
        idRecargo <= 0
            ? Task.FromResult<RecargoCategoriaManoObraListaItemDto?>(null)
            : _repo.ObtenerPorTenantAsync(idRecargo, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(RecargoCategoriaManoObraGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del recargo es obligatorio.");
        }

        if (nombre.Length > 160)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 160 caracteres.");
        }

        if (p.CategoriaManoObraId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar una categoria de mano de obra.");
        }

        if (p.Porcentaje < 0)
        {
            return ResultadoServicio<long>.Fail("El porcentaje no puede ser negativo.");
        }

        long? excluirId = p.IdRecargo <= 0 ? null : p.IdRecargo;
        if (await _repo.ExisteNombreOtroAsync(p.CategoriaManoObraId, p.TenantId, nombre.ToLowerInvariant(), excluirId, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un recargo con ese nombre en esta categoria.");
        }

        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            long id;
            if (p.IdRecargo <= 0)
            {
                id = await _repo.InsertarAsync(new RecargoCategoriaManoObraInsertRow
                {
                    TenantId = p.TenantId,
                    CategoriaManoObraId = p.CategoriaManoObraId,
                    Nombre = nombre,
                    Porcentaje = p.Porcentaje,
                    Descripcion = descripcion,
                    EsAutomatico = p.EsAutomatico,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repo.ActualizarAsync(new RecargoCategoriaManoObraUpdateRow
                {
                    Id = p.IdRecargo,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Porcentaje = p.Porcentaje,
                    Descripcion = descripcion,
                    EsAutomatico = p.EsAutomatico,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el recargo o ya no esta disponible.");
                }

                id = p.IdRecargo;
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(id);
        }
        catch
        {
            if (started)
            {
                _session.Rollback();
            }

            throw;
        }
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(long idRecargo, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default)
    {
        if (idRecargo <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var recargo = await _repo.ObtenerPorTenantAsync(idRecargo, tenantId, cancellationToken);
        if (recargo is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el recargo o no pertenece a esta empresa.");
        }

        var rows = await _repo.MarcarInhabilitadoAsync(idRecargo, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el recargo o no pertenece a esta empresa.");
    }
}