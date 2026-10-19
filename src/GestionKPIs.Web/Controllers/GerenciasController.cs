using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Gerencias;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

/// <summary>
/// Controlador temporal del CRUD existente.
/// Aunque las vistas todavía se llaman "Gerencias", el modelo persistente
/// ya trabaja con Direccion/Direcciones para permitir compilar y generar
/// la migración de refactor.
/// Después de aplicar la migración renombraremos este CRUD a Direcciones.
/// </summary>
public sealed class GerenciasController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public GerenciasController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    // =========================================================
    // INDEX
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        CancellationToken cancellationToken = default)
    {
        var estadoNormalizado = string.IsNullOrWhiteSpace(estado)
            ? "activos"
            : estado.Trim().ToLowerInvariant();

        var query = _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                (x.Descripcion != null &&
                 x.Descripcion.Contains(q)));
        }

        if (estadoNormalizado == "activos")
        {
            query = query.Where(x => x.Activo);
        }
        else if (estadoNormalizado == "inactivos")
        {
            query = query.Where(x => !x.Activo);
        }
        else if (estadoNormalizado != "todos")
        {
            estadoNormalizado = "activos";
            query = query.Where(x => x.Activo);
        }

        var direcciones = await query
            .OrderBy(x => x.Codigo)
            .Select(x => new GerenciaListItemViewModel
            {
                GerenciaId = x.DireccionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(
                    x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        ViewBag.Busqueda = q ?? string.Empty;
        ViewBag.Estado = estadoNormalizado;
        ViewBag.Total = direcciones.Count;

        return View(direcciones);
    }

    // =========================================================
    // DETAILS
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var direccion = await _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.DireccionId == id)
            .Select(x => new GerenciaDetailsViewModel
            {
                GerenciaId = x.DireccionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                UsuarioCreacion = x.UsuarioCreacion,
                FechaModificacion = x.FechaModificacion,
                UsuarioModificacion = x.UsuarioModificacion
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (direccion is null)
            return NotFound();

        return View(direccion);
    }

    // =========================================================
    // CREATE - GET
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Crear)]
    public IActionResult Create()
    {
        return View(new GerenciaFormViewModel());
    }

    // =========================================================
    // CREATE - POST
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Gerencia.Crear)]
    public async Task<IActionResult> Create(
        GerenciaFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);

        if (await CodigoExisteAsync(
                model.Codigo,
                null,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe una dirección con ese código.");
        }

        if (await NombreExisteAsync(
                model.Nombre,
                null,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe una dirección con ese nombre.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var direccion = new Direccion
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.Direcciones.Add(direccion);

        await _context.SaveChangesAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Dirección creada",
            $"La dirección \"{direccion.Nombre}\" fue creada correctamente."
        );

        return RedirectToAction(nameof(Index));
    }

    // =========================================================
    // EDIT - GET
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var direccion = await _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.DireccionId == id,
                cancellationToken);

        if (direccion is null)
            return NotFound();

        // Un registro inactivo no puede editarse.
        if (!direccion.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"La dirección \"{direccion.Nombre}\" está inactiva y no puede editarse."
            );

            return RedirectToAction(
                nameof(Index),
                new { estado = "inactivos" });
        }

        var model = new GerenciaFormViewModel
        {
            GerenciaId = direccion.DireccionId,
            Codigo = direccion.Codigo,
            Nombre = direccion.Nombre,
            Descripcion = direccion.Descripcion,
            RowVersion = Convert.ToBase64String(
                direccion.RowVersion)
        };

        return View(model);
    }

    // =========================================================
    // EDIT - POST
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Gerencia.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        GerenciaFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.GerenciaId)
            return BadRequest();

        Normalize(model);

        if (string.IsNullOrWhiteSpace(model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        if (await CodigoExisteAsync(
                model.Codigo,
                model.GerenciaId,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe otra dirección con ese código.");
        }

        if (await NombreExisteAsync(
                model.Nombre,
                model.GerenciaId,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe otra dirección con ese nombre.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var direccion = await _context.Direcciones
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.DireccionId == id,
                cancellationToken);

        if (direccion is null)
            return NotFound();

        if (!direccion.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"La dirección \"{direccion.Nombre}\" está inactiva y no puede editarse."
            );

            return RedirectToAction(
                nameof(Index),
                new { estado = "inactivos" });
        }

        try
        {
            _context.Entry(direccion)
                .Property(x => x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        model.RowVersion!);

            direccion.Codigo = model.Codigo;
            direccion.Nombre = model.Nombre;
            direccion.Descripcion = model.Descripcion;
            direccion.FechaModificacion =
                DateTimeOffset.UtcNow;
            direccion.UsuarioModificacion =
                _currentUser.AuditUser;

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Dirección actualizada",
                $"La dirección \"{direccion.Nombre}\" fue actualizada correctamente."
            );

            return RedirectToAction(nameof(Index));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(
                string.Empty,
                "La versión del registro no es válida. Vuelva a cargar la pantalla.");

            return View(model);
        }
        catch (DbUpdateConcurrencyException)
        {
            var actual = await _context.Direcciones
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.DireccionId == id,
                    cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion =
                Convert.ToBase64String(
                    actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "La dirección fue modificada por otro usuario. Revise la información y vuelva a guardar.");

            return View(model);
        }
    }

    // =========================================================
    // INACTIVAR / RESTAURAR
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(
        PermissionCodes.Gerencia.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        CancellationToken cancellationToken = default)
    {
        var direccion = await _context.Direcciones
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.DireccionId == id,
                cancellationToken);

        if (direccion is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro."
            );

            return RedirectToAction(
                nameof(Index),
                new
                {
                    estado = returnEstado,
                    q = returnQ
                });
        }

        try
        {
            _context.Entry(direccion)
                .Property(x => x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        rowVersion);

            direccion.Activo = !direccion.Activo;
            direccion.FechaModificacion =
                DateTimeOffset.UtcNow;
            direccion.UsuarioModificacion =
                _currentUser.AuditUser;

            await _context.SaveChangesAsync(
                cancellationToken);

            if (direccion.Activo)
            {
                SetUiMessage(
                    "success",
                    "Dirección restaurada",
                    $"La dirección \"{direccion.Nombre}\" fue restaurada correctamente."
                );
            }
            else
            {
                SetUiMessage(
                    "success",
                    "Dirección inactivada",
                    $"La dirección \"{direccion.Nombre}\" fue inactivada correctamente."
                );
            }
        }
        catch (FormatException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La versión del registro no es válida. Actualice la pantalla e intente nuevamente."
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La dirección fue modificada por otro usuario. Actualice la pantalla e intente nuevamente."
            );
        }

        return RedirectToAction(
            nameof(Index),
            new
            {
                estado = returnEstado,
                q = returnQ
            });
    }

    // =========================================================
    // VALIDAR CÓDIGO DUPLICADO
    // =========================================================

    private async Task<bool> CodigoExisteAsync(
        string codigo,
        int? excluirDireccionId,
        CancellationToken cancellationToken)
    {
        codigo = codigo
            .Trim()
            .ToUpperInvariant();

        var query = _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.Codigo.ToUpper() == codigo);

        if (excluirDireccionId.HasValue)
        {
            query = query.Where(x =>
                x.DireccionId !=
                excluirDireccionId.Value);
        }

        return await query.AnyAsync(
            cancellationToken);
    }

    // =========================================================
    // VALIDAR NOMBRE DUPLICADO
    // =========================================================

    private async Task<bool> NombreExisteAsync(
        string nombre,
        int? excluirDireccionId,
        CancellationToken cancellationToken)
    {
        nombre = nombre
            .Trim()
            .ToUpperInvariant();

        var query = _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.Nombre.ToUpper() == nombre);

        if (excluirDireccionId.HasValue)
        {
            query = query.Where(x =>
                x.DireccionId !=
                excluirDireccionId.Value);
        }

        return await query.AnyAsync(
            cancellationToken);
    }

    // =========================================================
    // NORMALIZAR DATOS
    // =========================================================

    private static void Normalize(
        GerenciaFormViewModel model)
    {
        model.Codigo = model.Codigo
            .Trim()
            .ToUpperInvariant();

        model.Nombre =
            model.Nombre.Trim();

        if (!string.IsNullOrWhiteSpace(
            model.Descripcion))
        {
            model.Descripcion =
                model.Descripcion.Trim();
        }
        else
        {
            model.Descripcion = null;
        }
    }

    // =========================================================
    // MENSAJES UI
    // =========================================================

    private void SetUiMessage(
        string type,
        string title,
        string message)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = message;
    }
}