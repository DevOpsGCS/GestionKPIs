using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore;
using GestionKPIs.Web.Data.Seed;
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
builder.Services.AddControllersWithViews();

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

var app = builder.Build();

// ======================================================
// INICIALIZACIÓN DE DATOS BASE
// ======================================================

using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(
        scope.ServiceProvider
    );
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
