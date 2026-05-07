namespace Maestranza.BL.Modelos.PagosCliente;

public sealed class PagoClienteMarcarPagadaSolicitud
{
    public long IdFacturaCliente { get; init; }
    public DateOnly? FechaPago { get; init; }
    public string MetodoPago { get; init; } = "TRANSFERENCIA";
    public string? ReferenciaPago { get; init; }
    public string? NotasPago { get; init; }
    public decimal? MontoPagado { get; init; }
    public long UsuarioAccion { get; init; }
}

public sealed class PagoClienteMarcarPorPagarSolicitud
{
    public long IdFacturaCliente { get; init; }
    public long UsuarioAccion { get; init; }
}
