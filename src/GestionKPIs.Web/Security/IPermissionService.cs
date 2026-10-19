namespace GestionKPIs.Web.Security;

public interface IPermissionService
{
    Task<bool> HasPermissionAsync(
        string permissionCode,
        CancellationToken cancellationToken = default);
}
