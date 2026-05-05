namespace Maestranza.Compartido.Autenticacion;

/// <summary>Datos mínimos para fijar sesión de empresa (logo, nombre).</summary>
public sealed class EmpresaCabeceraSesionDto
{
    public int IdEmpresa { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}
