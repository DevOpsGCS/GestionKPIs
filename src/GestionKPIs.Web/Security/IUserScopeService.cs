using GestionKPIs.Web.Models.Seguridad;

namespace GestionKPIs.Web.Security;

public sealed record CurrentUserScope(
    bool IsAuthenticated,
    bool IsDevelopmentUser,
    int? UsuarioId,
    int? EmpleadoId,
    int? AreaId,
    bool AlcanceGlobal,
    string? Correo);

public interface IUserScopeService
{
    Task<CurrentUserScope> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task<bool> CanAccessAreaAsync(
        int areaId,
        CancellationToken cancellationToken = default);

    Task<bool> CanAccessEmployeeAsync(
        int empleadoId,
        CancellationToken cancellationToken = default);

    Task<bool> CanEvaluateEmployeeAsync(
        int empleadoId,
        int periodoId,
        CancellationToken cancellationToken = default);
}
