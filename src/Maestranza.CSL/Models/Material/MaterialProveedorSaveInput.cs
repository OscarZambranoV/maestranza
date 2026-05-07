using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Material;

public sealed class MaterialProveedorSaveInput
{
    public long Id { get; set; }

    [Range(1, long.MaxValue)]
    public long MaterialId { get; set; }

    [Range(1, long.MaxValue)]
    public long ProveedorId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal PrecioActual { get; set; }

    [StringLength(10)]
    public string Moneda { get; set; } = "CLP";

    [StringLength(120)]
    public string? CodigoProveedor { get; set; }

    [Range(0, int.MaxValue)]
    public int? LeadTimeDias { get; set; }

    public bool EsPreferido { get; set; }

    public string? Notas { get; set; }
}
