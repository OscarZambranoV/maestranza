using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Cliente;

public sealed class ClienteSaveInput
{
    public long IdCliente { get; set; }

    [Required]
    [StringLength(20)]
    public string Rut { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string RazonSocial { get; set; } = string.Empty;

    [StringLength(200)]
    public string? NombreFantasia { get; set; }

    [StringLength(200)]
    public string? Giro { get; set; }

    [Required]
    [StringLength(40)]
    public string TipoCliente { get; set; } = "Empresa";

    [StringLength(120)]
    public string? SegmentoComercial { get; set; }

    [StringLength(60)]
    public string? Telefono { get; set; }

    [StringLength(180)]
    public string? Email { get; set; }

    [StringLength(2000)]
    public string? SitioWeb { get; set; }

    [StringLength(150)]
    public string? Contacto { get; set; }

    [StringLength(8000)]
    public string? Notas { get; set; }
}
