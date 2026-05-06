namespace Maestranza.CSL.Models;

public static class SessionKeys
{
    public const string UserId = "UserId";
    public const string UserName = "UserName";
    public const string UserEmail = "UserEmail";
    public const string EmpresaId = "EmpresaId";
    public const string EmpresaNombre = "EmpresaNombre";
    public const string EmpresaLogoUrl = "EmpresaLogoUrl";
    public const string IsSuperAdmin = "IsSuperAdmin";
    public const string IsAdminEmpresa = "IsAdminEmpresa";

    /// <summary>Mensaje puntual después de cerrar empresa en sesión (suscripción no operativa).</summary>
    public const string SuscripcionFlashMessage = "SuscripcionFlashMessage";
}
