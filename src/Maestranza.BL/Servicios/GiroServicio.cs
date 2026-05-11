using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IGiroServicio
{
    Task<IReadOnlyList<GiroListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<GiroListaItemDto?> ObtenerAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(GiroGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> CambiarFavoritoAsync(GiroFavoritoParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idGiro, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class GiroGuardarParametros
{
    public long IdGiro { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? Descripcion { get; init; }
    public int Orden { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
}

public sealed class GiroFavoritoParametros
{
    public long IdGiro { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public bool EsFavorito { get; init; }
    public int OrdenFavorito { get; init; }
}

public sealed class GiroServicio : IGiroServicio
{
    private readonly IGiroRepositorio _repository;
    private readonly IDbSession _session;

    public GiroServicio(IGiroRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<GiroListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<GiroListaItemDto?> ObtenerAsync(long idGiro, long tenantId, CancellationToken cancellationToken = default) =>
        idGiro <= 0
            ? Task.FromResult<GiroListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idGiro, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(GiroGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del giro es obligatorio.");
        }

        if (nombre.Length > 160)
        {
            return ResultadoServicio<long>.Fail("El nombre del giro supera los 160 caracteres.");
        }

        var codigo = string.IsNullOrWhiteSpace(p.Codigo) ? null : p.Codigo.Trim();
        if (codigo is { Length: > 80 })
        {
            return ResultadoServicio<long>.Fail("El codigo del giro supera los 80 caracteres.");
        }

        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();
        var ordenFavorito = p.EsFavorito ? Math.Max(0, p.OrdenFavorito) : 0;

        if (await _repository.ExisteNombreOtroAsync(
                p.TenantId,
                nombre.ToLowerInvariant(),
                p.IdGiro <= 0 ? null : p.IdGiro,
                cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un giro con ese nombre en esta empresa.");
        }

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            long id;
            if (p.IdGiro <= 0)
            {
                id = await _repository.InsertarAsync(new GiroInsertRow
                {
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Codigo = codigo,
                    Descripcion = descripcion,
                    Orden = p.Orden,
                    EsFavorito = p.EsFavorito,
                    OrdenFavorito = ordenFavorito,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new GiroUpdateRow
                {
                    Id = p.IdGiro,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Codigo = codigo,
                    Descripcion = descripcion,
                    Orden = p.Orden,
                    EsFavorito = p.EsFavorito,
                    OrdenFavorito = ordenFavorito,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el giro o ya no esta disponible.");
                }

                id = p.IdGiro;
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

    public async Task<ResultadoServicio<bool>> CambiarFavoritoAsync(GiroFavoritoParametros p, CancellationToken cancellationToken = default)
    {
        if (p.IdGiro <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var rows = await _repository.ActualizarFavoritoAsync(new GiroFavoritoUpdateRow
        {
            Id = p.IdGiro,
            TenantId = p.TenantId,
            EsFavorito = p.EsFavorito,
            OrdenFavorito = p.EsFavorito ? Math.Max(0, p.OrdenFavorito) : 0,
            UsuarioModificacion = p.UsuarioAccion
        }, cancellationToken).ConfigureAwait(false);

        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el giro o no pertenece a esta empresa.");
    }

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idGiro,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idGiro <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (await _repository.EstaUsadoPorProveedorAsync(idGiro, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar el giro porque esta usado por proveedores.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idGiro, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el giro o no pertenece a esta empresa.");
    }
}
