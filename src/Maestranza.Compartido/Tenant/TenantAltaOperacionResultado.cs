namespace Maestranza.Compartido.Tenant;

public sealed class TenantAltaOperacionResultado
{
    public bool Exito { get; init; }
    public long IdTenant { get; init; }
    public string Slug { get; init; } = string.Empty;
    public string? Error { get; init; }

    public static TenantAltaOperacionResultado Ok(long idTenant, string slug) =>
        new() { Exito = true, IdTenant = idTenant, Slug = slug };

    public static TenantAltaOperacionResultado Fail(string error) =>
        new() { Exito = false, Error = error };
}
