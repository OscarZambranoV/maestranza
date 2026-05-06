namespace Maestranza.BL.Modelos.Planes;

public sealed class PlanAdminGuardarSolicitud
{
    public long IdPlan { get; init; }

    /// <summary>Texto alineado a SuscripcionTenant.Plan (propuestabd.md).</summary>
    public string Plan { get; init; } = string.Empty;

    public string? Titulo { get; init; }

    public string? Descripcion { get; init; }

    public decimal MontoMensualReferencia { get; init; }

    public int? LimiteUsuariosReferencia { get; init; }

    public int Orden { get; init; }

    public bool Activo { get; init; } = true;

    public long UsuarioAccion { get; init; }
}
