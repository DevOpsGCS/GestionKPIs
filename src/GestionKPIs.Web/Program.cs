using GestionKPIs.Web.Data;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("GestionKPIs")
    ?? throw new InvalidOperationException(
        "No se encontró la cadena de conexión GestionKPIs."
    );

builder.Services.AddScoped<
    GestionKPIs.Web.Security.SeguridadAuditoriaSaveChangesInterceptor>();

builder.Services.AddScoped<
    GestionKPIs.Web.Security.FuncionalAuditoriaSaveChangesInterceptor>();

builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
{
    options.UseSqlServer(
        connectionString,
        sqlOptions =>
        {
            sqlOptions.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "kpi"
            );
        });

    options.AddInterceptors(
        serviceProvider.GetRequiredService<
            GestionKPIs.Web.Security.SeguridadAuditoriaSaveChangesInterceptor>(),
        serviceProvider.GetRequiredService<
            GestionKPIs.Web.Security.FuncionalAuditoriaSaveChangesInterceptor>());
});

// La asignación masiva de KPI por área puede enviar miles de valores.
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueCountLimit = 10000;
});

builder.Services.AddControllersWithViews(options =>
{
    options.MaxModelBindingCollectionSize = 5000;
});

builder.Services.AddHttpContextAccessor();

// ======================================================
// S3 - AUTENTICACIÓN
// ======================================================
// Development = conserva la simulación actual.
// Entra       = Microsoft Entra ID real.
var configuredAuthenticationMode =
    builder.Configuration["Authentication:Mode"]?
        .Trim();

var authenticationMode =
    !string.IsNullOrWhiteSpace(configuredAuthenticationMode)
        ? configuredAuthenticationMode
        : builder.Environment.IsDevelopment()
            ? "Development"
            : "Entra";

if (!builder.Environment.IsDevelopment() &&
    authenticationMode.Equals(
        "Development",
        StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Authentication:Mode=Development no está permitido fuera del entorno Development.");
}

var useEntra =
    authenticationMode.Equals(
        "Entra",
        StringComparison.OrdinalIgnoreCase);

if (useEntra)
{
    builder.Services
        .AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
        .AddMicrosoftIdentityWebApp(
            builder.Configuration.GetSection("AzureAd"));

    // Microsoft.Identity.Web utiliza una cookie interna para la sesión.
    // Estandarizamos el acceso denegado hacia la pantalla propia del sistema.
    builder.Services.Configure<CookieAuthenticationOptions>(
        CookieAuthenticationDefaults.AuthenticationScheme,
        options =>
        {
            options.AccessDeniedPath = "/AccessDenied";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy =
                CookieSecurePolicy.Always;
            options.Cookie.SameSite =
                SameSiteMode.Lax;
            options.SlidingExpiration = true;
        });

    // S3.2: valida/vincula la identidad Entra contra kpi.Usuarios
    // antes de ejecutar la autorización funcional.
    builder.Services.AddScoped<EntraUserAccessMiddleware>();

    // En modo Entra toda la aplicación exige autenticación.
    // Los permisos funcionales siguen siendo controlados por
    // PermissionService y la matriz de kpi.RolesPermisos.
    builder.Services.AddAuthorization(options =>
    {
        options.FallbackPolicy =
            new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
    });

    builder.Services.AddScoped<
        ICurrentUserService,
        EntraCurrentUserService>();
}
else
{
    // ==================================================
    // DESARROLLO / SIMULACIÓN EXISTENTE
    // ==================================================
    const string temporaryAuthScheme =
        "DevelopmentSimulation";

    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme =
                temporaryAuthScheme;

            options.DefaultChallengeScheme =
                temporaryAuthScheme;

            options.DefaultForbidScheme =
                temporaryAuthScheme;
        })
        .AddCookie(temporaryAuthScheme, options =>
        {
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status401Unauthorized;

                return Task.CompletedTask;
            };

            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode =
                    StatusCodes.Status403Forbidden;

                return Task.CompletedTask;
            };
        });

    builder.Services.AddAuthorization();

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddScoped<
            ICurrentUserService,
            DevelopmentCurrentUserService>();
    }
    else
    {
        builder.Services.AddScoped<
            ICurrentUserService,
            UnconfiguredCurrentUserService>();
    }
}

// ======================================================
// SEGURIDAD / AUTORIZACIÓN DE NEGOCIO
// ======================================================

builder.Services.AddScoped<
    IPermissionService,
    PermissionService>();

builder.Services.AddScoped<
    IUserScopeService,
    UserScopeService>();

builder.Services.AddScoped<
    GestionKPIs.Web.Services.Auditoria.IAuditoriaService,
    GestionKPIs.Web.Services.Auditoria.AuditoriaService>();

builder.Services.AddScoped<
    GestionKPIs.Web.Services.Empleados.IEmpleadoCargaMasivaService,
    GestionKPIs.Web.Services.Empleados.EmpleadoCargaMasivaService>();

builder.Services.AddMemoryCache();

// Avisos de altas, cambios de nombre y bajas de empleados a la Evaluación de Desempeño Actitudinal
// (Actitudinal:Url y Actitudinal:Clave; sin ellos no se avisa nada).
builder.Services.AddHttpClient<
    GestionKPIs.Web.Services.Actitudinal.IAvisoActitudinalService,
    GestionKPIs.Web.Services.Actitudinal.AvisoActitudinalService>(
        client => client.Timeout = TimeSpan.FromSeconds(10));

var app = builder.Build();

// ======================================================
// PUBLICACIÓN DETRÁS DE UN PROXY (Caddy en producción)
// ======================================================
// Proxy:Habilitado=true → el esquema (https) y la IP real llegan en
// X-Forwarded-Proto / X-Forwarded-For. Sin esto, Entra ID recibiría
// una dirección de regreso http:// y el inicio de sesión fallaría.
// Solo debe activarse cuando la aplicación no está expuesta directamente.
if (builder.Configuration.GetValue<bool>("Proxy:Habilitado"))
{
    var opcionesProxy = new ForwardedHeadersOptions
    {
        ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto
    };

    opcionesProxy.KnownIPNetworks.Clear();
    opcionesProxy.KnownProxies.Clear();

    app.UseForwardedHeaders(opcionesProxy);
}

// RutaBase (p. ej. /kpis): la aplicación se publica bajo esa ruta del
// dominio. La dirección de regreso de Entra queda en
// https://<dominio><RutaBase>/signin-oidc.
var rutaBase = builder.Configuration["RutaBase"];

if (!string.IsNullOrWhiteSpace(rutaBase))
{
    app.UsePathBase(rutaBase);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStatusCodePagesWithReExecute(
    "/AccessDenied",
    "?statusCode={0}");

app.UseRouting();

app.UseAuthentication();

if (useEntra)
{
    app.UseMiddleware<EntraUserAccessMiddleware>();
}

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
