using System.Security.Claims;

namespace GestionKPIs.Web.Security;

/// <summary>
/// Implementación de ICurrentUserService respaldada por las claims
/// emitidas por Microsoft Entra ID.
///
/// Esta clase NO define roles ni permisos funcionales.
/// Solo identifica al usuario autenticado. PermissionService y
/// UserScopeService continúan resolviendo rol, permisos y alcance
/// desde kpi.Usuarios / kpi.RolesPermisos.
/// </summary>
public sealed class EntraCurrentUserService : ICurrentUserService
{
    private const string ObjectIdClaim =
        "http://schemas.microsoft.com/identity/claims/objectidentifier";

    private const string TenantIdClaim =
        "http://schemas.microsoft.com/identity/claims/tenantid";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public EntraCurrentUserService(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor =
            httpContextAccessor;
    }

    private ClaimsPrincipal? User =>
        _httpContextAccessor
            .HttpContext?
            .User;

    public bool IsAuthenticated =>
        User?.Identity?.IsAuthenticated == true;

    // Con Entra nunca debe existir bypass de permisos.
    public bool IsDevelopmentUser => false;

    /// <summary>
    /// Object ID inmutable del usuario dentro del tenant.
    /// Es el identificador principal recomendado para enlazar
    /// con kpi.Usuarios.EntraObjectId.
    /// </summary>
    public string? EntraObjectId =>
        FirstNonEmpty(
            Find("oid"),
            Find(ObjectIdClaim));

    /// <summary>
    /// Correo / UPN utilizado como respaldo para localizar al usuario.
    /// Una vez vinculado el EntraObjectId, éste debe ser el identificador
    /// preferido porque el correo puede cambiar.
    /// </summary>
    public string? Email =>
        FirstNonEmpty(
            Find("preferred_username"),
            Find(ClaimTypes.Upn),
            Find("upn"),
            Find(ClaimTypes.Email),
            Find("email"));

    public string DisplayName =>
        FirstNonEmpty(
            Find("name"),
            Find(ClaimTypes.Name),
            Email)
        ?? "Usuario Microsoft Entra ID";

    public string AuditUser =>
        Email ??
        EntraObjectId ??
        DisplayName;

    // Disponible para diagnóstico futuro si se necesita validar tenant.
    public string? TenantId =>
        FirstNonEmpty(
            Find("tid"),
            Find(TenantIdClaim));

    private string? Find(
        string claimType)
    {
        var value =
            User?
                .FindFirst(claimType)?
                .Value?
                .Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static string? FirstNonEmpty(
        params string?[] values)
    {
        return values.FirstOrDefault(
            x => !string.IsNullOrWhiteSpace(x));
    }
}
