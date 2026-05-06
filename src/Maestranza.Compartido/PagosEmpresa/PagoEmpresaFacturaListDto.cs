namespace Maestranza.Compartido.PagosEmpresa;

public sealed class PagoEmpresaFacturaListDto
{
    public long? IdPagoEmpresa { get; set; }
    public int? IdFactura { get; set; }
    public int IdEmpresa { get; set; }
    public string CodigoEmpresa { get; set; } = string.Empty;
    public string NombreEmpresa { get; set; } = string.Empty;
    public string NumeroFactura { get; set; } = string.Empty;
    public int TienePlanActivo { get; set; }
    public decimal? Monto { get; set; }
    public string EstadoPago { get; set; } = string.Empty;
    public string PlanPago { get; set; } = string.Empty;
    public int DiaPagoDefault { get; set; }
    public int MesPagoDefault { get; set; }
    public DateOnly? FechaFactura { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    public DateOnly? FechaPago { get; set; }
    public DateOnly? Periodo { get; set; }
    public DateOnly? FechaCobroActual { get; set; }
    public string EstadoCobro { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;
    public string NumeroComprobante { get; set; } = string.Empty;
    public string Observacion { get; set; } = string.Empty;
    public int DiasAtraso { get; set; }

    /// <summary>Inicio suscripcion UTC (filtro historial).</summary>
    public DateOnly? FechaInicioSuscripcion { get; set; }

    public bool CobroPrimerMesInmediato { get; set; }

    public int? LimiteUsuariosSuscripcion { get; set; }

    /// <summary>Usuarios del tenant habilitados y no super admin.</summary>
    public int UsuariosHabilitadosTenant { get; set; }
}
