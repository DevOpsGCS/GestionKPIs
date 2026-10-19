using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Gerencias;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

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

        var query = _context.Gerencias
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                (x.Descripcion != null && x.Descripcion.Contains(q)));
        }

        if (estadoNormalizado == "activos")
        {
            query = query.Where(x => x.Activo);
        }
        else if (estadoNormalizado == "inactivos")
        {
            query = query.Where(x => !x.Activo);
        }
        else if (estadoNormalizado == "todos")
        {
            // Sin filtro de estado.
        }
        else
        {
            estadoNormalizado = "activos";
            query = query.Where(x => x.Activo);
        }

        var gerencias = await query
            .OrderBy(x => x.Codigo)
            .Select(x => new GerenciaListItemViewModel
            {
                GerenciaId = x.GerenciaId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        ViewBag.Busqueda = q ?? string.Empty;
        ViewBag.Estado = estadoNormalizado;
        ViewBag.Total = gerencias.Count;

        return View(gerencias);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var gerencia = await _context.Gerencias
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.GerenciaId == id)
            .Select(x => new GerenciaDetailsViewModel
            {
                GerenciaId = x.GerenciaId,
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

        if (gerencia is null)
            return NotFound();

        return View(gerencia);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Crear)]
    public IActionResult Create()
    {
        return View(new GerenciaFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Gerencia.Crear)]
    public async Task<IActionResult> Create(
        GerenciaFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);

        if (await CodigoExisteAsync(model.Codigo, null, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe una gerencia con ese código.");
        }

        if (await NombreExisteAsync(model.Nombre, null, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe una gerencia con ese nombre.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var gerencia = new Gerencia
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.Gerencias.Add(gerencia);
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Gerencia creada",
            $"La gerencia \"{gerencia.Nombre}\" fue creada correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Gerencia.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var gerencia = await _context.Gerencias
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.GerenciaId == id, cancellationToken);

        if (gerencia is null)
            return NotFound();

        if (!gerencia.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"La gerencia \"{gerencia.Nombre}\" está inactiva y no puede editarse. Restáurela primero.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        var model = new GerenciaFormViewModel
        {
            GerenciaId = gerencia.GerenciaId,
            Codigo = gerencia.Codigo,
            Nombre = gerencia.Nombre,
            Descripcion = gerencia.Descripcion,
            RowVersion = Convert.ToBase64String(gerencia.RowVersion)
        };

        return View(model);
    }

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

        if (await CodigoExisteAsync(model.Codigo, model.GerenciaId, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe otra gerencia con ese código.");
        }

        if (await NombreExisteAsync(model.Nombre, model.GerenciaId, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe otra gerencia con ese nombre.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var gerencia = await _context.Gerencias
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.GerenciaId == id, cancellationToken);

        if (gerencia is null)
            return NotFound();

        if (!gerencia.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"La gerencia \"{gerencia.Nombre}\" está inactiva y no puede editarse. Restáurela primero.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        try
        {
            _context.Entry(gerencia)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(model.RowVersion!);

            gerencia.Codigo = model.Codigo;
            gerencia.Nombre = model.Nombre;
            gerencia.Descripcion = model.Descripcion;
            gerencia.FechaModificacion = DateTimeOffset.UtcNow;
            gerencia.UsuarioModificacion = _currentUser.AuditUser;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                "Gerencia actualizada",
                $"La gerencia \"{gerencia.Nombre}\" fue actualizada correctamente.");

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
            var actual = await _context.Gerencias
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.GerenciaId == id, cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion = Convert.ToBase64String(actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "La gerencia fue modificada por otro usuario. Revise la información y vuelva a guardar.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Gerencia.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        CancellationToken cancellationToken = default)
    {
        var gerencia = await _context.Gerencias
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.GerenciaId == id, cancellationToken);

        if (gerencia is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro.");

            return RedirectToAction(
                nameof(Index),
                new { estado = returnEstado, q = returnQ });
        }

        try
        {
            _context.Entry(gerencia)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(rowVersion);

            gerencia.Activo = !gerencia.Activo;
            gerencia.FechaModificacion = DateTimeOffset.UtcNow;
            gerencia.UsuarioModificacion = _currentUser.AuditUser;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                gerencia.Activo ? "Gerencia restaurada" : "Gerencia inactivada",
                gerencia.Activo
                    ? $"La gerencia \"{gerencia.Nombre}\" fue restaurada correctamente."
                    : $"La gerencia \"{gerencia.Nombre}\" fue inactivada correctamente.");
        }
        catch (FormatException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La versión del registro no es válida. Actualice la pantalla e intente nuevamente.");
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La gerencia fue modificada por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToAction(
            nameof(Index),
            new { estado = returnEstado, q = returnQ });
    }

    private async Task<bool> CodigoExisteAsync(
        string codigo,
        int? excluirGerenciaId,
        CancellationToken cancellationToken)
    {
        codigo = codigo.Trim().ToUpperInvariant();

        var query = _context.Gerencias
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Codigo.ToUpper() == codigo);

        if (excluirGerenciaId.HasValue)
        {
            query = query.Where(x => x.GerenciaId != excluirGerenciaId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    private async Task<bool> NombreExisteAsync(
        string nombre,
        int? excluirGerenciaId,
        CancellationToken cancellationToken)
    {
        nombre = nombre.Trim().ToUpperInvariant();

        var query = _context.Gerencias
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Nombre.ToUpper() == nombre);

        if (excluirGerenciaId.HasValue)
        {
            query = query.Where(x => x.GerenciaId != excluirGerenciaId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    private static void Normalize(GerenciaFormViewModel model)
    {
        model.Codigo = model.Codigo.Trim().ToUpperInvariant();
        model.Nombre = model.Nombre.Trim();

        model.Descripcion = string.IsNullOrWhiteSpace(model.Descripcion)
            ? null
            : model.Descripcion.Trim();
    }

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
