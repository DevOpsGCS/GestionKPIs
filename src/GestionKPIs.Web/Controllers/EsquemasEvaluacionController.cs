using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.EsquemasEvaluacion;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class EsquemasEvaluacionController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public EsquemasEvaluacionController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Esquema.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var estadoNormalizado = NormalizarEstado(estado);

        var query = _context.EsquemasEvaluacion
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

        query = AplicarFiltroEstado(query, estadoNormalizado);

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var items = await query
            .OrderByDescending(x => x.VigenciaDesde)
            .ThenBy(x => x.Codigo)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new EsquemaEvaluacionListItemViewModel
            {
                EsquemaEvaluacionId = x.EsquemaEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                VigenciaDesde = x.VigenciaDesde,
                VigenciaHasta = x.VigenciaHasta,
                TotalPerfiles = _context.PerfilesEvaluacion
                    .IgnoreQueryFilters()
                    .Count(p => p.EsquemaEvaluacionId == x.EsquemaEvaluacionId),
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        return View(new EsquemaEvaluacionIndexViewModel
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
    [PermissionAuthorize(PermissionCodes.Esquema.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var esquema = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.EsquemaEvaluacionId == id)
            .Select(x => new EsquemaEvaluacionDetailsViewModel
            {
                EsquemaEvaluacionId = x.EsquemaEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                VigenciaDesde = x.VigenciaDesde,
                VigenciaHasta = x.VigenciaHasta,
                TotalPerfiles = _context.PerfilesEvaluacion
                    .IgnoreQueryFilters()
                    .Count(p => p.EsquemaEvaluacionId == x.EsquemaEvaluacionId),
                PerfilesActivos = _context.PerfilesEvaluacion
                    .IgnoreQueryFilters()
                    .Count(p => p.EsquemaEvaluacionId == x.EsquemaEvaluacionId && p.Activo),
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                UsuarioCreacion = x.UsuarioCreacion
            })
            .FirstOrDefaultAsync(cancellationToken);

        return esquema is null ? NotFound() : View(esquema);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Esquema.Configurar)]
    public IActionResult Create()
    {
        var anio = DateTime.Today.Year;

        return View(new EsquemaEvaluacionFormViewModel
        {
            VigenciaDesde = new DateOnly(anio, 1, 1),
            VigenciaHasta = new DateOnly(anio, 12, 31)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Esquema.Configurar)]
    public async Task<IActionResult> Create(
        EsquemaEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarFormularioAsync(model, null, cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var esquema = new EsquemaEvaluacion
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            VigenciaDesde = model.VigenciaDesde!.Value,
            VigenciaHasta = model.VigenciaHasta,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };

        _context.EsquemasEvaluacion.Add(esquema);
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Esquema creado",
            $"El esquema de evaluación \"{esquema.Nombre}\" fue creado correctamente.");

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Esquema.Configurar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var esquema = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EsquemaEvaluacionId == id,
                cancellationToken);

        if (esquema is null)
            return NotFound();

        if (!esquema.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El esquema de evaluación \"{esquema.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        return View(new EsquemaEvaluacionFormViewModel
        {
            EsquemaEvaluacionId = esquema.EsquemaEvaluacionId,
            Codigo = esquema.Codigo,
            Nombre = esquema.Nombre,
            Descripcion = esquema.Descripcion,
            VigenciaDesde = esquema.VigenciaDesde,
            VigenciaHasta = esquema.VigenciaHasta,
            RowVersion = Convert.ToBase64String(esquema.RowVersion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Esquema.Configurar)]
    public async Task<IActionResult> Edit(
        int id,
        EsquemaEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.EsquemaEvaluacionId)
            return BadRequest();

        Normalize(model);

        if (string.IsNullOrWhiteSpace(model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        await ValidarFormularioAsync(
            model,
            model.EsquemaEvaluacionId,
            cancellationToken);

        if (!ModelState.IsValid)
            return View(model);

        var esquema = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.EsquemaEvaluacionId == id,
                cancellationToken);

        if (esquema is null)
            return NotFound();

        if (!esquema.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El esquema de evaluación \"{esquema.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        try
        {
            _context.Entry(esquema)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(model.RowVersion!);

            esquema.Codigo = model.Codigo;
            esquema.Nombre = model.Nombre;
            esquema.Descripcion = model.Descripcion;
            esquema.VigenciaDesde = model.VigenciaDesde!.Value;
            esquema.VigenciaHasta = model.VigenciaHasta;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                "Esquema actualizado",
                $"El esquema de evaluación \"{esquema.Nombre}\" fue actualizado correctamente.");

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
            var actual = await _context.EsquemasEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.EsquemaEvaluacionId == id,
                    cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion = Convert.ToBase64String(actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El esquema de evaluación fue modificado por otro usuario. Revise la información y vuelva a guardar.");

            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Esquema.Configurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var esquema = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.EsquemaEvaluacionId == id,
                cancellationToken);

        if (esquema is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro.");

            return RedirectToIndex(returnEstado, returnQ, returnPage);
        }

        if (esquema.Activo)
        {
            var perfilesActivos = await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .CountAsync(
                    x => x.EsquemaEvaluacionId == esquema.EsquemaEvaluacionId && x.Activo,
                    cancellationToken);

            if (perfilesActivos > 0)
            {
                SetUiMessage(
                    "error",
                    "Inactivación no permitida",
                    $"No se puede inactivar el esquema \"{esquema.Nombre}\" porque tiene {perfilesActivos} perfil(es) de evaluación activo(s). Primero debe inactivar los perfiles asociados.");

                return RedirectToIndex(returnEstado, returnQ, returnPage);
            }
        }
        else
        {
            var existeSolapamiento = await ExisteSolapamientoAsync(
                esquema.VigenciaDesde,
                esquema.VigenciaHasta,
                esquema.EsquemaEvaluacionId,
                cancellationToken);

            if (existeSolapamiento)
            {
                SetUiMessage(
                    "error",
                    "Restauración no permitida",
                    "No se puede restaurar el esquema porque su vigencia se superpone con otro esquema activo.");

                return RedirectToIndex(returnEstado, returnQ, returnPage);
            }
        }

        try
        {
            _context.Entry(esquema)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(rowVersion);

            esquema.Activo = !esquema.Activo;

            await _context.SaveChangesAsync(cancellationToken);

            SetUiMessage(
                "success",
                esquema.Activo ? "Esquema restaurado" : "Esquema inactivado",
                $"El esquema de evaluación \"{esquema.Nombre}\" fue {(esquema.Activo ? "restaurado" : "inactivado")} correctamente.");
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
                "El esquema de evaluación fue modificado por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToIndex(returnEstado, returnQ, returnPage);
    }

    private async Task ValidarFormularioAsync(
        EsquemaEvaluacionFormViewModel model,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        if (model.VigenciaDesde.HasValue &&
            model.VigenciaHasta.HasValue &&
            model.VigenciaHasta.Value < model.VigenciaDesde.Value)
        {
            ModelState.AddModelError(
                nameof(model.VigenciaHasta),
                "La vigencia hasta no puede ser anterior a la vigencia desde.");
        }

        var codigo = model.Codigo.ToUpperInvariant();

        var queryCodigo = _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Codigo.ToUpper() == codigo);

        if (excluirId.HasValue)
        {
            queryCodigo = queryCodigo.Where(
                x => x.EsquemaEvaluacionId != excluirId.Value);
        }

        if (await queryCodigo.AnyAsync(cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe un esquema de evaluación con ese código.");
        }

        if (model.VigenciaDesde.HasValue &&
            (!model.VigenciaHasta.HasValue ||
             model.VigenciaHasta.Value >= model.VigenciaDesde.Value))
        {
            var existeSolapamiento = await ExisteSolapamientoAsync(
                model.VigenciaDesde.Value,
                model.VigenciaHasta,
                excluirId,
                cancellationToken);

            if (existeSolapamiento)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    "La vigencia indicada se superpone con otro esquema de evaluación activo.");

                ModelState.AddModelError(
                    nameof(model.VigenciaHasta),
                    "Ajuste las fechas para que los esquemas activos no tengan períodos superpuestos.");
            }
        }
    }

    private async Task<bool> ExisteSolapamientoAsync(
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        var query = _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo);

        if (excluirId.HasValue)
        {
            query = query.Where(
                x => x.EsquemaEvaluacionId != excluirId.Value);
        }

        if (vigenciaHasta.HasValue)
        {
            var fechaHasta = vigenciaHasta.Value;

            query = query.Where(x =>
                x.VigenciaDesde <= fechaHasta &&
                (!x.VigenciaHasta.HasValue || x.VigenciaHasta.Value >= vigenciaDesde));
        }
        else
        {
            query = query.Where(x =>
                !x.VigenciaHasta.HasValue || x.VigenciaHasta.Value >= vigenciaDesde);
        }

        return await query.AnyAsync(cancellationToken);
    }

    private static void Normalize(
        EsquemaEvaluacionFormViewModel model)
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

    private static IQueryable<EsquemaEvaluacion> AplicarFiltroEstado(
        IQueryable<EsquemaEvaluacion> query,
        string estado)
    {
        return estado switch
        {
            "inactivos" => query.Where(x => !x.Activo),
            "todos" => query,
            _ => query.Where(x => x.Activo)
        };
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
                page = Math.Max(1, page)
            });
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
