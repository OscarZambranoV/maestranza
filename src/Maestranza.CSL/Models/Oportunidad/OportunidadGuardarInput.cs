using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Oportunidad;

public sealed class OportunidadGuardarInput
{
    public long Id { get; set; }

    public long ClienteId { get; set; }

    [Required]
    [StringLength(220)]
    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public long OrigenOportunidadId { get; set; }

    public string? OrigenDetalle { get; set; }

    [StringLength(120)]
    public string? CodigoReferencia { get; set; }

    [StringLength(150)]
    public string? ContactoNombre { get; set; }

    [StringLength(60)]
    public string? TelefonoContacto { get; set; }

    public DateTime? PlazoRespuesta { get; set; }

    [Range(0, 3650)]
    public int? PlazoEjecucionDiasHabiles { get; set; }

    public DateTime? FechaEstimadaInicio { get; set; }

    public DateTime? FechaEstimadaEntrega { get; set; }

    [Required]
    [StringLength(40)]
    public string Estado { get; set; } = "Borrador";
}
