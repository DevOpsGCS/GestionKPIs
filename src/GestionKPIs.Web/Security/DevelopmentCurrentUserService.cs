namespace GestionKPIs.Web.Security;

public sealed class DevelopmentCurrentUserService : ICurrentUserService
{
    public bool IsAuthenticated => true;
    public bool IsDevelopmentUser => true;
    public string? EntraObjectId => "DEV-ADMIN";
    public string? Email => "dev.admin@localhost";
    public string DisplayName => "Administrador Desarrollo";
    public string AuditUser => Email ?? DisplayName;
}
