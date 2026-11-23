using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Data.Seed;

public static class EmployeeSecuritySeed
{
    public static async Task InitializeAsync(ApplicationDbContext context)
    {
        var definitions = new[]
        {
            new { Code = PermissionCodes.Empleado.Listar, Name = "Listar empleados", Order = 301 },
            new { Code = PermissionCodes.Empleado.Crear, Name = "Crear empleados", Order = 302 },
            new { Code = PermissionCodes.Empleado.Editar, Name = "Editar empleados", Order = 303 },
            new { Code = PermissionCodes.Empleado.InactivarRestaurar, Name = "Inactivar o restaurar empleados", Order = 304 }
        };

        foreach (var item in definitions)
        {
            var permiso = await context.Permisos
                .FirstOrDefaultAsync(x => x.Codigo == item.Code);

            if (permiso is null)
            {
                context.Permisos.Add(new Permiso
                {
                    Codigo = item.Code,
                    Modulo = "EMPLEADO",
                    Nombre = item.Name,
                    Descripcion = item.Name,
                    Orden = item.Order,
                    Activo = true,
                    FechaCreacion = DateTimeOffset.UtcNow
                });
            }
        }

        await context.SaveChangesAsync();

        var permisos = await context.Permisos
            .Where(x => definitions.Select(d => d.Code).Contains(x.Codigo))
            .ToListAsync();

        var administrador = await context.Roles
            .FirstOrDefaultAsync(x => x.Codigo == "ADMINISTRADOR");

        if (administrador != null)
        {
            foreach (var permiso in permisos)
            {
                var existe = await context.RolesPermisos.AnyAsync(x =>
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

        var rolesLectura = await context.Roles
            .Where(x => x.Codigo == "DIRECTOR" || x.Codigo == "REVISADOR" || x.Codigo == "RESPONSABLE_KPI")
            .ToListAsync();

        var permisoListar = permisos.FirstOrDefault(x => x.Codigo == PermissionCodes.Empleado.Listar);

        if (permisoListar != null)
        {
            foreach (var rol in rolesLectura)
            {
                var existe = await context.RolesPermisos.AnyAsync(x =>
                    x.RolId == rol.RolId && x.PermisoId == permisoListar.PermisoId);

                if (!existe)
                {
                    context.RolesPermisos.Add(new RolPermiso
                    {
                        RolId = rol.RolId,
                        PermisoId = permisoListar.PermisoId,
                        Activo = true,
                        FechaCreacion = DateTimeOffset.UtcNow,
                        UsuarioCreacion = "SEED"
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }
}
