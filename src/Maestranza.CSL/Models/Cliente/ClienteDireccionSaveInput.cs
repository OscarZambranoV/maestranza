using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Cliente;

public sealed class ClienteDireccionSaveInput
{
    /// <summary>0 = nueva direccion.</summary>
    public long IdDireccion { get; set; }

    [Range(1, long.MaxValue)]
    public long IdCliente { get; set; }

    [Required]
    [StringLength(40)]
    public string TipoDireccion { get; set; } = "CasaMatriz";

    [StringLength(180)]
    public string? Calle { get; set; }

    [StringLength(40)]
    public string? Numero { get; set; }

    [StringLength(80)]
    public string? Departamento { get; set; }

    [StringLength(120)]
    public string? Region { get; set; }

    [StringLength(120)]
    public string? Comuna { get; set; }

    [StringLength(80)]
    public string? Pais { get; set; }

    public string? Notas { get; set; }
}
