namespace Maestranza.Compartido.Planes;

/// <summary>Catálogo global PlanSuscripcion (propuestabd.md); <see cref="Plan"/> debe coincidir con SuscripcionTenant.Plan.</summary>
public sealed class PlanSuscripcionListaDto
{
    public long Id { get; set; }

    /// <summary>Mismo texto que SuscripcionTenant."Plan" (ej. Standard, Pro).</summary>
    public string Plan { get; set; } = string.Empty;

    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public decimal MontoMensualReferencia { get; set; }

    /// <summary>Cupo típico en catálogo; NULL sin referencia contractual.</summary>
    public int? LimiteUsuariosReferencia { get; set; }

    public int Orden { get; set; }

    /// <summary>1 activo catalogo visible, 0 inhabilitado.</summary>
    public int Activo { get; set; }
}
