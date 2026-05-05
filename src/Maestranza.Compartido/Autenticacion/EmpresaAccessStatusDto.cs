namespace Maestranza.Compartido.Autenticacion;

public sealed class EmpresaAccessStatusDto
{
    public int IdEmpresa { get; set; }
    public string NombreEmpresa { get; set; } = string.Empty;
    public string? NombrePlan { get; set; }
    public string? EstadoSuscripcion { get; set; }
    public int PuedeOperar { get; set; }
    public string? MotivoBloqueo { get; set; }
}


