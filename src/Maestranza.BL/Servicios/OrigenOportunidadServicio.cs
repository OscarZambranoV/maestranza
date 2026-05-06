using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IOrigenOportunidadServicio
{
    Task<IReadOnlyList<OrigenOportunidadListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<OrigenOportunidadListaItemDto?> ObtenerAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(OrigenOportunidadGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idOrigen, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class OrigenOportunidadGuardarParametros
{
    public long IdOrigen { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
}

public sealed class OrigenOportunidadServicio : IOrigenOportunidadServicio
{
    private readonly IOrigenOportunidadRepositorio _repository;
    private readonly IDbSession _session;

    public OrigenOportunidadServicio(IOrigenOportunidadRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<OrigenOportunidadListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<OrigenOportunidadListaItemDto?> ObtenerAsync(long idOrigen, long tenantId, CancellationToken cancellationToken = default) =>
        idOrigen <= 0
            ? Task.FromResult<OrigenOportunidadListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idOrigen, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(OrigenOportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var nombre = (p.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del origen es obligatorio.");
        }

        if (nombre.Length > 120)
        {
            return ResultadoServicio<long>.Fail("El nombre del origen supera los 120 caracteres.");
        }

        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();

        if (await _repository.ExisteNombreOtroAsync(
                p.TenantId,
                nombre.ToLowerInvariant(),
                p.IdOrigen <= 0 ? null : p.IdOrigen,
                cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un origen con ese nombre en esta empresa.");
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
            if (p.IdOrigen <= 0)
            {
                id = await _repository.InsertarAsync(new OrigenOportunidadInsertRow
                {
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new OrigenOportunidadUpdateRow
                {
                    Id = p.IdOrigen,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro el origen o ya no esta disponible.");
                }

                id = p.IdOrigen;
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

    public async Task<ResultadoServicio<bool>> EliminarAsync(
        long idOrigen,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idOrigen <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        if (await _repository.EstaUsadoPorOportunidadAsync(idOrigen, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar el origen porque esta usado por oportunidades.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idOrigen, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el origen o no pertenece a esta empresa.");
    }
}
