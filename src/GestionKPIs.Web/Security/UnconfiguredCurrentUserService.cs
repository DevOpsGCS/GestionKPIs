namespace GestionKPIs.Web.Security;

// Servicio seguro por defecto para ambientes donde Entra ID todavía no está configurado.
// No autentica ni concede permisos a nadie.
public sealed class UnconfiguredCurrentUserService : ICurrentUserService
{
    public bool IsAuthenticated => false;
    public bool IsDevelopmentUser => false;
    public string? EntraObjectId => null;
    public string? Email => null;
    public string DisplayName => string.Empty;
    public string AuditUser => "NO-AUTH";
}
