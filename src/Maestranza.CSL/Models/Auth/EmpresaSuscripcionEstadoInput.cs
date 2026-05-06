using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Auth;

/// <summary>Super Admin: cambiar estado de la suscripción vigente (modelo en propuestabd.md).</summary>
public sealed class EmpresaSuscripcionEstadoInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Empresa inválida.")]
    public int IdEmpresa { get; set; }

    [Required(ErrorMessage = "Estado obligatorio.")]
    [StringLength(20)]
    public string Estado { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Motivo { get; set; }
}