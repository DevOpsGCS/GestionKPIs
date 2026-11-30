using GestionKPIs.Web.Services.Auditoria;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestionKPIs.Web.Controllers;

/// <summary>
/// S3.3 - Administración de la sesión de autenticación.
/// </summary>
[Route("Account")]
public sealed class AccountController : Controller
{
    private const string AuditSessionCookie =
        "GestionKPIs.AuditSession";

    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly IAuditoriaService _auditoria;

    public AccountController(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        IAuditoriaService auditoria)
    {
        _configuration = configuration;
        _environment = environment;
        _auditoria = auditoria;
    }

    /// <summary>
    /// Cierra tanto la sesión local (cookie) como la sesión OIDC
    /// de Microsoft Entra ID.
    ///
    /// Se usa POST + antiforgery para evitar cierres de sesión
    /// provocados por enlaces externos.
    /// </summary>
    [Authorize]
    [HttpPost("Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        await _auditoria.RegistrarAsync(
            modulo: "SEGURIDAD",
            accion: AuditoriaAcciones.Logout,
            entidad: "Sesion",
            entidadId: User.Identity?.Name,
            detalle: "Cierre de sesión solicitado por el usuario.",
            origen: "ENTRA",
            cancellationToken: cancellationToken);

        Response.Cookies.Delete(
            AuditSessionCookie);
        var mode =
            (_configuration["Authentication:Mode"] ?? string.Empty)
                .Trim();

        var useEntra =
            mode.Equals(
                "Entra",
                StringComparison.OrdinalIgnoreCase);

        if (useEntra)
        {
            var properties =
                new AuthenticationProperties
                {
                    RedirectUri =
                        Url.Action(
                            nameof(SignedOut),
                            "Account")
                        ?? "/Account/SignedOut"
                };

            return SignOut(
                properties,
                CookieAuthenticationDefaults.AuthenticationScheme,
                OpenIdConnectDefaults.AuthenticationScheme);
        }

        // En Development la identidad es simulada y no existe
        // una sesión externa que cerrar.
        return RedirectToAction(
            nameof(SignedOut));
    }

    /// <summary>
    /// Pantalla pública posterior al logout.
    /// Debe permanecer anónima para no provocar un login inmediato.
    /// </summary>
    [AllowAnonymous]
    [HttpGet("SignedOut")]
    public IActionResult SignedOut()
    {
        return View();
    }
}
