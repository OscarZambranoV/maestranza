namespace Maestranza.Compartido.Autenticacion;

public sealed class LoginMenuDto
{
    public int IdModulo { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Icono { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public int Orden { get; set; }
    public int PuedeVer { get; set; }
    public int PuedeCrear { get; set; }
    public int PuedeEditar { get; set; }
    public int PuedeEliminar { get; set; }
}

