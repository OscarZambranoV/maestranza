using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Proveedor;

public sealed class ProveedorSaveInput
{
    public long IdProveedor { get; set; }

    [Required]
    [StringLength(20)]
    public string Rut { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string RazonSocial { get; set; } = string.Empty;

    [StringLength(200)]
    public string? NombreFantasia { get; set; }

    [Range(1, long.MaxValue)]
    public long? GiroId { get; set; }

    [StringLength(200)]
    public string? Giro { get; set; }

    [Required]
    [StringLength(40)]
    public string TipoProveedor { get; set; } = "Materiales";

    [StringLength(60)]
    public string? Telefono { get; set; }

    [StringLength(180)]
    public string? Email { get; set; }

    [StringLength(2000)]
    public string? SitioWeb { get; set; }

    [StringLength(2000)]
    public string? Direccion { get; set; }

    [StringLength(150)]
    public string? Contacto { get; set; }

    [StringLength(8000)]
    public string? Notas { get; set; }
}
