using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Giro;

public sealed class GiroSaveInput
{
    public long IdGiro { get; set; }

    [Required]
    [StringLength(160)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(80)]
    public string? Codigo { get; set; }

    public string? Descripcion { get; set; }

    [Range(0, 999999)]
    public int Orden { get; set; }

    public bool EsFavorito { get; set; }

    [Range(0, 999999)]
    public int OrdenFavorito { get; set; }
}

public sealed class GiroFavoritoInput
{
    [Range(1, long.MaxValue)]
    public long IdGiro { get; set; }

    public bool EsFavorito { get; set; }

    [Range(0, 999999)]
    public int OrdenFavorito { get; set; }
}
