namespace Maestranza.Compartido.Proyecto;

public sealed class AdjuntoDto
{
    public long Id { get; init; }
    public string EntidadTabla { get; init; } = string.Empty;
    public long EntidadId { get; init; }
    public string TipoAdjunto { get; init; } = string.Empty;
    public string? Titulo { get; init; }
    public string? Descripcion { get; init; }
    public string NombreOriginal { get; init; } = string.Empty;
    public string NombreAlmacenado { get; init; } = string.Empty;
    public string? Extension { get; init; }
    public string? MimeType { get; init; }
    public long TamanoBytes { get; init; }
    public string? HashSha256 { get; init; }
    public string RutaAlmacenamiento { get; init; } = string.Empty;
    public string ProveedorAlmacenamiento { get; init; } = "Local";
    public int Version { get; init; }
    public bool bEsPrincipal { get; init; }
    public string Visibilidad { get; init; } = "Interno";
    public long? SubidoPorId { get; init; }
    public string? SubidoPor { get; init; }
    public DateTime FechaCreacion { get; init; }
}

public sealed class AdjuntoCrearParametros
{
    public long TenantId { get; init; }
    public string EntidadTabla { get; init; } = string.Empty;
    public long EntidadId { get; init; }
    public string TipoAdjunto { get; init; } = "Documento";
    public string? Titulo { get; init; }
    public string? Descripcion { get; init; }
    public string NombreOriginal { get; init; } = string.Empty;
    public string NombreAlmacenado { get; init; } = string.Empty;
    public string? Extension { get; init; }
    public string? MimeType { get; init; }
    public long TamanoBytes { get; init; }
    public string? HashSha256 { get; init; }
    public string RutaAlmacenamiento { get; init; } = string.Empty;
    public string ProveedorAlmacenamiento { get; init; } = "Local";
    public bool bEsPrincipal { get; init; }
    public string Visibilidad { get; init; } = "Interno";
    public long UsuarioAccion { get; init; }
}
