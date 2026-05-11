using System.ComponentModel.DataAnnotations;

namespace Maestranza.CSL.Models.Proyecto;

public sealed class ProyectoIniciarOportunidadInput
{
    [Required]
    [StringLength(220)]
    public string Titulo { get; set; } = string.Empty;

    public long ClienteId { get; set; }

    public long OrigenOportunidadId { get; set; }

    public long? DepartamentoId { get; set; }

    public string? Descripcion { get; set; }

    public string? OrigenDetalle { get; set; }

    [StringLength(120)]
    public string? CodigoReferencia { get; set; }

    [StringLength(150)]
    public string? ContactoNombre { get; set; }

    [StringLength(60)]
    public string? TelefonoContacto { get; set; }

    public decimal? MontoEstimadoCliente { get; set; }

    public decimal? CostoEstimadoInterno { get; set; }

    public DateTime? PlazoRespuesta { get; set; }

    [Range(0, 3650)]
    public int? PlazoEjecucionDiasHabiles { get; set; }

    public DateTime? FechaEstimadaInicio { get; set; }

    public DateTime? FechaEstimadaEntrega { get; set; }
}

public sealed class ProyectoOportunidadAccionInput
{
    public long OportunidadId { get; set; }

    [StringLength(1000)]
    public string? Comentario { get; set; }
}

public sealed class ProyectoCotizacionDirectaInput
{
    [Required]
    [StringLength(220)]
    public string Titulo { get; set; } = string.Empty;

    [Range(1, long.MaxValue)]
    public long ClienteId { get; set; }

    public string? Descripcion { get; set; }

    [Range(1, 365)]
    public int ValidezDias { get; set; } = 15;

    public DateTime? FechaEstimadaInicio { get; set; }

    public DateTime? FechaEstimadaEntrega { get; set; }

    [StringLength(500)]
    public string? FormaPago { get; set; }

    [Range(0, double.MaxValue)]
    public decimal TotalEstimado { get; set; }
}

public sealed class ProyectoAdjuntoEliminarInput
{
    public long AdjuntoId { get; set; }
}

public sealed class ProyectoRespuestaClienteInput
{
    [Range(1, long.MaxValue)]
    public long CotizacionId { get; set; }

    public bool Aceptada { get; set; }

    public long JefeProyectoId { get; set; }
}
