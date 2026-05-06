using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PlanAdmin;

public sealed class PlanAdminGuardarInput
{
    [Range(0, long.MaxValue)]
    public long IdPlan { get; set; }

    [Required(ErrorMessage = "Plan requerido (texto igual a SuscripcionTenant.Plan).")]
    [StringLength(40, MinimumLength = 1)]
    public string Plan { get; set; } = string.Empty;

    [StringLength(120)]
    public string? Titulo { get; set; }

    [StringLength(8000)]
    public string? Descripcion { get; set; }

    [Range(0, 999_999_999_999.99)]
    public decimal MontoMensualReferencia { get; set; }

    /// <summary>Cupo opcional (&gt;=1). NULL si no aplica referencia por usuario.</summary>
    public int? LimiteUsuariosReferencia { get; set; }

    [Range(0, 999_999)]
    public int Orden { get; set; }

    public bool Activo { get; set; } = true;
}
