using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Cotizacion;

public sealed class CotizacionCabeceraInput
{
    [Range(1, long.MaxValue)]
    public long IdCotizacion { get; set; }

    [Required]
    [StringLength(220)]
    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }
    public DateTime FechaEmision { get; set; } = DateTime.Today;

    [Range(1, 365)]
    public int ValidezDias { get; set; } = 15;

    [Range(0, 3650)]
    public int? PlazoEjecucionDiasHabiles { get; set; }

    public DateTime? FechaEstimadaInicio { get; set; }
    public DateTime? FechaEstimadaEntrega { get; set; }
    public long? FormaPagoId { get; set; }
    public string? FormaPago { get; set; }
    public string? CondicionesComerciales { get; set; }
    public string? NotasInternas { get; set; }
    public string? NotasCliente { get; set; }
    public bool EsExentoIVA { get; set; }

    [Range(0, 100)]
    public decimal TasaIVA { get; set; } = 19;
}

public sealed class LineaCotizacionInput
{
    public long IdLineaCotizacion { get; set; }

    [Range(1, long.MaxValue)]
    public long CotizacionId { get; set; }

    [Range(1, int.MaxValue)]
    public int Orden { get; set; } = 1;

    [Required]
    [StringLength(40)]
    public string TipoLinea { get; set; } = string.Empty;

    [Required]
    public string Descripcion { get; set; } = string.Empty;

    public long? MaterialId { get; set; }
    public long? CategoriaManoObraId { get; set; }
    public long? ProveedorId { get; set; }

    [Range(1, long.MaxValue)]
    public long UnidadMedidaId { get; set; }

    [Range(0.0001, double.MaxValue)]
    public decimal Cantidad { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PrecioUnitario { get; set; }

    [Range(0, 1000)]
    public decimal MermaPorcentaje { get; set; }

    [Range(0, 100)]
    public decimal DescuentoPorcentaje { get; set; }

    [StringLength(40)]
    public string? FuentePrecio { get; set; }

    public string? Supuestos { get; set; }
    public string? Notas { get; set; }
}

public sealed class CotizacionIdInput
{
    [Range(1, long.MaxValue)]
    public long IdCotizacion { get; set; }
}

public sealed class LineaCotizacionEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdLineaCotizacion { get; set; }

    [Range(1, long.MaxValue)]
    public long CotizacionId { get; set; }
}

public sealed class CotizacionAdjudicarInput
{
    [Range(1, long.MaxValue)]
    public long IdCotizacion { get; set; }

    [Range(1, long.MaxValue)]
    public long JefeProyectoId { get; set; }
}

public sealed class CotizacionAprobacionInput
{
    [Range(1, long.MaxValue)]
    public long IdCotizacion { get; set; }

    public string? Comentario { get; set; }
}
