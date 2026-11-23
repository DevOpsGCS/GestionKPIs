using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Data.Seed;

public static class EvaluationCatalogSecuritySeed
{
    public static async Task InitializeAsync(
        ApplicationDbContext context)
    {
        var definitions = new[]
        {
            new PermissionSeedItem(
                PermissionCodes.NivelOrganizacional.Listar,
                "NIVEL_ORG",
                "Listar niveles organizacionales",
                301),

            new PermissionSeedItem(
                PermissionCodes.NivelOrganizacional.Crear,
                "NIVEL_ORG",
                "Crear niveles organizacionales",
                302),

            new PermissionSeedItem(
                PermissionCodes.NivelOrganizacional.Editar,
                "NIVEL_ORG",
                "Editar niveles organizacionales",
                303),

            new PermissionSeedItem(
                PermissionCodes.NivelOrganizacional.InactivarRestaurar,
                "NIVEL_ORG",
                "Inactivar o restaurar niveles organizacionales",
                304),

            new PermissionSeedItem(
                PermissionCodes.Componente.Listar,
                "COMPONENTE",
                "Listar componentes de evaluación",
                311),

            new PermissionSeedItem(
                PermissionCodes.Componente.Crear,
                "COMPONENTE",
                "Crear componentes de evaluación",
                312),

            new PermissionSeedItem(
                PermissionCodes.Componente.Editar,
                "COMPONENTE",
                "Editar componentes de evaluación",
                313),

            new PermissionSeedItem(
                PermissionCodes.Componente.InactivarRestaurar,
                "COMPONENTE",
                "Inactivar o restaurar componentes de evaluación",
                314)
        };

        foreach (var item in definitions)
        {
            var permiso = await context.Permisos
                .FirstOrDefaultAsync(x => x.Codigo == item.Codigo);

            if (permiso is null)
            {
                context.Permisos.Add(new Permiso
                {
                    Codigo = item.Codigo,
                    Modulo = item.Modulo,
                    Nombre = item.Nombre,
                    Descripcion = item.Nombre,
                    Orden = item.Orden,
                    Activo = true,
                    FechaCreacion = DateTimeOffset.UtcNow
                });
            }
        }

        await context.SaveChangesAsync();

        var codigos = definitions.Select(x => x.Codigo).ToArray();

        var permisos = await context.Permisos
            .Where(x => codigos.Contains(x.Codigo))
            .ToListAsync();

        var administrador = await context.Roles
            .FirstOrDefaultAsync(x => x.Codigo == "ADMINISTRADOR");

        if (administrador is not null)
        {
            foreach (var permiso in permisos)
            {
                var existe = await context.RolesPermisos
                    .AnyAsync(x =>
                        x.RolId == administrador.RolId &&
                        x.PermisoId == permiso.PermisoId);

                if (!existe)
                {
                    context.RolesPermisos.Add(new RolPermiso
                    {
                        RolId = administrador.RolId,
                        PermisoId = permiso.PermisoId,
                        Activo = true,
                        FechaCreacion = DateTimeOffset.UtcNow,
                        UsuarioCreacion = "SEED"
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }

    private sealed record PermissionSeedItem(
        string Codigo,
        string Modulo,
        string Nombre,
        int Orden);
}
