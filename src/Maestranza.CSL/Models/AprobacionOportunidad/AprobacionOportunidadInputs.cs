using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.AprobacionOportunidad;

public sealed class EtapaAprobacionOportunidadSaveInput
{
    public long IdEtapa { get; set; }

    [Range(1, 999)]
    public int Orden { get; set; }

    public long DepartamentoId { get; set; }

    public long? RolRequeridoId { get; set; }

    public bool bEsObligatoria { get; set; } = true;

    [Range(1, 8760)]
    public int? PlazoMaxHoras { get; set; }
}

public sealed class EtapaAprobacionOportunidadEliminarInput
{
    public long IdEtapa { get; set; }
}
