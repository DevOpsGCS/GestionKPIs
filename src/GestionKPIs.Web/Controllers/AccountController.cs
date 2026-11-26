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
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public AccountController(
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _configuration = configuration;
        _environment = environment;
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
    public IActionResult Logout()
    {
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
