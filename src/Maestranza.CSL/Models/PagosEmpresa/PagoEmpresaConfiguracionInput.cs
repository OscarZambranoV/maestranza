using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PagosEmpresa;

public sealed class PagoEmpresaConfiguracionInput
{
    [Range(1, int.MaxValue)]
    public int IdEmpresa { get; set; }

    [Required]
    [StringLength(20)]
    public string TipoPagoDefault { get; set; } = "MENSUAL";

    [Range(1, 31)]
    public int DiaPagoDefault { get; set; } = 5;

    [Range(1, 12)]
    public int MesPagoDefault { get; set; } = 1;

    public bool CobroPrimerMesInmediato { get; set; }
}
