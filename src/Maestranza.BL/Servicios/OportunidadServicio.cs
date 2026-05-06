using Maestranza.Compartido.Comercial;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IOportunidadServicio
{
    Task<IReadOnlyList<ClienteSelectorDto>> ListarClientesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OportunidadOrigenDto>> ListarOrigenesAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarEstadosAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OportunidadListItemDto>> ListarRecientesAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(OportunidadGuardarParametros p, CancellationToken cancellationToken = default);
}

public sealed class OportunidadGuardarParametros
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public long ClienteId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? ContactoNombre { get; init; }
    public long? OrigenOportunidadId { get; init; }
    public string? OrigenDetalle { get; init; }
    public string? CodigoReferencia { get; init; }
    public string? TelefonoContacto { get; init; }
    public DateOnly? PlazoRespuesta { get; init; }
    public int? PlazoEjecucionDiasHabiles { get; init; }
    public DateOnly? FechaEstimadaInicio { get; init; }
    public DateOnly? FechaEstimadaEntrega { get; init; }
    public long EstadoOportunidadId { get; init; }
}

public sealed class OportunidadServicio : IOportunidadServicio
{
    private readonly IOportunidadRepositorio _oportunidadRepositorio;
    private readonly IClienteListaRepositorio _clienteListaRepositorio;
    private readonly IEstadoOportunidadRepositorio _estadoOportunidadRepositorio;
    private readonly IDbSession _session;

    public OportunidadServicio(
        IOportunidadRepositorio oportunidadRepositorio,
        IClienteListaRepositorio clienteListaRepositorio,
        IEstadoOportunidadRepositorio estadoOportunidadRepositorio,
        IDbSession session)
    {
        _oportunidadRepositorio = oportunidadRepositorio;
        _clienteListaRepositorio = clienteListaRepositorio;
        _estadoOportunidadRepositorio = estadoOportunidadRepositorio;
        _session = session;
    }

    public Task<IReadOnlyList<ClienteSelectorDto>> ListarClientesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _clienteListaRepositorio.ListarActivosPorTenantAsync(tenantId, cancellationToken);

    public async Task<IReadOnlyList<OportunidadOrigenDto>> ListarOrigenesAsync(long tenantId, CancellationToken cancellationToken = default) =>
        await _oportunidadRepositorio.ListarOrigenesPorTenantAsync(tenantId, cancellationToken);

    public async Task<IReadOnlyList<EstadoOportunidadListaItemDto>> ListarEstadosAsync(long tenantId, CancellationToken cancellationToken = default) =>
        await _estadoOportunidadRepositorio.ListarPorTenantAsync(tenantId, cancellationToken);

    public async Task<IReadOnlyList<OportunidadListItemDto>> ListarRecientesAsync(long tenantId, int maxFilas, CancellationToken cancellationToken = default) =>
        await _oportunidadRepositorio.ListarRecientesPorTenantAsync(tenantId, maxFilas, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(OportunidadGuardarParametros p, CancellationToken cancellationToken = default)
    {
        if (p.Titulo.Trim().Length == 0)
        {
            return ResultadoServicio<long>.Fail("Debe ingresar el titulo.");
        }

        if (p.ClienteId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar un cliente.");
        }

        if (!p.OrigenOportunidadId.HasValue || p.OrigenOportunidadId.Value <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar el origen de la oportunidad.");
        }

        if (p.EstadoOportunidadId <= 0)
        {
            return ResultadoServicio<long>.Fail("Debe seleccionar el estado de la oportunidad.");
        }

        if (!(await _oportunidadRepositorio.ExisteClienteEnTenantAsync(p.ClienteId, p.TenantId, cancellationToken)))
        {
            return ResultadoServicio<long>.Fail("El cliente no existe o no pertenece a la empresa actual.");
        }

        if (!(await _oportunidadRepositorio.ExisteOrigenEnTenantAsync(p.OrigenOportunidadId!.Value, p.TenantId, cancellationToken)))
        {
            return ResultadoServicio<long>.Fail("El origen seleccionado no es valido.");
        }

        var estadoCatalogo = await _estadoOportunidadRepositorio.ObtenerPorTenantAsync(p.EstadoOportunidadId, p.TenantId, cancellationToken);
        if (estadoCatalogo is null)
        {
            return ResultadoServicio<long>.Fail("El estado seleccionado no es valido.");
        }

        if (p.FechaEstimadaInicio.HasValue && p.FechaEstimadaEntrega.HasValue
            && p.FechaEstimadaEntrega.Value < p.FechaEstimadaInicio.Value)
        {
            return ResultadoServicio<long>.Fail("La fecha estimada de entrega no puede ser anterior a la fecha de inicio.");
        }

        var descripcionFinal = CombinarDescripcion(p.Descripcion, p.ContactoNombre);

        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            if (p.Id <= 0)
            {
                var insert = new OportunidadInsertar
                {
                    TenantId = p.TenantId,
                    Titulo = p.Titulo.Trim(),
                    Descripcion = string.IsNullOrWhiteSpace(descripcionFinal) ? null : descripcionFinal,
                    ClienteId = p.ClienteId,
                    ContactoClienteId = null,
                    TelefonoContacto = string.IsNullOrWhiteSpace(p.TelefonoContacto) ? null : p.TelefonoContacto.Trim(),
                    CodigoReferencia = string.IsNullOrWhiteSpace(p.CodigoReferencia) ? null : p.CodigoReferencia.Trim(),
                    OrigenOportunidadId = p.OrigenOportunidadId,
                    OrigenDetalle = string.IsNullOrWhiteSpace(p.OrigenDetalle) ? null : p.OrigenDetalle.Trim(),
                    MontoEstimadoCliente = null,
                    CostoEstimadoInterno = null,
                    MargenEstimado = null,
                    MargenPorcentaje = null,
                    Moneda = "CLP",
                    PlazoRespuesta = p.PlazoRespuesta,
                    PlazoEjecucionDiasHabiles = p.PlazoEjecucionDiasHabiles,
                    FechaEstimadaInicio = p.FechaEstimadaInicio,
                    FechaEstimadaEntrega = p.FechaEstimadaEntrega,
                    EstadoOportunidadId = p.EstadoOportunidadId,
                    UsuarioCreacion = p.UsuarioAccion
                };

                var id = await _oportunidadRepositorio.InsertarAsync(insert, cancellationToken);
                if (id <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se pudo registrar la oportunidad. Verifique la conexion a la base de datos.");
                }

                var codigo = $"OPN-{DateTime.Now:yyyy}-{id:D8}";
                if (codigo.Length > 40)
                {
                    codigo = codigo[..40];
                }

                await _oportunidadRepositorio.ActualizarCodigoAsync(id, p.TenantId, codigo, p.UsuarioAccion, cancellationToken);

                if (started)
                {
                    _session.Commit();
                }

                return ResultadoServicio<long>.Ok(id);
            }

            var ecoPersistido = await _oportunidadRepositorio.ObtenerEconomicoSnapshotAsync(p.Id, p.TenantId, cancellationToken);
            if (ecoPersistido is null)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<long>.Fail("No se encontro la oportunidad o ya no esta disponible.");
            }

            var (margenEstimado, margenPorcentaje) = DerivarMargenesOportunidad(
                ecoPersistido.MontoEstimadoCliente,
                ecoPersistido.CostoEstimadoInterno);
            var monedaPersistida = string.IsNullOrWhiteSpace(ecoPersistido.Moneda) ? "CLP" : ecoPersistido.Moneda.Trim();

            var update = new OportunidadActualizar
            {
                Id = p.Id,
                TenantId = p.TenantId,
                UsuarioModificacion = p.UsuarioAccion,
                Titulo = p.Titulo.Trim(),
                Descripcion = string.IsNullOrWhiteSpace(descripcionFinal) ? null : descripcionFinal,
                ClienteId = p.ClienteId,
                ContactoClienteId = null,
                TelefonoContacto = string.IsNullOrWhiteSpace(p.TelefonoContacto) ? null : p.TelefonoContacto.Trim(),
                CodigoReferencia = string.IsNullOrWhiteSpace(p.CodigoReferencia) ? null : p.CodigoReferencia.Trim(),
                OrigenOportunidadId = p.OrigenOportunidadId,
                OrigenDetalle = string.IsNullOrWhiteSpace(p.OrigenDetalle) ? null : p.OrigenDetalle.Trim(),
                MontoEstimadoCliente = ecoPersistido.MontoEstimadoCliente,
                CostoEstimadoInterno = ecoPersistido.CostoEstimadoInterno,
                MargenEstimado = margenEstimado,
                MargenPorcentaje = margenPorcentaje,
                Moneda = monedaPersistida,
                PlazoRespuesta = p.PlazoRespuesta,
                PlazoEjecucionDiasHabiles = p.PlazoEjecucionDiasHabiles,
                FechaEstimadaInicio = p.FechaEstimadaInicio,
                FechaEstimadaEntrega = p.FechaEstimadaEntrega,
                EstadoOportunidadId = p.EstadoOportunidadId
            };

            var ok = await _oportunidadRepositorio.ActualizarAsync(update, cancellationToken);
            if (!ok)
            {
                if (started)
                {
                    _session.Rollback();
                    started = false;
                }

                return ResultadoServicio<long>.Fail("No se encontro la oportunidad o ya no esta disponible.");
            }

            if (started)
            {
                _session.Commit();
            }

            return ResultadoServicio<long>.Ok(p.Id);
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

    /// <summary>
    /// propuestabd.md §11 «Oportunidad»: margen monetario y porcentaje son responsabilidad exclusiva de la BL;
    /// la UI/API no debe replicar la fórmula.
    /// </summary>
    private static (decimal? margenEstimado, decimal? margenPorcentaje) DerivarMargenesOportunidad(
        decimal? montoEstimadoCliente,
        decimal? costoEstimadoInterno)
    {
        if (!(montoEstimadoCliente.HasValue && costoEstimadoInterno.HasValue))
        {
            return (null, null);
        }

        var margen = montoEstimadoCliente.Value - costoEstimadoInterno.Value;
        var margenRounded = decimal.Round(margen, 2, MidpointRounding.AwayFromZero);

        var montoCliente = montoEstimadoCliente.Value;
        if (montoCliente == 0)
        {
            return (margenRounded, null);
        }

        var pct = (margen / montoCliente) * 100m;
        var pctRounded = decimal.Round(pct, 4, MidpointRounding.AwayFromZero);
        return (margenRounded, pctRounded);
    }

    private static string CombinarDescripcion(string? descripcion, string? contactoNombre)
    {
        var body = (descripcion ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(contactoNombre))
        {
            return body;
        }

        var prefijo = "Contacto: " + contactoNombre.Trim();
        return string.IsNullOrEmpty(body) ? prefijo : prefijo + "\n\n" + body;
    }
}
