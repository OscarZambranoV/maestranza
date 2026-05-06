namespace Maestranza.Compartido.Tenant;

/// <summary>Datos para alta de empresa (tenant) desde super administrador.</summary>
public sealed class TenantAltaSolicitud
{
    /// <summary>Código corto único de la empresa (se usa también para generar el slug).</summary>
    public string Codigo { get; set; } = string.Empty;

    public string RazonSocial { get; set; } = string.Empty;

    /// <summary>Nombre fantasía opcional.</summary>
    public string? NombreFantasia { get; set; }

    /// <summary>RUT sin dígito verificador (opcional).</summary>
    public string? Rut { get; set; }

    public string? DigitoVerificador { get; set; }

    public string? EmailContacto { get; set; }

    public string? Telefono { get; set; }

    public string AdminNombre { get; set; } = string.Empty;

    public string? AdminApellido { get; set; }

    public string AdminEmail { get; set; } = string.Empty;

    public string? AdminTelefono { get; set; }

    /// <summary>RUT del administrador (opcional).</summary>
    public string? AdminRut { get; set; }

    /// <summary>Contraseña en texto claro (solo BL la hashea antes del repositorio).</summary>
    public string AdminPassword { get; set; } = string.Empty;

    /// <summary>Nombre del plan en SuscripcionTenant (p. ej. Standard).</summary>
    public string? PlanNombre { get; set; }

    /// <summary>Monto mensual pactado para la suscripcion; si viene null la BL puede tomar MontoMensualReferencia del catalogo PlanSuscripcion.</summary>
    public decimal? MontoMensualSuscripcion { get; set; }

    /// <summary>Cupo maximo de usuarios tenant habilitados; si viene null la BL puede tomar LimiteUsuariosReferencia del catalogo.</summary>
    public int? LimiteUsuariosSuscripcion { get; set; }
}
