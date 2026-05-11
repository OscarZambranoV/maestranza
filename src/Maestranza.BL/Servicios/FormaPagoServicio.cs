using Maestranza.Compartido.Comun;
using Maestranza.Compartido.Organizacion;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public interface IFormaPagoServicio
{
    Task<IReadOnlyList<FormaPagoListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default);

    Task<FormaPagoListaItemDto?> ObtenerAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<long>> GuardarAsync(FormaPagoGuardarParametros p, CancellationToken cancellationToken = default);

    Task<ResultadoServicio<bool>> EliminarAsync(long idFormaPago, long tenantId, long usuarioAccion, CancellationToken cancellationToken = default);
}

public sealed class FormaPagoGuardarParametros
{
    public long IdFormaPago { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string Tipo { get; init; } = string.Empty;
    public int? DiasVencimiento { get; init; }
    public decimal? PorcentajeAnticipo { get; init; }
    public int? NumeroCuotas { get; init; }
    public int? IntervaloDiasCuotas { get; init; }
    public string? TextoPlantilla { get; init; }
    public int Orden { get; init; }
}

public sealed class FormaPagoServicio : IFormaPagoServicio
{
    private static readonly string[] TiposValidos = { "Contado", "Credito", "Anticipo", "ContraEntrega", "Mixta", "Otro" };

    private readonly IFormaPagoRepositorio _repository;
    private readonly IDbSession _session;

    public FormaPagoServicio(IFormaPagoRepositorio repository, IDbSession session)
    {
        _repository = repository;
        _session = session;
    }

    public Task<IReadOnlyList<FormaPagoListaItemDto>> ListarAsync(long tenantId, CancellationToken cancellationToken = default) =>
        _repository.ListarPorTenantAsync(tenantId, cancellationToken);

    public Task<FormaPagoListaItemDto?> ObtenerAsync(long idFormaPago, long tenantId, CancellationToken cancellationToken = default) =>
        idFormaPago <= 0
            ? Task.FromResult<FormaPagoListaItemDto?>(null)
            : _repository.ObtenerPorTenantAsync(idFormaPago, tenantId, cancellationToken);

    public async Task<ResultadoServicio<long>> GuardarAsync(FormaPagoGuardarParametros p, CancellationToken cancellationToken = default)
    {
        var codigo = (p.Codigo ?? string.Empty).Trim();
        var nombre = (p.Nombre ?? string.Empty).Trim();
        var tipo = (p.Tipo ?? string.Empty).Trim();
        var descripcion = string.IsNullOrWhiteSpace(p.Descripcion) ? null : p.Descripcion.Trim();
        var textoPlantilla = string.IsNullOrWhiteSpace(p.TextoPlantilla) ? null : p.TextoPlantilla.Trim();

        if (p.IdFormaPago <= 0 && codigo.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El codigo de la forma de pago es obligatorio al crear.");
        }

        if (codigo.Length > 40)
        {
            return ResultadoServicio<long>.Fail("El codigo supera los 40 caracteres.");
        }

        if (nombre.Length == 0)
        {
            return ResultadoServicio<long>.Fail("El nombre de la forma de pago es obligatorio.");
        }

        if (nombre.Length > 120)
        {
            return ResultadoServicio<long>.Fail("El nombre supera los 120 caracteres.");
        }

        if (!TiposValidos.Contains(tipo))
        {
            return ResultadoServicio<long>.Fail("El tipo seleccionado no es valido.");
        }

        if (p.DiasVencimiento.HasValue && p.DiasVencimiento.Value < 0)
        {
            return ResultadoServicio<long>.Fail("Los dias de vencimiento no pueden ser negativos.");
        }

        if (p.PorcentajeAnticipo.HasValue && (p.PorcentajeAnticipo.Value < 0 || p.PorcentajeAnticipo.Value > 100))
        {
            return ResultadoServicio<long>.Fail("El porcentaje de anticipo debe estar entre 0 y 100.");
        }

        if (p.NumeroCuotas.HasValue && p.NumeroCuotas.Value <= 0)
        {
            return ResultadoServicio<long>.Fail("El numero de cuotas debe ser mayor a 0.");
        }

        if (p.IntervaloDiasCuotas.HasValue && p.IntervaloDiasCuotas.Value < 0)
        {
            return ResultadoServicio<long>.Fail("El intervalo de dias entre cuotas no puede ser negativo.");
        }

        if (p.IdFormaPago <= 0 && await _repository.ExisteCodigoOtroAsync(p.TenantId, codigo, null, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe una forma de pago con ese codigo en esta empresa.");
        }

        if (p.IdFormaPago > 0 && await _repository.ExisteCodigoOtroAsync(p.TenantId, codigo, p.IdFormaPago, cancellationToken))
        {
            return ResultadoServicio<long>.Fail("Ya existe otra forma de pago con ese codigo en esta empresa.");
        }

        if (p.IdFormaPago > 0)
        {
            var existente = await _repository.ObtenerPorTenantAsync(p.IdFormaPago, p.TenantId, cancellationToken);
            if (existente is null)
            {
                return ResultadoServicio<long>.Fail("No se encontro la forma de pago o ya no esta disponible.");
            }

            if (existente.EsFormaSistema && codigo.ToUpperInvariant() != existente.Codigo.ToUpperInvariant())
            {
                return ResultadoServicio<long>.Fail("Las formas de pago del sistema no pueden cambiar su codigo.");
            }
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
            if (p.IdFormaPago <= 0)
            {
                id = await _repository.InsertarAsync(new FormaPagoInsertRow
                {
                    TenantId = p.TenantId,
                    Codigo = codigo.ToUpperInvariant(),
                    Nombre = nombre,
                    Descripcion = descripcion,
                    Tipo = tipo,
                    DiasVencimiento = p.DiasVencimiento,
                    PorcentajeAnticipo = p.PorcentajeAnticipo,
                    NumeroCuotas = p.NumeroCuotas,
                    IntervaloDiasCuotas = p.IntervaloDiasCuotas,
                    TextoPlantilla = textoPlantilla,
                    Orden = p.Orden,
                    UsuarioCreacion = p.UsuarioAccion
                }, cancellationToken);
            }
            else
            {
                var rows = await _repository.ActualizarAsync(new FormaPagoUpdateRow
                {
                    Id = p.IdFormaPago,
                    TenantId = p.TenantId,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    Tipo = tipo,
                    DiasVencimiento = p.DiasVencimiento,
                    PorcentajeAnticipo = p.PorcentajeAnticipo,
                    NumeroCuotas = p.NumeroCuotas,
                    IntervaloDiasCuotas = p.IntervaloDiasCuotas,
                    TextoPlantilla = textoPlantilla,
                    Orden = p.Orden,
                    UsuarioModificacion = p.UsuarioAccion
                }, cancellationToken);

                if (rows <= 0)
                {
                    if (started)
                    {
                        _session.Rollback();
                        started = false;
                    }

                    return ResultadoServicio<long>.Fail("No se encontro la forma de pago o ya no esta disponible.");
                }

                id = p.IdFormaPago;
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
        long idFormaPago,
        long tenantId,
        long usuarioAccion,
        CancellationToken cancellationToken = default)
    {
        if (idFormaPago <= 0)
        {
            return ResultadoServicio<bool>.Fail("Identificador invalido.");
        }

        var fp = await _repository.ObtenerPorTenantAsync(idFormaPago, tenantId, cancellationToken);
        if (fp is null)
        {
            return ResultadoServicio<bool>.Fail("No se encontro la forma de pago o no pertenece a esta empresa.");
        }

        if (fp.EsFormaSistema)
        {
            return ResultadoServicio<bool>.Fail("Las formas de pago del sistema no se pueden eliminar.");
        }

        if (await _repository.EstaUsadaEnCotizacionAsync(idFormaPago, tenantId, cancellationToken))
        {
            return ResultadoServicio<bool>.Fail("No se puede eliminar la forma de pago porque esta asociada a cotizaciones activas.");
        }

        var rows = await _repository.MarcarInhabilitadoAsync(idFormaPago, tenantId, usuarioAccion, cancellationToken);
        return rows > 0
            ? ResultadoServicio<bool>.Ok(true)
            : ResultadoServicio<bool>.Fail("No se encontro la forma de_pago o no pertenece a esta empresa.");
    }
}