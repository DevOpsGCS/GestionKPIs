using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Areas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class AreasController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public AreasController(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Area.Listar)]
    public async Task<IActionResult> Index(string? q, int? direccionId, string estado = "activos", int page = 1, CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        var estadoNormalizado = string.IsNullOrWhiteSpace(estado) ? "activos" : estado.Trim().ToLowerInvariant();
        var query = _context.Areas.IgnoreQueryFilters().AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.Codigo.Contains(q) || x.Nombre.Contains(q) ||
                (x.Descripcion != null && x.Descripcion.Contains(q)) || x.Direccion.Nombre.Contains(q));
        }

        if (direccionId.HasValue && direccionId.Value > 0)
            query = query.Where(x => x.DireccionId == direccionId.Value);

        if (estadoNormalizado == "activos") query = query.Where(x => x.Activo);
        else if (estadoNormalizado == "inactivos") query = query.Where(x => !x.Activo);
        else if (estadoNormalizado != "todos") { estadoNormalizado = "activos"; query = query.Where(x => x.Activo); }

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totalPaginas = totalRegistros == 0 ? 0 : (int)Math.Ceiling(totalRegistros / (double)PageSize);
        if (totalPaginas > 0 && page > totalPaginas) page = totalPaginas;

        var items = await query.OrderBy(x => x.Codigo).ThenBy(x => x.Nombre)
            .Skip((page - 1) * PageSize).Take(PageSize)
            .Select(x => new AreaListItemViewModel
            {
                AreaId = x.AreaId, DireccionId = x.DireccionId,
                DireccionCodigo = x.Direccion.Codigo, DireccionNombre = x.Direccion.Nombre,
                Codigo = x.Codigo, Nombre = x.Nombre, Descripcion = x.Descripcion,
                Activo = x.Activo, RowVersion = Convert.ToBase64String(x.RowVersion)
            }).ToListAsync(cancellationToken);

        var direcciones = await _context.Direcciones.IgnoreQueryFilters().AsNoTracking()
            .OrderBy(x => x.Nombre)
            .Select(x => new AreaDireccionOptionViewModel { DireccionId = x.DireccionId, Codigo = x.Codigo, Nombre = x.Nombre, Activo = x.Activo })
            .ToListAsync(cancellationToken);

        return View(new AreaIndexViewModel
        {
            Items = items, Direcciones = direcciones, Busqueda = q ?? string.Empty,
            DireccionId = direccionId, Estado = estadoNormalizado, PaginaActual = page,
            TamanoPagina = PageSize, TotalPaginas = totalPaginas, TotalRegistros = totalRegistros
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Area.Listar)]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var area = await _context.Areas.IgnoreQueryFilters().AsNoTracking().Where(x => x.AreaId == id)
            .Select(x => new AreaDetailsViewModel
            {
                AreaId = x.AreaId, DireccionId = x.DireccionId, DireccionCodigo = x.Direccion.Codigo,
                DireccionNombre = x.Direccion.Nombre, Codigo = x.Codigo, Nombre = x.Nombre,
                Descripcion = x.Descripcion, Activo = x.Activo, FechaCreacion = x.FechaCreacion,
                UsuarioCreacion = x.UsuarioCreacion, FechaModificacion = x.FechaModificacion,
                UsuarioModificacion = x.UsuarioModificacion
            }).FirstOrDefaultAsync(cancellationToken);
        return area is null ? NotFound() : View(area);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Area.Crear)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var model = new AreaFormViewModel();
        await CargarDireccionesAsync(model, null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Area.Crear)]
    public async Task<IActionResult> Create(AreaFormViewModel model, CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarDireccionAsync(model, cancellationToken);
        if (model.DireccionId > 0)
        {
            if (await CodigoExisteAsync(model.DireccionId, model.Codigo, null, cancellationToken))
                ModelState.AddModelError(nameof(model.Codigo), "Ya existe un área con ese código dentro de la dirección seleccionada.");
            if (await NombreExisteAsync(model.DireccionId, model.Nombre, null, cancellationToken))
                ModelState.AddModelError(nameof(model.Nombre), "Ya existe un área con ese nombre dentro de la dirección seleccionada.");
        }
        if (!ModelState.IsValid) { await CargarDireccionesAsync(model, null, cancellationToken); return View(model); }

        var area = new Area { DireccionId = model.DireccionId, Codigo = model.Codigo, Nombre = model.Nombre, Descripcion = model.Descripcion, Activo = true, FechaCreacion = DateTimeOffset.UtcNow, UsuarioCreacion = _currentUser.AuditUser };
        _context.Areas.Add(area);
        await _context.SaveChangesAsync(cancellationToken);
        SetUiMessage("success", "Área creada", $"El área \"{area.Nombre}\" fue creada correctamente.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Area.Editar)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var area = await _context.Areas.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.AreaId == id, cancellationToken);
        if (area is null) return NotFound();
        if (!area.Activo) { SetUiMessage("error", "Edición no permitida", $"El área \"{area.Nombre}\" está inactiva y no puede editarse."); return RedirectToAction(nameof(Index), new { estado = "inactivos" }); }
        var model = new AreaFormViewModel { AreaId = area.AreaId, DireccionId = area.DireccionId, Codigo = area.Codigo, Nombre = area.Nombre, Descripcion = area.Descripcion, RowVersion = Convert.ToBase64String(area.RowVersion) };
        await CargarDireccionesAsync(model, area.DireccionId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Area.Editar)]
    public async Task<IActionResult> Edit(int id, AreaFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (id != model.AreaId) return BadRequest();
        Normalize(model);
        if (string.IsNullOrWhiteSpace(model.RowVersion)) ModelState.AddModelError(string.Empty, "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        await ValidarDireccionAsync(model, cancellationToken);
        if (model.DireccionId > 0)
        {
            if (await CodigoExisteAsync(model.DireccionId, model.Codigo, model.AreaId, cancellationToken)) ModelState.AddModelError(nameof(model.Codigo), "Ya existe otra área con ese código dentro de la dirección seleccionada.");
            if (await NombreExisteAsync(model.DireccionId, model.Nombre, model.AreaId, cancellationToken)) ModelState.AddModelError(nameof(model.Nombre), "Ya existe otra área con ese nombre dentro de la dirección seleccionada.");
        }
        if (!ModelState.IsValid) { await CargarDireccionesAsync(model, model.DireccionId, cancellationToken); return View(model); }

        var area = await _context.Areas.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.AreaId == id, cancellationToken);
        if (area is null) return NotFound();
        if (!area.Activo) { SetUiMessage("error", "Edición no permitida", $"El área \"{area.Nombre}\" está inactiva y no puede editarse."); return RedirectToAction(nameof(Index), new { estado = "inactivos" }); }
        try
        {
            _context.Entry(area).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(model.RowVersion!);
            area.DireccionId = model.DireccionId; area.Codigo = model.Codigo; area.Nombre = model.Nombre; area.Descripcion = model.Descripcion;
            area.FechaModificacion = DateTimeOffset.UtcNow; area.UsuarioModificacion = _currentUser.AuditUser;
            await _context.SaveChangesAsync(cancellationToken);
            SetUiMessage("success", "Área actualizada", $"El área \"{area.Nombre}\" fue actualizada correctamente.");
            return RedirectToAction(nameof(Index));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(string.Empty, "La versión del registro no es válida. Vuelva a cargar la pantalla.");
            await CargarDireccionesAsync(model, model.DireccionId, cancellationToken); return View(model);
        }
        catch (DbUpdateConcurrencyException)
        {
            var actual = await _context.Areas.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.AreaId == id, cancellationToken);
            if (actual is null) return NotFound();
            model.RowVersion = Convert.ToBase64String(actual.RowVersion);
            ModelState.AddModelError(string.Empty, "El área fue modificada por otro usuario. Revise la información y vuelva a guardar.");
            await CargarDireccionesAsync(model, actual.DireccionId, cancellationToken); return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Area.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(int id, string rowVersion, string? returnEstado, string? returnQ, int? returnDireccionId, int returnPage = 1, CancellationToken cancellationToken = default)
    {
        var area = await _context.Areas.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.AreaId == id, cancellationToken);
        if (area is null) return NotFound();
        if (string.IsNullOrWhiteSpace(rowVersion)) { SetUiMessage("error", "Acción no completada", "No fue posible validar la versión del registro."); return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnPage); }

        if (area.Activo)
        {
            var empleadosActivos = await _context.Empleados.IgnoreQueryFilters().AsNoTracking()
                .CountAsync(x => x.AreaId == area.AreaId && x.Activo, cancellationToken);
            if (empleadosActivos > 0)
            {
                var texto = empleadosActivos == 1 ? "1 empleado activo asociado" : $"{empleadosActivos} empleados activos asociados";
                SetUiMessage("error", "Inactivación no permitida", $"No se puede inactivar el área \"{area.Nombre}\" porque tiene {texto}. Primero debe inactivar los empleados correspondientes.");
                return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnPage);
            }
        }
        else
        {
            var direccionActiva = await _context.Direcciones.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(x => x.DireccionId == area.DireccionId && x.Activo, cancellationToken);
            if (!direccionActiva)
            {
                SetUiMessage("error", "Restauración no permitida", "No se puede restaurar el área porque su dirección está inactiva.");
                return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnPage);
            }
        }

        try
        {
            _context.Entry(area).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(rowVersion);
            area.Activo = !area.Activo; area.FechaModificacion = DateTimeOffset.UtcNow; area.UsuarioModificacion = _currentUser.AuditUser;
            await _context.SaveChangesAsync(cancellationToken);
            SetUiMessage("success", area.Activo ? "Área restaurada" : "Área inactivada", area.Activo ? $"El área \"{area.Nombre}\" fue restaurada correctamente." : $"El área \"{area.Nombre}\" fue inactivada correctamente.");
        }
        catch (FormatException) { SetUiMessage("error", "Acción no completada", "La versión del registro no es válida. Actualice la pantalla e intente nuevamente."); }
        catch (DbUpdateConcurrencyException) { SetUiMessage("error", "Acción no completada", "El área fue modificada por otro usuario. Actualice la pantalla e intente nuevamente."); }
        return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnPage);
    }

    private async Task ValidarDireccionAsync(AreaFormViewModel model, CancellationToken cancellationToken)
    {
        if (model.DireccionId <= 0) { ModelState.AddModelError(nameof(model.DireccionId), "Debe seleccionar una dirección."); return; }
        var existe = await _context.Direcciones.IgnoreQueryFilters().AsNoTracking().AnyAsync(x => x.DireccionId == model.DireccionId && x.Activo, cancellationToken);
        if (!existe) ModelState.AddModelError(nameof(model.DireccionId), "La dirección seleccionada no existe o se encuentra inactiva.");
    }
    private async Task<bool> CodigoExisteAsync(int direccionId, string codigo, int? excluirAreaId, CancellationToken cancellationToken)
    {
        codigo = codigo.Trim().ToUpperInvariant();
        var query = _context.Areas.IgnoreQueryFilters().AsNoTracking().Where(x => x.DireccionId == direccionId && x.Codigo.ToUpper() == codigo);
        if (excluirAreaId.HasValue) query = query.Where(x => x.AreaId != excluirAreaId.Value);
        return await query.AnyAsync(cancellationToken);
    }
    private async Task<bool> NombreExisteAsync(int direccionId, string nombre, int? excluirAreaId, CancellationToken cancellationToken)
    {
        nombre = nombre.Trim().ToUpperInvariant();
        var query = _context.Areas.IgnoreQueryFilters().AsNoTracking().Where(x => x.DireccionId == direccionId && x.Nombre.ToUpper() == nombre);
        if (excluirAreaId.HasValue) query = query.Where(x => x.AreaId != excluirAreaId.Value);
        return await query.AnyAsync(cancellationToken);
    }
    private async Task CargarDireccionesAsync(AreaFormViewModel model, int? direccionActualId, CancellationToken cancellationToken)
    {
        model.Direcciones = await _context.Direcciones.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Activo || (direccionActualId.HasValue && x.DireccionId == direccionActualId.Value))
            .OrderBy(x => x.Nombre)
            .Select(x => new AreaDireccionOptionViewModel { DireccionId = x.DireccionId, Codigo = x.Codigo, Nombre = x.Nombre, Activo = x.Activo })
            .ToListAsync(cancellationToken);
    }
    private static void Normalize(AreaFormViewModel model)
    {
        model.Codigo = model.Codigo.Trim().ToUpperInvariant(); model.Nombre = model.Nombre.Trim();
        model.Descripcion = string.IsNullOrWhiteSpace(model.Descripcion) ? null : model.Descripcion.Trim();
    }
    private IActionResult RedirectToIndex(string? estado, string? q, int? direccionId, int page)
        => RedirectToAction(nameof(Index), new { estado, q, direccionId, page = Math.Max(page, 1) });
    private void SetUiMessage(string type, string title, string message)
    {
        TempData["UiMessage.Type"] = type; TempData["UiMessage.Title"] = title; TempData["UiMessage.Text"] = message;
    }
}
