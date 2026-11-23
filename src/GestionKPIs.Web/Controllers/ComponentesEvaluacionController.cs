using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.ComponentesEvaluacion;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ComponentesEvaluacionController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ComponentesEvaluacionController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Componente.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        var estadoNormalizado = NormalizarEstado(estado);

        var query = _context.ComponentesEvaluacion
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
            .Select(x => new ComponenteEvaluacionListItemViewModel
            {
                ComponenteEvaluacionId = x.ComponenteEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                Orden = x.Orden,
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        return View(new ComponenteEvaluacionIndexViewModel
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
    [PermissionAuthorize(PermissionCodes.Componente.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var model = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.ComponenteEvaluacionId == id)
            .Select(x => new ComponenteEvaluacionDetailsViewModel
            {
                ComponenteEvaluacionId = x.ComponenteEvaluacionId,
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
    [PermissionAuthorize(PermissionCodes.Componente.Crear)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var maxOrden = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .Select(x => (int?)x.Orden)
            .MaxAsync(cancellationToken) ?? 0;

        return View(new ComponenteEvaluacionFormViewModel
        {
            Orden = maxOrden + 1
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Componente.Crear)]
    public async Task<IActionResult> Create(
        ComponenteEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarDuplicadosAsync(model, null, cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var componente = new ComponenteEvaluacion
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Orden = model.Orden!.Value,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.ComponentesEvaluacion.Add(componente);
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Componente creado",
            $"El componente de evaluación \"{componente.Nombre}\" fue creado correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Componente.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var componente = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.ComponenteEvaluacionId == id,
                cancellationToken);

        if (componente is null)
            return NotFound();

        if (!componente.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El componente \"{componente.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        return View(new ComponenteEvaluacionFormViewModel
        {
            ComponenteEvaluacionId = componente.ComponenteEvaluacionId,
            Codigo = componente.Codigo,
            Nombre = componente.Nombre,
            Descripcion = componente.Descripcion,
            Orden = componente.Orden,
            RowVersion = Convert.ToBase64String(componente.RowVersion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Componente.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        ComponenteEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.ComponenteEvaluacionId)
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
            model.ComponenteEvaluacionId,
            cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var componente = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ComponenteEvaluacionId == id,
                cancellationToken);

        if (componente is null)
            return NotFound();

        if (!componente.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El componente \"{componente.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        try
        {
            _context.Entry(componente)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(model.RowVersion!);

            componente.Codigo = model.Codigo;
            componente.Nombre = model.Nombre;
            componente.Descripcion = model.Descripcion;
            componente.Orden = model.Orden!.Value;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                "Componente actualizado",
                $"El componente de evaluación \"{componente.Nombre}\" fue actualizado correctamente.");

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
            var actual = await _context.ComponentesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.ComponenteEvaluacionId == id,
                    cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion = Convert.ToBase64String(actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El componente fue modificado por otro usuario. Revise la información y vuelva a guardar.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Componente.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var componente = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.ComponenteEvaluacionId == id,
                cancellationToken);

        if (componente is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro.");

            return RedirectToIndex(returnEstado, returnQ, returnPage);
        }

        if (componente.Activo)
        {
            var perfilesActivos =
                await _context.PerfilesComponentes
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.ComponenteEvaluacionId ==
                                id &&
                            x.Activo,
                        cancellationToken);

            var kpisActivos =
                await _context.KPIs
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .CountAsync(
                        x =>
                            x.ComponenteEvaluacionId ==
                                id &&
                            x.Activo,
                        cancellationToken);

            if (perfilesActivos > 0 ||
                kpisActivos > 0)
            {
                var razones =
                    new List<string>();

                if (perfilesActivos > 0)
                {
                    razones.Add(
                        $"{perfilesActivos} configuración(es) activa(s) de perfil");
                }

                if (kpisActivos > 0)
                {
                    razones.Add(
                        $"{kpisActivos} KPI activo(s)");
                }

                SetUiMessage(
                    "error",
                    "Inactivación no permitida",
                    $"No se puede inactivar el componente \"{componente.Nombre}\" porque está siendo utilizado por {string.Join(" y ", razones)}.");

                return RedirectToIndex(
                    returnEstado,
                    returnQ,
                    returnPage);
            }
        }

        try
        {
            _context.Entry(componente)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(rowVersion);

            componente.Activo = !componente.Activo;
            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                componente.Activo ? "Componente restaurado" : "Componente inactivado",
                $"El componente de evaluación \"{componente.Nombre}\" fue {(componente.Activo ? "restaurado" : "inactivado")} correctamente.");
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
                "El componente fue modificado por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToIndex(returnEstado, returnQ, returnPage);
    }

    private async Task ValidarDuplicadosAsync(
        ComponenteEvaluacionFormViewModel model,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        var codigo = model.Codigo.ToUpperInvariant();
        var nombre = model.Nombre.ToUpperInvariant();

        var query = _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (excluirId.HasValue)
        {
            query = query.Where(
                x => x.ComponenteEvaluacionId != excluirId.Value);
        }

        if (await query.AnyAsync(
                x => x.Codigo.ToUpper() == codigo,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe un componente de evaluación con ese código.");
        }

        if (await query.AnyAsync(
                x => x.Nombre.ToUpper() == nombre,
                cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Nombre),
                "Ya existe un componente de evaluación con ese nombre.");
        }
    }

    private static void Normalize(ComponenteEvaluacionFormViewModel model)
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
