using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GestionKPIs.Web.Security;

public sealed class PermissionAuthorizationFilter : IAsyncAuthorizationFilter
{
    private readonly string _permissionCode;
    private readonly IPermissionService _permissionService;

    public PermissionAuthorizationFilter(
        string permissionCode,
        IPermissionService permissionService)
    {
        _permissionCode = permissionCode;
        _permissionService = permissionService;
    }

    public async Task OnAuthorizationAsync(
        AuthorizationFilterContext context)
    {
        var hasPermission = await _permissionService
            .HasPermissionAsync(
                _permissionCode,
                context.HttpContext.RequestAborted);

        if (!hasPermission)
        {
            context.Result = new ForbidResult();
        }
    }
}
