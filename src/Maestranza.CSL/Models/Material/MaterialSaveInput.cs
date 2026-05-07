using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Material;

public sealed class MaterialSaveInput
{
    public long IdMaterial { get; set; }

    [Required]
    [StringLength(80)]
    public string Sku { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public long? CategoriaId { get; set; }

    [Range(1, long.MaxValue)]
    public long UnidadMedidaId { get; set; }

    public string? FotoUrl { get; set; }

    [StringLength(120)]
    public string? Norma { get; set; }

    [StringLength(120)]
    public string? MaterialTipo { get; set; }

    public decimal? Espesor { get; set; }

    public decimal? Largo { get; set; }

    public decimal? Ancho { get; set; }

    public decimal? Alto { get; set; }

    public decimal? Diametro { get; set; }

    public decimal PrecioReferencia { get; set; }

    [StringLength(10)]
    public string MonedaReferencia { get; set; } = "CLP";

    [Range(0, 100)]
    public decimal MermaPorcentaje { get; set; }

    public bool EsConsumible { get; set; }

    public bool EsInventariable { get; set; } = true;
}
