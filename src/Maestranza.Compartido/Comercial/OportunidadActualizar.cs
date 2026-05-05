namespace Maestranza.Compartido.Comercial;

public sealed class OportunidadActualizar
{
    public long Id { get; init; }
    public long TenantId { get; init; }
    public string Titulo { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public long ClienteId { get; init; }
    public long? ContactoClienteId { get; init; }
    public string? TelefonoContacto { get; init; }
    public string? CodigoReferencia { get; init; }
    public long? OrigenOportunidadId { get; init; }
    public string? OrigenDetalle { get; init; }
    public decimal? MontoEstimadoCliente { get; init; }
    public decimal? CostoEstimadoInterno { get; init; }
    public decimal? MargenEstimado { get; init; }
    public decimal? MargenPorcentaje { get; init; }
    public string Moneda { get; init; } = "CLP";
    public DateOnly? PlazoRespuesta { get; init; }
    public int? PlazoEjecucionDiasHabiles { get; init; }
    public DateOnly? FechaEstimadaInicio { get; init; }
    public DateOnly? FechaEstimadaEntrega { get; init; }
    public string Estado { get; init; } = "Borrador";
    public long UsuarioModificacion { get; init; }
}
