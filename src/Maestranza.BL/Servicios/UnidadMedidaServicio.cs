using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IUnidadMedidaServicio
{
    Task<IReadOnlyList<UnidadMedidaListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<UnidadMedidaListaItemDto?> ObtenerAsync(long idUnidadMedida, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(UnidadMedidaGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idUnidadMedida, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class UnidadMedidaGuardarParametros
{
    public long IdUnidadMedida { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string Tipo { get; init; } = string.Empty;
    public int Decimales { get; init; }
}

public sealed class UnidadMedidaServicio : IUnidadMedidaServicio
{
    private static readonly string[] TiposValidos = { "Peso", "Longitud", "Area", "Volumen", "Tiempo", "Cantidad", "Otro" };

    private readonly IUnidadMedidaRepositorio _repository;
    private readonly IDbSession _session;

    public UnidadMedidaServicio(IUnidadMedidaRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<UnidadMedidaListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<UnidadMedidaListaItemDto?> ObtenerAsync(long idUnidadMedida, long tenantId, CancellationToken cancellationToken = default) =>
        idUnidadMedida <= 0
            ? Task.FromResult<UnidadMedidaListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idUnidadMedida, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(UnidadMedidaGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var codigo = (p.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        var nombre = (p.Nombre ?? string.Empty).Trim();

        if (p.IdUnidadMedida <= 0 && codigo.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El codigo de la unidad de medida es obligatorio al crear.");
        }

        if (codigo.Length > 20)
        {
            return ResultadoServicio<long>.Fail("El codigo supera los 20 caracteres.");
        }

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre de la unidad de medida es obligatorio.");
        }

        if (nombre.Length > 120)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 120 caracteres.");
        }

        var tipo = (p.Tipo ?? string.Empty).Trim();
        if (!TiposValidos.Contains(tipo))
        {
            return ResultadoServicio<long>.Fail("El tipo seleccionado no es valido.");
        }

        if (p.Decimales < 0)
        {
            return ResultadoServicio<long>.Fail("Los decimales no pueden ser negativos.");
        }

        if (p.IdUnidadMedida <= 0 && await _repository.ExisteCodigoOtroAsync(p.TenantId, codigo, null, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe una unidad de medida con ese codigo en esta empresa.");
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
            if (p.IdUnidadMedida <= 0)
            {
                id = await _repository.InsertarAsync(new UnidadMedidaInsertRow
                {
                    TenantId = p.TenantId,
                    Codigo = codigo,
                    Nombre = nombre,
                    Tipo = tipo,
                    Decimales = p.Decimales,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new UnidadMedidaUpdateRow
                {
                    Id = p.IdUnidadMedida,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Tipo = tipo,
                    Decimales = p.Decimales,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro la unidad de medida o ya no esta disponible.");
                }

                id = p.IdUnidadMedida;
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
        long idUnidadMedida,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idUnidadMedida <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var um = await _repository.ObtenerPorTenantAsync(idUnidadMedida, tenantId, cancellationToken);
        if (um is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro la unidad de medida o no pertenece a esta empresa.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idUnidadMedida, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro la unidad de medida o no pertenece a esta empresa.");
    }
}
