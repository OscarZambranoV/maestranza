namespace Maestranza.BL.Modelos.PagosEmpresa;

public sealed class PagoEmpresaConfiguracionSolicitud
{
    public int IdEmpresa { get; init; }
    public string TipoPagoDefault { get; init; } = "MENSUAL";
    public int DiaPagoDefault { get; init; }
    public int MesPagoDefault { get; init; }
    public bool CobroPrimerMesInmediato { get; init; }
    public long UsuarioAccion { get; init; }
}

public sealed class PagoEmpresaMarcarPagadaSolicitud
{
    public int IdEmpresa { get; init; }
    public DateOnly? Periodo { get; init; }
    public DateOnly? FechaPago { get; init; }
    public string PlanPago { get; init; } = "MENSUAL";
    public string MetodoPago { get; init; } = "TRANSFERENCIA";
    public string? NumeroComprobante { get; init; }
    public string? Observacion { get; init; }
    public long UsuarioAccion { get; init; }
}

public sealed class PagoEmpresaMarcarPorPagarSolicitud
{
    public int IdEmpresa { get; init; }
    public DateOnly? Periodo { get; init; }
    public long UsuarioAccion { get; init; }
}
