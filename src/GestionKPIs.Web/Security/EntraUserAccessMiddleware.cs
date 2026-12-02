using GestionKPIs.Web.Data;
using GestionKPIs.Web.Services.Auditoria;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Security;

/// <summary>
/// S3.2
/// Valida que la identidad autenticada por Microsoft Entra ID exista
/// en kpi.Usuarios.
///
/// Flujo:
/// 1. Busca por EntraObjectId.
/// 2. Si todavía no está vinculado, busca por correo.
/// 3. Si el correo coincide y EntraObjectId está vacío, lo vincula una sola vez.
/// 4. Si está inactivo/no existe/conflicta, redirige a una pantalla controlada.
/// 5. Actualiza FechaUltimoAcceso de forma controlada.
///
/// No reemplaza PermissionService ni UserScopeService.
/// </summary>
public sealed class EntraUserAccessMiddleware : IMiddleware
{
    private static readonly TimeSpan UltimoAccesoIntervalo =
        TimeSpan.FromMinutes(30);

    private const string AuditSessionCookie =
        "GestionKPIs.AuditSession";

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IAuditoriaService _auditoria;
    private readonly ILogger<EntraUserAccessMiddleware> _logger;

    public EntraUserAccessMiddleware(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IAuditoriaService auditoria,
        ILogger<EntraUserAccessMiddleware> logger)
    {
        _context = context;
        _currentUser = currentUser;
        _auditoria = auditoria;
        _logger = logger;
    }

    public async Task InvokeAsync(
        HttpContext context,
        RequestDelegate next)
    {
        // Si aún no está autenticado, dejamos que Authorization provoque
        // el challenge normal hacia Microsoft Entra ID.
        if (!_currentUser.IsAuthenticated)
        {
            await next(context);
            return;
        }

        // Evita ciclos y permite que la pantalla de error cargue sus recursos.
        if (DebeOmitirse(context.Request.Path))
        {
            await next(context);
            return;
        }

        var objectId =
            Normalizar(_currentUser.EntraObjectId);

        var correo =
            Normalizar(_currentUser.Email);

        // Entra debe entregar un Object ID. No hacemos vinculación automática
        // solo por correo si falta esta identidad estable.
        if (string.IsNullOrWhiteSpace(objectId))
        {
            await RedirigirAccesoDenegadoAsync(
                context,
                "MissingIdentity");
            return;
        }

        // --------------------------------------------------------------
        // 1) Identidad ya vinculada por Object ID
        // --------------------------------------------------------------
        var usuario =
            await _context.Usuarios
                .FirstOrDefaultAsync(
                    x => x.EntraObjectId == objectId,
                    context.RequestAborted);

        if (usuario is not null)
        {
            if (!usuario.Activo)
            {
                await RedirigirAccesoDenegadoAsync(
                    context,
                    "Inactive");
                return;
            }

            await RegistrarUltimoAccesoAsync(
                usuario,
                context.RequestAborted);

            context.Items["GestionKPIs.UsuarioId"] =
                usuario.UsuarioId;

            await RegistrarLoginSiNecesarioAsync(
                context,
                usuario.UsuarioId,
                usuario.Correo,
                context.RequestAborted);

            await next(context);
            return;
        }

        // --------------------------------------------------------------
        // 2) Primera vinculación: fallback por correo
        // --------------------------------------------------------------
        if (string.IsNullOrWhiteSpace(correo))
        {
            await RedirigirAccesoDenegadoAsync(
                context,
                "NotRegistered");
            return;
        }

        usuario =
            await _context.Usuarios
                .FirstOrDefaultAsync(
                    x => x.Correo == correo,
                    context.RequestAborted);

        if (usuario is null)
        {
            _logger.LogWarning(
                "Usuario autenticado en Entra no registrado en GestionKPIs. Correo: {Correo}, OID: {ObjectId}",
                correo,
                objectId);

            await RedirigirAccesoDenegadoAsync(
                context,
                "NotRegistered");
            return;
        }

        if (!usuario.Activo)
        {
            await RedirigirAccesoDenegadoAsync(
                context,
                "Inactive");
            return;
        }

        // Si el correo ya está relacionado a otro Object ID,
        // nunca sobrescribimos silenciosamente la identidad.
        if (!string.IsNullOrWhiteSpace(
                usuario.EntraObjectId) &&
            !usuario.EntraObjectId.Equals(
                objectId,
                StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogError(
                "Conflicto de identidad Entra. UsuarioId {UsuarioId}, correo {Correo}, OID almacenado {OidActual}, OID recibido {OidNuevo}",
                usuario.UsuarioId,
                usuario.Correo,
                usuario.EntraObjectId,
                objectId);

            await RedirigirAccesoDenegadoAsync(
                context,
                "IdentityConflict");
            return;
        }

        var ahora =
            DateTimeOffset.UtcNow;

        var requiereGuardar =
            false;

        // Primera vinculación automática.
        if (string.IsNullOrWhiteSpace(
            usuario.EntraObjectId))
        {
            usuario.EntraObjectId =
                objectId;

            usuario.FechaModificacion =
                ahora;

            usuario.UsuarioModificacion =
                "ENTRA-AUTO-LINK";

            requiereGuardar =
                true;
        }

        // No actualizamos la BD en cada request. Se refresca como máximo
        // una vez por cada 30 minutos por usuario.
        if (!usuario.FechaUltimoAcceso.HasValue ||
            ahora - usuario.FechaUltimoAcceso.Value >=
                UltimoAccesoIntervalo)
        {
            usuario.FechaUltimoAcceso =
                ahora;

            requiereGuardar =
                true;
        }

        if (requiereGuardar)
        {
            try
            {
                await _context.SaveChangesAsync(
                    context.RequestAborted);
            }
            catch (DbUpdateException ex)
            {
                // Puede ocurrir si dos requests del primer login intentan
                // enlazar el mismo OID simultáneamente. Revalidamos.
                _logger.LogWarning(
                    ex,
                    "Se produjo una concurrencia durante la vinculación Entra del usuario {UsuarioId}. Se revalidará la identidad.",
                    usuario.UsuarioId);

                _context.ChangeTracker.Clear();

                var validado =
                    await _context.Usuarios
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.UsuarioId ==
                                    usuario.UsuarioId &&
                                x.Activo &&
                                x.EntraObjectId ==
                                    objectId,
                            context.RequestAborted);

                if (!validado)
                {
                    await RedirigirAccesoDenegadoAsync(
                        context,
                        "IdentityConflict");
                    return;
                }
            }
        }

        context.Items["GestionKPIs.UsuarioId"] =
            usuario.UsuarioId;

        await RegistrarLoginSiNecesarioAsync(
            context,
            usuario.UsuarioId,
            usuario.Correo,
            context.RequestAborted);

        await next(context);
    }

    private async Task RegistrarLoginSiNecesarioAsync(
        HttpContext context,
        int usuarioId,
        string correo,
        CancellationToken cancellationToken)
    {
        if (context.Request.Cookies.ContainsKey(
                AuditSessionCookie))
        {
            return;
        }

        context.Items["GestionKPIs.UsuarioId"] =
            usuarioId;

        await _auditoria.RegistrarAsync(
            modulo: "SEGURIDAD",
            accion: AuditoriaAcciones.Login,
            entidad: "Sesion",
            entidadId: usuarioId.ToString(),
            datosNuevos: new
            {
                Correo = correo
            },
            detalle: "Inicio de sesión mediante Microsoft Entra ID.",
            origen: "ENTRA",
            cancellationToken: cancellationToken);

        context.Response.Cookies.Append(
            AuditSessionCookie,
            "1",
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                IsEssential = true
            });
    }

    private async Task RegistrarUltimoAccesoAsync(
        Models.Seguridad.Usuario usuario,
        CancellationToken cancellationToken)
    {
        var ahora =
            DateTimeOffset.UtcNow;

        if (usuario.FechaUltimoAcceso.HasValue &&
            ahora - usuario.FechaUltimoAcceso.Value <
                UltimoAccesoIntervalo)
        {
            return;
        }

        usuario.FechaUltimoAcceso =
            ahora;

        try
        {
            await _context.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // El último acceso es informativo. Una concurrencia aquí no debe
            // impedir que el usuario continúe operando.
            _logger.LogDebug(
                ex,
                "No se pudo refrescar FechaUltimoAcceso por concurrencia para UsuarioId {UsuarioId}.",
                usuario.UsuarioId);

            _context.ChangeTracker.Clear();
        }
    }

    private static Task RedirigirAccesoDenegadoAsync(
        HttpContext context,
        string reason)
    {
        // PathBase: la aplicación puede publicarse bajo una ruta (p. ej. /kpis).
        var destino =
            context.Request.PathBase +
            "/AccessDenied?reason=" +
            Uri.EscapeDataString(reason);

        context.Response.Redirect(
            destino);

        return Task.CompletedTask;
    }

    private static string? Normalizar(
        string? value)
    {
        value =
            value?.Trim();

        return string.IsNullOrWhiteSpace(value)
            ? null
            : value;
    }

    private static bool DebeOmitirse(
        PathString path)
    {
        return path.StartsWithSegments(
                   "/AccessDenied",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/signin-oidc",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/signout-callback-oidc",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/MicrosoftIdentity",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/css",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/js",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/lib",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/images",
                   StringComparison.OrdinalIgnoreCase)
               ||
               path.StartsWithSegments(
                   "/favicon",
                   StringComparison.OrdinalIgnoreCase);
    }
}
