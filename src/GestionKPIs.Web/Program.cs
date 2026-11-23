using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore;
using GestionKPIs.Web.Security;
var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("GestionKPIs")
    ?? throw new InvalidOperationException(
        "No se encontró la cadena de conexión GestionKPIs."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        connectionString,
        sqlOptions =>
        {
            sqlOptions.MigrationsHistoryTable(
                "__EFMigrationsHistory",
                "kpi"
            );
        }
    )
);

// Add services to the container.
// La asignación masiva de KPI por área puede enviar miles de valores de formulario
// (KPI x perfiles x campos de configuración). El límite predeterminado de ASP.NET
// Core es 1,024 valores, por lo que se amplía de forma controlada para este flujo.
builder.Services.Configure<FormOptions>(options =>
{
    options.ValueCountLimit = 10000;
});

builder.Services.AddControllersWithViews(options =>
{
    // Margen adicional para colecciones grandes de KPI/pesos durante el model binding.
    options.MaxModelBindingCollectionSize = 5000;
});

// ======================================================
// AUTENTICACIÓN TEMPORAL PARA DESARROLLO / SIMULACIÓN
// ======================================================
// S2 aún no usa Microsoft Entra ID. Este esquema temporal existe para que
// Forbid() pueda responder HTTP 403 correctamente durante las pruebas de
// permisos y alcance. S3 lo sustituirá por la autenticación real de Entra ID.
const string temporaryAuthScheme = "DevelopmentSimulation";

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = temporaryAuthScheme;
        options.DefaultChallengeScheme = temporaryAuthScheme;
        options.DefaultForbidScheme = temporaryAuthScheme;
    })
    .AddCookie(temporaryAuthScheme, options =>
    {
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// ======================================================
// SEGURIDAD / USUARIO ACTUAL
// ======================================================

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

builder.Services.AddScoped<
    IPermissionService,
    PermissionService>();

builder.Services.AddScoped<
    IUserScopeService,
    UserScopeService>();

builder.Services.AddScoped<
    GestionKPIs.Web.Services.Empleados.IEmpleadoCargaMasivaService,
    GestionKPIs.Web.Services.Empleados.EmpleadoCargaMasivaService>();

builder.Services.AddMemoryCache();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStatusCodePagesWithReExecute("/AccessDenied", "?statusCode={0}");

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
