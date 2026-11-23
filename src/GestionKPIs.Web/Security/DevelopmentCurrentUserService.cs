namespace GestionKPIs.Web.Security;

/// <summary>
/// Identidad temporal para desarrollo.
/// Permite alternar entre el administrador técnico y un usuario real de kpi.Usuarios
/// sin requerir todavía autenticación con Microsoft Entra ID.
///
/// Configuración: appsettings.Development.json -> DevelopmentSecurity.
/// </summary>
public sealed class DevelopmentCurrentUserService : ICurrentUserService
{
    private const string AdministratorMode = "Administrator";
    private const string SimulatedUserMode = "SimulatedUser";

    private readonly IConfiguration _configuration;

    public DevelopmentCurrentUserService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private string Mode =>
        (_configuration["DevelopmentSecurity:Mode"] ?? AdministratorMode).Trim();

    private bool IsSimulatedUser =>
        Mode.Equals(SimulatedUserMode, StringComparison.OrdinalIgnoreCase);

    public bool IsAuthenticated => true;

    // IMPORTANTE:
    // En modo Administrator conserva el bypass de desarrollo existente.
    // En modo SimulatedUser es FALSE para obligar a validar rol/permisos reales.
    public bool IsDevelopmentUser => !IsSimulatedUser;

    // En simulación debe ser null para que PermissionService/UserScopeService
    // resuelvan el usuario por Correo hasta implementar Entra ID en S3.
    public string? EntraObjectId =>
        IsSimulatedUser ? null : "DEV-ADMIN";

    public string? Email => IsSimulatedUser
        ? (_configuration["DevelopmentSecurity:SimulatedEmail"]
            ?? "evaluador.talento@localhost").Trim()
        : "dev.admin@localhost";

    public string DisplayName => IsSimulatedUser
        ? (_configuration["DevelopmentSecurity:SimulatedDisplayName"]
            ?? "Evaluador Talento Humano").Trim()
        : "Administrador Desarrollo";

    public string AuditUser => Email ?? DisplayName;
}
