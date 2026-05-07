using Maestranza.BL.Modelos.PagosCliente;
using Maestranza.Compartido.Comun;
using Maestranza.Compartido.PagosCliente;
using Maestranza.Compartido.Repositorios;
using Maestranza.DAL.Infraestructura;

namespace Maestranza.BL.Servicios;

public sealed class PagoClienteServicio : IPagoClienteServicio
{
    private static readonly string[] EstadosPagoPermitidos = { "Emitida", "EnviadaCliente", "PagadaParcial", "Pagada" };

    private readonly IPagoClienteRepositorio _repositorio;
    private readonly IDbSession _session;

    public PagoClienteServicio(IPagoClienteRepositorio repositorio, IDbSession session)
    {
        _repositorio = repositorio;
        _session = session;
    }

    public async Task<IReadOnlyList<PagoClienteFacturaListDto>> ListarCobranzaAsync(
        long tenantId,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0)
        {
            return Array.Empty<PagoClienteFacturaListDto>();
        }

        var rows = await _repositorio.ListarCobranzaAsync(tenantId, cancellationToken).ConfigureAwait(false);
        foreach (var item in rows)
        {
            AplicarEstadoCobro(item);
        }

        return rows;
    }

    public async Task<ResultadoServicio<int>> MarcarPagadaAsync(
        long tenantId,
        PagoClienteMarcarPagadaSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0)
        {
            return ResultadoServicio<int>.Fail("Empresa invalida.");
        }

        if (solicitud.IdFacturaCliente <= 0)
        {
            return ResultadoServicio<int>.Fail("Factura de cliente invalida.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Usuario invalido.");
        }

        var metodo = NormalizarMetodoPago(solicitud.MetodoPago);
        if (string.IsNullOrWhiteSpace(metodo))
        {
            return ResultadoServicio<int>.Fail("Debe seleccionar un metodo de pago valido.");
        }

        var factura = await _repositorio
            .ObtenerFacturaParaPagoAsync(tenantId, solicitud.IdFacturaCliente, cancellationToken)
            .ConfigureAwait(false);
        if (factura is null)
        {
            return ResultadoServicio<int>.Fail("No se encontro la factura de cliente.");
        }

        if (!EstadosPagoPermitidos.Contains(factura.Estado, StringComparer.Ordinal))
        {
            return ResultadoServicio<int>.Fail("La factura debe estar emitida o enviada al cliente antes de registrar pago.");
        }

        if (factura.MontoTotal <= 0)
        {
            return ResultadoServicio<int>.Fail("La factura no tiene monto total para cobrar.");
        }

        var montoPagado = solicitud.MontoPagado.GetValueOrDefault(factura.MontoTotal);
        if (montoPagado <= 0)
        {
            return ResultadoServicio<int>.Fail("El monto pagado debe ser mayor a cero.");
        }

        if (montoPagado > factura.MontoTotal)
        {
            return ResultadoServicio<int>.Fail("El monto pagado no puede superar el total de la factura.");
        }

        var fechaPago = solicitud.FechaPago ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var referencia = TrimOrNull(solicitud.ReferenciaPago);
        var notas = TrimOrNull(solicitud.NotasPago);

        return await EnTransaccionAsync(async () =>
        {
            var rows = await _repositorio.MarcarPagadaAsync(
                    tenantId,
                    solicitud.IdFacturaCliente,
                    fechaPago,
                    metodo,
                    referencia,
                    notas,
                    Math.Round(montoPagado, 2),
                    solicitud.UsuarioAccion,
                    cancellationToken)
                .ConfigureAwait(false);

            if (rows <= 0)
            {
                return ResultadoServicio<int>.Fail("No se pudo registrar el pago de la factura.");
            }

            await _repositorio.RecalcularResumenProyectoAsync(
                    tenantId,
                    factura.ProyectoId,
                    notas,
                    solicitud.UsuarioAccion,
                    cancellationToken)
                .ConfigureAwait(false);

            return ResultadoServicio<int>.Ok(rows);
        }).ConfigureAwait(false);
    }

    public async Task<ResultadoServicio<int>> MarcarPorPagarAsync(
        long tenantId,
        PagoClienteMarcarPorPagarSolicitud solicitud,
        CancellationToken cancellationToken = default)
    {
        if (tenantId <= 0)
        {
            return ResultadoServicio<int>.Fail("Empresa invalida.");
        }

        if (solicitud.IdFacturaCliente <= 0)
        {
            return ResultadoServicio<int>.Fail("Factura de cliente invalida.");
        }

        if (solicitud.UsuarioAccion <= 0)
        {
            return ResultadoServicio<int>.Fail("Usuario invalido.");
        }

        var factura = await _repositorio
            .ObtenerFacturaParaPagoAsync(tenantId, solicitud.IdFacturaCliente, cancellationToken)
            .ConfigureAwait(false);
        if (factura is null)
        {
            return ResultadoServicio<int>.Fail("No se encontro la factura de cliente.");
        }

        if (!string.Equals(factura.Estado, "Pagada", StringComparison.Ordinal) &&
            !string.Equals(factura.Estado, "PagadaParcial", StringComparison.Ordinal))
        {
            return ResultadoServicio<int>.Fail("La factura no tiene pago vigente para revertir.");
        }

        return await EnTransaccionAsync(async () =>
        {
            var rows = await _repositorio
                .MarcarPorPagarAsync(tenantId, solicitud.IdFacturaCliente, solicitud.UsuarioAccion, cancellationToken)
                .ConfigureAwait(false);
            if (rows <= 0)
            {
                return ResultadoServicio<int>.Fail("No se pudo volver la factura a por pagar.");
            }

            await _repositorio.RecalcularResumenProyectoAsync(
                    tenantId,
                    factura.ProyectoId,
                    null,
                    solicitud.UsuarioAccion,
                    cancellationToken)
                .ConfigureAwait(false);

            return ResultadoServicio<int>.Ok(rows);
        }).ConfigureAwait(false);
    }

    private static void AplicarEstadoCobro(PagoClienteFacturaListDto item)
    {
        var saldo = Math.Max(0, item.MontoTotal - item.MontoPagado);
        item.SaldoPendiente = saldo;

        if (string.Equals(item.Estado, "Pagada", StringComparison.OrdinalIgnoreCase) || saldo <= 0 && item.MontoTotal > 0)
        {
            item.EstadoCobro = "PAGADO";
            item.DiasAtraso = 0;
            return;
        }

        if (item.MontoPagado > 0 || string.Equals(item.Estado, "PagadaParcial", StringComparison.OrdinalIgnoreCase))
        {
            item.EstadoCobro = "PARCIAL";
            item.DiasAtraso = CalcularAtraso(item.FechaVencimiento);
            return;
        }

        var atraso = CalcularAtraso(item.FechaVencimiento);
        item.EstadoCobro = atraso > 0 ? "VENCIDO" : "PENDIENTE";
        item.DiasAtraso = atraso;
    }

    private static int CalcularAtraso(DateOnly? fechaVencimiento)
    {
        if (!fechaVencimiento.HasValue)
        {
            return 0;
        }

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);
        return Math.Max(0, hoy.DayNumber - fechaVencimiento.Value.DayNumber);
    }

    private static string NormalizarMetodoPago(string? metodoPago)
    {
        var valor = (metodoPago ?? string.Empty).Trim().ToUpperInvariant();
        return valor is "TRANSFERENCIA" or "EFECTIVO" or "CHEQUE" or "WEBPAY" or "TARJETA" or "OTRO"
            ? valor
            : string.Empty;
    }

    private async Task<ResultadoServicio<T>> EnTransaccionAsync<T>(Func<Task<ResultadoServicio<T>>> accion)
    {
        var started = false;
        try
        {
            if (_session.Transaction is null)
            {
                _session.BeginTransaction();
                started = true;
            }

            var result = await accion().ConfigureAwait(false);
            if (started)
            {
                if (result.Success)
                {
                    _session.Commit();
                }
                else
                {
                    _session.Rollback();
                }
            }

            return result;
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

    private static string? TrimOrNull(string? value)
    {
        var text = value?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}
