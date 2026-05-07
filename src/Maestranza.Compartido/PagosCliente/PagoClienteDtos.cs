namespace Maestranza.Compartido.PagosCliente;

public sealed class PagoClienteFacturaListDto
{
    public long IdFacturaCliente { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string? NumeroDocumento { get; set; }
    public string TipoFactura { get; set; } = string.Empty;
    public string TipoDocumento { get; set; } = string.Empty;
    public long ProyectoId { get; set; }
    public string ProyectoCodigo { get; set; } = string.Empty;
    public string ProyectoNombre { get; set; } = string.Empty;
    public long ClienteId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string? CotizacionCodigo { get; set; }
    public DateOnly FechaEmision { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public DateOnly? FechaEnvioCliente { get; set; }
    public DateOnly? FechaPago { get; set; }
    public string Moneda { get; set; } = "CLP";
    public decimal MontoTotal { get; set; }
    public decimal MontoPagado { get; set; }
    public decimal SaldoPendiente { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string EstadoCobro { get; set; } = string.Empty;
    public int DiasAtraso { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string ReferenciaPago { get; set; } = string.Empty;
    public string NotasPago { get; set; } = string.Empty;
}

public sealed class PagoClienteFacturaSnapshotDto
{
    public long IdFacturaCliente { get; init; }
    public long ProyectoId { get; init; }
    public decimal MontoTotal { get; init; }
    public decimal MontoPagado { get; init; }
    public decimal SaldoPendiente { get; init; }
    public string Estado { get; init; } = string.Empty;
    public DateOnly? FechaEnvioCliente { get; init; }
}
