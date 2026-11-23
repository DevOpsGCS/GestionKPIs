using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Seguridad;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class UsuariosController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IPermissionService _permissionService;

    public UsuariosController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IPermissionService permissionService)
    {
        _context = context;
        _currentUser = currentUser;
        _permissionService = permissionService;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Usuario.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        CancellationToken cancellationToken = default)
    {
        estado = NormalizarEstado(estado);

        var query = _context.Usuarios
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x =>
                x.Nombre.Contains(q) ||
                x.Correo.Contains(q) ||
                (x.EntraObjectId != null && x.EntraObjectId.Contains(q)) ||
                (x.Empleado != null &&
                    (x.Empleado.Codigo.Contains(q) ||
                     x.Empleado.NombreCompleto.Contains(q))));
        }

        query = estado switch
        {
            "inactivos" => query.Where(x => !x.Activo),
            "todos" => query,
            _ => query.Where(x => x.Activo)
        };

        var items = await query
            .OrderByDescending(x => x.Activo)
            .ThenBy(x => x.Nombre)
            .Select(x => new UsuarioIndexItemViewModel
            {
                UsuarioId = x.UsuarioId,
                Nombre = x.Nombre,
                Correo = x.Correo,
                EntraObjectId = x.EntraObjectId,
                Rol = x.Rol.Nombre,
                EmpleadoCodigo = x.Empleado != null ? x.Empleado.Codigo : "-",
                EmpleadoNombre = x.Empleado != null ? x.Empleado.NombreCompleto : "Sin empleado vinculado",
                AreaCodigo = x.Empleado != null && x.Empleado.Area != null
                    ? x.Empleado.Area.Codigo
                    : null,
                AreaNombre = x.Empleado != null && x.Empleado.Area != null
                    ? x.Empleado.Area.Nombre
                    : null,
                AlcanceGlobal = x.AlcanceGlobal,
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        return View(new UsuarioIndexViewModel
        {
            Items = items,
            Busqueda = q,
            Estado = estado
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Usuario.Crear)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var model = new UsuarioFormViewModel
        {
            PuedeConfigurarAlcance = await _permissionService.HasPermissionAsync(
                PermissionCodes.Usuario.Alcances,
                cancellationToken)
        };

        await CargarCatalogosAsync(model, null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Usuario.Crear)]
    public async Task<IActionResult> Create(
        UsuarioFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        var puedeConfigurarAlcance = await _permissionService.HasPermissionAsync(
            PermissionCodes.Usuario.Alcances,
            cancellationToken);

        model.PuedeConfigurarAlcance = puedeConfigurarAlcance;
        Normalizar(model);

        if (!puedeConfigurarAlcance)
            model.AlcanceGlobal = false;

        var empleado = await ValidarAsync(
            model,
            usuarioId: null,
            cancellationToken);

        if (!ModelState.IsValid || empleado is null)
        {
            await CargarCatalogosAsync(model, null, cancellationToken);
            return View(model);
        }

        var usuario = new Usuario
        {
            EmpleadoId = empleado.EmpleadoId,
            Nombre = empleado.NombreCompleto,
            Correo = model.Correo,
            EntraObjectId = model.EntraObjectId,
            RolId = model.RolId,
            AlcanceGlobal = model.AlcanceGlobal,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Usuario creado",
            $"El usuario de {usuario.Nombre} fue creado correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Usuario.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.UsuarioId == id)
            .Select(x => new
            {
                x.UsuarioId,
                x.EmpleadoId,
                x.RolId,
                x.Correo,
                x.EntraObjectId,
                x.AlcanceGlobal,
                x.RowVersion,
                Area = x.Empleado != null && x.Empleado.Area != null
                    ? x.Empleado.Area.Codigo + " - " + x.Empleado.Area.Nombre
                    : null
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
            return NotFound();

        var model = new UsuarioFormViewModel
        {
            UsuarioId = usuario.UsuarioId,
            EmpleadoId = usuario.EmpleadoId,
            RolId = usuario.RolId,
            Correo = usuario.Correo,
            EntraObjectId = usuario.EntraObjectId,
            AlcanceGlobal = usuario.AlcanceGlobal,
            AreaDerivada = usuario.Area,
            RowVersion = Convert.ToBase64String(usuario.RowVersion),
            PuedeConfigurarAlcance = await _permissionService.HasPermissionAsync(
                PermissionCodes.Usuario.Alcances,
                cancellationToken)
        };

        await CargarCatalogosAsync(model, usuario.UsuarioId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Usuario.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        UsuarioFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.UsuarioId)
            return BadRequest();

        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(x => x.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound();

        var puedeConfigurarAlcance = await _permissionService.HasPermissionAsync(
            PermissionCodes.Usuario.Alcances,
            cancellationToken);

        model.PuedeConfigurarAlcance = puedeConfigurarAlcance;
        Normalizar(model);

        if (!puedeConfigurarAlcance)
            model.AlcanceGlobal = usuario.AlcanceGlobal;

        var empleado = await ValidarAsync(
            model,
            usuario.UsuarioId,
            cancellationToken);

        if (!ModelState.IsValid || empleado is null)
        {
            await CargarCatalogosAsync(model, usuario.UsuarioId, cancellationToken);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.RowVersion))
        {
            try
            {
                _context.Entry(usuario)
                    .Property(x => x.RowVersion)
                    .OriginalValue = Convert.FromBase64String(model.RowVersion);
            }
            catch (FormatException)
            {
                ModelState.AddModelError(string.Empty,
                    "La versión del registro no es válida. Recargue la pantalla.");
                await CargarCatalogosAsync(model, usuario.UsuarioId, cancellationToken);
                return View(model);
            }
        }

        usuario.EmpleadoId = empleado.EmpleadoId;
        usuario.Nombre = empleado.NombreCompleto;
        usuario.Correo = model.Correo;
        usuario.EntraObjectId = model.EntraObjectId;
        usuario.RolId = model.RolId;
        usuario.AlcanceGlobal = model.AlcanceGlobal;
        usuario.FechaModificacion = DateTimeOffset.UtcNow;
        usuario.UsuarioModificacion = _currentUser.AuditUser;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage(
                "warning",
                "Registro actualizado por otro usuario",
                "No se guardaron los cambios. Recargue el usuario e inténtelo nuevamente.");
            return RedirectToAction(nameof(Edit), new { id });
        }

        SetUiMessage(
            "success",
            "Usuario actualizado",
            $"El usuario de {usuario.Nombre} fue actualizado correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Usuario.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string? rowVersion,
        string? returnQ,
        string returnEstado = "activos",
        CancellationToken cancellationToken = default)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(x => x.UsuarioId == id, cancellationToken);

        if (usuario is null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(rowVersion))
        {
            try
            {
                _context.Entry(usuario)
                    .Property(x => x.RowVersion)
                    .OriginalValue = Convert.FromBase64String(rowVersion);
            }
            catch (FormatException)
            {
                return BadRequest();
            }
        }

        usuario.Activo = !usuario.Activo;
        usuario.FechaModificacion = DateTimeOffset.UtcNow;
        usuario.UsuarioModificacion = _currentUser.AuditUser;

        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            usuario.Activo ? "Usuario restaurado" : "Usuario inactivado",
            $"El usuario fue {(usuario.Activo ? "restaurado" : "inactivado")} correctamente.");

        return RedirectToAction(nameof(Index), new
        {
            q = returnQ,
            estado = returnEstado
        });
    }

    private async Task<Empleado?> ValidarAsync(
        UsuarioFormViewModel model,
        int? usuarioId,
        CancellationToken cancellationToken)
    {
        var rolValido = await _context.Roles
            .AsNoTracking()
            .AnyAsync(x => x.RolId == model.RolId && x.Activo, cancellationToken);

        if (!rolValido)
            ModelState.AddModelError(nameof(model.RolId), "El rol seleccionado no es válido.");

        Empleado? empleado = null;

        if (model.EmpleadoId.HasValue)
        {
            empleado = await _context.Empleados
                .AsNoTracking()
                .Include(x => x.Area)
                .FirstOrDefaultAsync(
                    x => x.EmpleadoId == model.EmpleadoId.Value && x.Activo,
                    cancellationToken);

            if (empleado is null)
            {
                ModelState.AddModelError(nameof(model.EmpleadoId),
                    "El empleado seleccionado no es válido o está inactivo.");
            }
            else
            {
                var yaVinculado = await _context.Usuarios
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.EmpleadoId == empleado.EmpleadoId &&
                        (!usuarioId.HasValue || x.UsuarioId != usuarioId.Value),
                        cancellationToken);

                if (yaVinculado)
                {
                    ModelState.AddModelError(nameof(model.EmpleadoId),
                        "El empleado seleccionado ya tiene un usuario asociado.");
                }

                if (!model.AlcanceGlobal && !empleado.AreaId.HasValue)
                {
                    ModelState.AddModelError(nameof(model.EmpleadoId),
                        "El empleado debe pertenecer a un área para utilizar alcance por área.");
                }

                model.AreaDerivada = empleado.Area is null
                    ? null
                    : $"{empleado.Area.Codigo} - {empleado.Area.Nombre}";
            }
        }

        if (await _context.Usuarios.AsNoTracking().AnyAsync(
                x => x.Correo == model.Correo &&
                     (!usuarioId.HasValue || x.UsuarioId != usuarioId.Value),
                cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Correo),
                "Ya existe un usuario con ese correo.");
        }

        if (!string.IsNullOrWhiteSpace(model.EntraObjectId) &&
            await _context.Usuarios.AsNoTracking().AnyAsync(
                x => x.EntraObjectId == model.EntraObjectId &&
                     (!usuarioId.HasValue || x.UsuarioId != usuarioId.Value),
                cancellationToken))
        {
            ModelState.AddModelError(nameof(model.EntraObjectId),
                "Ya existe un usuario con ese Object ID de Microsoft Entra.");
        }

        return empleado;
    }

    private async Task CargarCatalogosAsync(
        UsuarioFormViewModel model,
        int? usuarioId,
        CancellationToken cancellationToken)
    {
        model.Roles = await _context.Roles
            .AsNoTracking()
            .Where(x => x.Activo || x.RolId == model.RolId)
            .OrderBy(x => x.Nombre)
            .Select(x => new SelectListItem
            {
                Value = x.RolId.ToString(),
                Text = x.Codigo + " - " + x.Nombre
            })
            .ToListAsync(cancellationToken);

        var ocupados = _context.Usuarios
            .AsNoTracking()
            .Where(x => x.EmpleadoId.HasValue &&
                        (!usuarioId.HasValue || x.UsuarioId != usuarioId.Value))
            .Select(x => x.EmpleadoId!.Value);

        model.Empleados = await _context.Empleados
            .AsNoTracking()
            .Where(x => x.Activo && !ocupados.Contains(x.EmpleadoId))
            .OrderBy(x => x.Codigo)
            .Select(x => new SelectListItem
            {
                Value = x.EmpleadoId.ToString(),
                Text = x.Codigo + " - " + x.NombreCompleto +
                       (x.Area != null
                           ? " | " + x.Area.Codigo + " - " + x.Area.Nombre
                           : " | Sin área")
            })
            .ToListAsync(cancellationToken);
    }

    private static void Normalizar(UsuarioFormViewModel model)
    {
        model.Correo = (model.Correo ?? string.Empty).Trim().ToLowerInvariant();
        model.EntraObjectId = string.IsNullOrWhiteSpace(model.EntraObjectId)
            ? null
            : model.EntraObjectId.Trim();
    }

    private static string NormalizarEstado(string? estado)
    {
        estado = (estado ?? "activos").Trim().ToLowerInvariant();
        return estado is "activos" or "inactivos" or "todos"
            ? estado
            : "activos";
    }

    private void SetUiMessage(
        string type,
        string title,
        string message)
    {
        TempData["UiMessageType"] = type;
        TempData["UiMessageTitle"] = title;
        TempData["UiMessage"] = message;
    }
}
