using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IEstadoOportunidadServicio
{
    Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<EstadoOportunidadListaItemDto?> ObtenerAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(EstadoOportunidadGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idEstado, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class EstadoOportunidadGuardarParametros
{
    public long IdEstado { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public int Orden { get; init; }
    public bool bEsEstadoSistema { get; init; }
    public bool bEsEstadoFinal { get; init; }
    public string? Color { get; init; }
    public string? Descripcion { get; init; }
}

public sealed class EstadoOportunidadServicio : IEstadoOportunidadServicio
{
    private readonly IEstadoOportunidadRepositorio _repository;
    private readonly IDbSession _session;

    public EstadoOportunidadServicio(IEstadoOportunidadRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<EstadoOportunidadListaItemDto?> ObtenerAsync(long idEstado, long tenantId, CancellationToken cancellationToken = default) =>
        idEstado <= 0
            ? Task.FromResult<EstadoOportunidadListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idEstado, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(EstadoOportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var codigo = (p.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        var nombre = (p.Nombre ?? string.Empty).Trim();

        if (p.IdEstado <= 0 && codigo.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El codigo del estado es obligatorio.");
        }

        if (codigo.Length > 60)
        {
            return ResultadoServicio<long>.Fail("El codigo supera los 60 caracteres.");
        }

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre del estado es obligatorio.");
        }

        if (nombre.Length > 120)
        {
            return ResultadoServicio<long>.Fail("El nombre del estado supera los 120 caracteres.");
        }

        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();
        var color = string.IsNullOrWhiteSpace(p.Color) ? null : p.Color.Trim();

        if (p.IdEstado <= 0 && await _repository.ExisteCodigoOtroAsync(p.TenantId, codigo, null, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe un estado con ese codigo en esta empresa.");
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
            if (p.IdEstado <= 0)
            {
                id = await _repository.InsertarAsync(new EstadoOportunidadInsertRow
                {
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Orden = p.Orden,
                    bEsEstadoSistema = p.bEsEstadoSistema,
                    bEsEstadoFinal = p.bEsEstadoFinal,
                    Color = color,
                    Descripcion = descripcion,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new EstadoOportunidadUpdateRow
                {
                    Id = p.IdEstado,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Orden = p.Orden,
                    bEsEstadoFinal = p.bEsEstadoFinal,
                    Color = color,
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

                    return ResultadoServicio<long>.Fail("No se encontro el estado o ya no esta disponible.");
                }

                id = p.IdEstado;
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
        long idEstado,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idEstado <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var estado = await _repository.ObtenerPorTenantAsync(idEstado, tenantId, cancellationToken);
        if (estado is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro el estado o no pertenece a esta empresa.");
        }

        if (estado.bEsEstadoSistema)
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar un estado del sistema. Deshabilitelo si no lo necesita.");
        }

        if (await _repository.EstaUsadoPorOportunidadAsync(idEstado, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar el estado porque esta usado por oportunidades.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idEstado, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro el estado o no pertenece a esta empresa.");
    }
}
