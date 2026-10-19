using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace GestionKPIs.Web.Controllers;

public sealed class HomeController : Controller
{
    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Dashboard.Ver)]
    public IActionResult Index()
    {
        return View();
    }
}
