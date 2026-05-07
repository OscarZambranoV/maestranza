namespace Maestranza.Compartido.Proyecto;

public sealed class DepartamentoSelectorDto
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
    public string? JefeDepartamento { get; init; }
}

public sealed class RolSelectorDto
{
    public long Id { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Codigo { get; init; }
}

public sealed class EtapaAprobacionOportunidadDto
{
    public long IdEtapa { get; init; }
    public int Orden { get; init; }
    public long DepartamentoId { get; init; }
    public string Departamento { get; init; } = string.Empty;
    public string? JefeDepartamento { get; init; }
    public long? RolRequeridoId { get; init; }
    public string? RolRequerido { get; init; }
    public bool bEsObligatoria { get; init; }
    public int? PlazoMaxHoras { get; init; }
}

public sealed class EtapaAprobacionOportunidadGuardarParametros
{
    public long IdEtapa { get; init; }
    public long TenantId { get; init; }
    public long UsuarioAccion { get; init; }
    public int Orden { get; init; }
    public long DepartamentoId { get; init; }
    public long? RolRequeridoId { get; init; }
    public bool bEsObligatoria { get; init; }
    public int? PlazoMaxHoras { get; init; }
}
