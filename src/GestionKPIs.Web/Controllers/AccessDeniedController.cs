using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionKPIs.Web.Controllers;

[AllowAnonymous]
[Route("AccessDenied")]
public sealed class AccessDeniedController : Controller
{
    private readonly ICurrentUserService _currentUser;

    public AccessDeniedController(
        ICurrentUserService currentUser)
    {
        _currentUser =
            currentUser;
    }

    [HttpGet("")]
    public IActionResult Index(
        string? reason = null,
        int? statusCode = null)
    {
        var codigo =
            (reason ?? string.Empty)
                .Trim();

        var titulo =
            "Acceso denegado";

        var mensaje =
            "Tu usuario no tiene permiso para ejecutar esta acción o el registro solicitado está fuera de tu alcance autorizado.";

        switch (codigo.ToLowerInvariant())
        {
            case "notregistered":
                titulo =
                    "Usuario no habilitado";

                mensaje =
                    "La cuenta fue autenticada correctamente por Microsoft Entra ID, pero todavía no está registrada en Seguridad > Usuarios de GestionKPIs.";
                break;

            case "inactive":
                titulo =
                    "Usuario inactivo";

                mensaje =
                    "La cuenta fue autenticada correctamente por Microsoft Entra ID, pero el usuario correspondiente está inactivo en GestionKPIs.";
                break;

            case "identityconflict":
                titulo =
                    "Conflicto de identidad";

                mensaje =
                    "El correo autenticado ya está relacionado con un Object ID diferente. Por seguridad, GestionKPIs no modificó la vinculación automáticamente. Un administrador debe revisar el usuario.";
                break;

            case "missingidentity":
                titulo =
                    "Identidad incompleta";

                mensaje =
                    "Microsoft Entra ID autenticó la cuenta, pero el token recibido no contiene el Object ID necesario para vincular el usuario de forma segura.";
                break;
        }

        Response.StatusCode =
            statusCode ??
            StatusCodes.Status403Forbidden;

        ViewBag.StatusCode =
            Response.StatusCode;

        ViewBag.Title =
            titulo;

        ViewBag.Message =
            mensaje;

        ViewBag.Email =
            _currentUser.Email;

        ViewBag.DisplayName =
            _currentUser.DisplayName;

        return View();
    }
}
