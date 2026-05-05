using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.PlanAdmin;

public sealed class PlanAdminEliminarInput
{
    [Range(1, long.MaxValue)]
    public long IdPlan { get; set; }
}
