namespace GestionKPIs.Web.Security;

public interface ICurrentUserService
{
    bool IsAuthenticated { get; }
    bool IsDevelopmentUser { get; }
    string? EntraObjectId { get; }
    string? Email { get; }
    string DisplayName { get; }
    string AuditUser { get; }
}
