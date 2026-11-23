using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.NivelesOrganizacionales;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class NivelesOrganizacionalesController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public NivelesOrganizacionalesController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        var estadoNormalizado = NormalizarEstado(estado);

        var query = _context.NivelesOrganizacionales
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

        query = estadoNormalizado switch
        {
            "inactivos" => query.Where(x => !x.Activo),
            "todos" => query,
            _ => query.Where(x => x.Activo)
        };

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var items = await query
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Codigo)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new NivelOrganizacionalListItemViewModel
            {
                NivelOrganizacionalId = x.NivelOrganizacionalId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Orden = x.Orden,
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        return View(new NivelOrganizacionalIndexViewModel
        {
            Items = items,
            Busqueda = q ?? string.Empty,
            Estado = estadoNormalizado,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = totalRegistros
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var model = await _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.NivelOrganizacionalId == id)
            .Select(x => new NivelOrganizacionalDetailsViewModel
            {
                NivelOrganizacionalId = x.NivelOrganizacionalId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Orden = x.Orden,
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                UsuarioCreacion = x.UsuarioCreacion
            })
            .FirstOrDefaultAsync(cancellationToken);

        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Crear)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var maxOrden = await _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .Select(x => (int?)x.Orden)
            .MaxAsync(cancellationToken) ?? 0;

        return View(new NivelOrganizacionalFormViewModel
        {
            Orden = maxOrden + 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Crear)]
    public async Task<IActionResult> Create(
        NivelOrganizacionalFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarDuplicadosAsync(model, null, cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var nivel = new NivelOrganizacional
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Orden = model.Orden!.Value,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.NivelesOrganizacionales.Add(nivel);
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Nivel creado",
            $"El nivel organizacional \"{nivel.Nombre}\" fue creado correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var nivel = await _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.NivelOrganizacionalId == id,
                cancellationToken);

        if (nivel is null)
            return NotFound();

        if (!nivel.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El nivel organizacional \"{nivel.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        return View(new NivelOrganizacionalFormViewModel
        {
            NivelOrganizacionalId = nivel.NivelOrganizacionalId,
            Codigo = nivel.Codigo,
            Nombre = nivel.Nombre,
            Descripcion = nivel.Descripcion,
            Orden = nivel.Orden,
            RowVersion = Convert.ToBase64String(nivel.RowVersion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        NivelOrganizacionalFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.NivelOrganizacionalId)
            return BadRequest();

        Normalize(model);

        if (string.IsNullOrWhiteSpace(model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        await ValidarDuplicadosAsync(
            model,
            model.NivelOrganizacionalId,
            cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var nivel = await _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.NivelOrganizacionalId == id,
                cancellationToken);

        if (nivel is null)
            return NotFound();

        if (!nivel.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El nivel organizacional \"{nivel.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        try
        {
            _context.Entry(nivel)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(model.RowVersion!);

            nivel.Codigo = model.Codigo;
            nivel.Nombre = model.Nombre;
            nivel.Descripcion = model.Descripcion;
            nivel.Orden = model.Orden!.Value;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                "Nivel actualizado",
                $"El nivel organizacional \"{nivel.Nombre}\" fue actualizado correctamente.");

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
            var actual = await _context.NivelesOrganizacionales
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.NivelOrganizacionalId == id,
                    cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion = Convert.ToBase64String(actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El nivel organizacional fue modificado por otro usuario. Revise la información y vuelva a guardar.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.NivelOrganizacional.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var nivel = await _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.NivelOrganizacionalId == id,
                cancellationToken);

        if (nivel is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro.");

            return RedirectToIndex(returnEstado, returnQ, returnPage);
        }

        if (nivel.Activo)
        {
            var asignacionesVigentes = await _context.EmpleadosNiveles
                .AsNoTracking()
                .CountAsync(
                    x => x.NivelOrganizacionalId == id && x.Activo,
                    cancellationToken);

            var perfilesActivos = await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .CountAsync(
                    x => x.NivelOrganizacionalId == id && x.Activo,
                    cancellationToken);

            if (asignacionesVigentes > 0 || perfilesActivos > 0)
            {
                var motivos = new List<string>();

                if (asignacionesVigentes > 0)
                    motivos.Add($"{asignacionesVigentes} asignación(es) vigente(s) de empleado");

                if (perfilesActivos > 0)
                    motivos.Add($"{perfilesActivos} perfil(es) de evaluación activo(s)");

                SetUiMessage(
                    "error",
                    "Inactivación no permitida",
                    $"No se puede inactivar el nivel \"{nivel.Nombre}\" porque está siendo utilizado por {string.Join(" y ", motivos)}.");

                return RedirectToIndex(returnEstado, returnQ, returnPage);
            }
        }

        try
        {
            _context.Entry(nivel)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(rowVersion);

            nivel.Activo = !nivel.Activo;
            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                nivel.Activo ? "Nivel restaurado" : "Nivel inactivado",
                $"El nivel organizacional \"{nivel.Nombre}\" fue {(nivel.Activo ? "restaurado" : "inactivado")} correctamente.");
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
                "El nivel organizacional fue modificado por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToIndex(returnEstado, returnQ, returnPage);
    }

    private async Task ValidarDuplicadosAsync(
        NivelOrganizacionalFormViewModel model,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        var codigo = model.Codigo.ToUpperInvariant();
        var nombre = model.Nombre.ToUpperInvariant();

        var query = _context.NivelesOrganizacionales
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (excluirId.HasValue)
        {
            query = query.Where(
                x => x.NivelOrganizacionalId != excluirId.Value);
        }

        if (await query.AnyAsync(
                x => x.Codigo.ToUpper() == codigo,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe un nivel organizacional con ese código.");
        }

        if (await query.AnyAsync(
                x => x.Nombre.ToUpper() == nombre,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe un nivel organizacional con ese nombre.");
        }
    }

    private static void Normalize(NivelOrganizacionalFormViewModel model)
    {
        model.Codigo = model.Codigo.Trim().ToUpperInvariant();
        model.Nombre = model.Nombre.Trim();
        model.Descripcion = string.IsNullOrWhiteSpace(model.Descripcion)
            ? null
            : model.Descripcion.Trim();
    }

    private static string NormalizarEstado(string? estado)
    {
        var valor = string.IsNullOrWhiteSpace(estado)
            ? "activos"
            : estado.Trim().ToLowerInvariant();

        return valor is "activos" or "inactivos" or "todos"
            ? valor
            : "activos";
    }

    private IActionResult RedirectToIndex(
        string? estado,
        string? q,
        int page)
    {
        return RedirectToAction(
            nameof(Index),
            new
            {
                estado,
                q,
                page = Math.Max(page, 1)
            });
    }

    private void SetUiMessage(string type, string title, string message)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = message;
    }
}
