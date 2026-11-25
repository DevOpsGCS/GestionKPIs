using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.ViewModels.ConsolidacionAreas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ConsolidacionAreasController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public ConsolidacionAreasController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string? estado,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var evaluaciones = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x => x.EmpleadoId.HasValue)
            .ToListAsync(cancellationToken);

        evaluaciones = await FiltrarEvaluacionesVisiblesAsync(evaluaciones, cancellationToken);

        var empleadoIds = evaluaciones
            .Select(x => x.EmpleadoId!.Value)
            .Distinct()
            .ToArray();

        var empleados = await _context.Empleados
            .AsNoTracking()
            .Where(x => empleadoIds.Contains(x.EmpleadoId) && x.AreaId.HasValue)
            .ToDictionaryAsync(x => x.EmpleadoId, cancellationToken);

        var referencias = evaluaciones
            .Where(x => x.EmpleadoId.HasValue && empleados.ContainsKey(x.EmpleadoId.Value))
            .GroupBy(x => new { EmpleadoId = x.EmpleadoId!.Value, x.PeriodoId })
            .Select(g => g.Min(x => x.EvaluacionKpiId))
            .ToArray();

        // La consolidación continúa siendo 100% automática por empleado.
        // La vista por área solo agrupa y administra estados de forma masiva.
        var consolidador = new ConsolidacionResultadosController(_context, _currentUser, _userScope);

        foreach (var referencia in referencias)
        {
            await consolidador.ConsolidarAutomaticamenteAsync(
                referencia,
                cancellationToken);
        }

        // IMPORTANTE:
        // No redirigir el Index después del cálculo automático.
        // La consolidación automática puede actualizar registros en cada carga;
        // redirigir nuevamente a Index provoca un ciclo infinito y termina en
        // ERR_TOO_MANY_REDIRECTS. Los cambios guardados pueden consultarse
        // inmediatamente en esta misma petición.

        var areaIds = empleados.Values
            .Select(x => x.AreaId!.Value)
            .Distinct()
            .ToArray();

        var areas = await _context.Areas
            .AsNoTracking()
            .Where(x => areaIds.Contains(x.AreaId))
            .ToDictionaryAsync(x => x.AreaId, cancellationToken);

        var periodoIds = evaluaciones
            .Select(x => x.PeriodoId)
            .Distinct()
            .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x => periodoIds.Contains(x.PeriodoId))
            .ToDictionaryAsync(x => x.PeriodoId, cancellationToken);

        var consolidadas = await _context.EvaluacionesConsolidadas
            .AsNoTracking()
            .Where(x => x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value) &&
                        periodoIds.Contains(x.PeriodoId))
            .ToListAsync(cancellationToken);

        var filas = evaluaciones
            .Where(x => x.EmpleadoId.HasValue &&
                        empleados.ContainsKey(x.EmpleadoId.Value) &&
                        empleados[x.EmpleadoId.Value].AreaId.HasValue &&
                        areas.ContainsKey(empleados[x.EmpleadoId.Value].AreaId!.Value) &&
                        periodos.ContainsKey(x.PeriodoId))
            .Select(x =>
            {
                var empleado = empleados[x.EmpleadoId!.Value];
                var area = areas[empleado.AreaId!.Value];
                var periodo = periodos[x.PeriodoId];

                return new
                {
                    x.PeriodoId,
                    EmpleadoId = x.EmpleadoId.Value,
                    AreaId = empleado.AreaId.Value,
                    AreaCodigo = area.Codigo,
                    AreaNombre = area.Nombre,
                    PeriodoNombre = periodo.Nombre,
                    PeriodoCerrado = periodo.Estado == EstadoPeriodo.Cerrado,
                    x.Estado
                };
            })
            .ToList();

        var items = filas
            .GroupBy(x => new
            {
                x.AreaId,
                x.AreaCodigo,
                x.AreaNombre,
                x.PeriodoId,
                x.PeriodoNombre,
                x.PeriodoCerrado
            })
            .Select(g =>
            {
                var idsEmpleados = g.Select(x => x.EmpleadoId).Distinct().ToArray();
                var consolidadasArea = consolidadas
                    .Where(x => x.PeriodoId == g.Key.PeriodoId &&
                                x.EmpleadoId.HasValue &&
                                idsEmpleados.Contains(x.EmpleadoId.Value))
                    .ToList();

                var calculados = consolidadasArea.Count(x =>
                    x.Estado == EstadoEvaluacionConsolidada.Calculada ||
                    x.Estado == EstadoEvaluacionConsolidada.Cerrada);

                var totalKpis = g.Count();
                var aprobados = g.Count(x => x.Estado == EstadoEvaluacion.Aprobado);

                var estadoArea = g.Key.PeriodoCerrado
                    ? "Cerrada"
                    : idsEmpleados.Length > 0 &&
                      calculados == idsEmpleados.Length &&
                      aprobados == totalKpis
                        ? "Calculada"
                        : "Pendiente";

                return new ConsolidacionAreaItemViewModel
                {
                    AreaId = g.Key.AreaId,
                    AreaCodigo = g.Key.AreaCodigo,
                    AreaNombre = g.Key.AreaNombre,
                    PeriodoId = g.Key.PeriodoId,
                    PeriodoNombre = g.Key.PeriodoNombre,
                    TotalEmpleados = idsEmpleados.Length,
                    EmpleadosCalculados = calculados,
                    TotalKpis = totalKpis,
                    KpisAprobados = aprobados,
                    Estado = estadoArea,
                    PeriodoCerrado = g.Key.PeriodoCerrado
                };
            })
            .ToList();

        var totalPendientes = items.Count(x => x.Estado == "Pendiente");
        var totalCalculados = items.Count(x => x.Estado == "Calculada");
        var totalCerrados = items.Count(x => x.PeriodoCerrado);

        var estadoFiltro = NormalizarEstadoFiltro(estado);
        if (estadoFiltro != "Todos")
        {
            items = items
                .Where(x => string.Equals(x.Estado, estadoFiltro, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            items = items
                .Where(x => Contiene(x.AreaCodigo, q) ||
                            Contiene(x.AreaNombre, q) ||
                            Contiene(x.PeriodoNombre, q))
                .ToList();
        }

        items = items
            .OrderBy(x => x.AreaCodigo)
            .ThenBy(x => x.PeriodoNombre)
            .ToList();

        var totalRegistros = items.Count;
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(totalRegistros / (double)PageSize));
        page = Math.Min(page, totalPaginas);

        var pagina = items
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return View(new ConsolidacionAreasIndexViewModel
        {
            Busqueda = q,
            EstadoFiltro = estadoFiltro,
            Items = pagina,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = totalRegistros,
            TotalPendientes = totalPendientes,
            TotalCalculados = totalCalculados,
            TotalCerrados = totalCerrados
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Details(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken))
            return Forbid();

        var model = await BuildDetailAsync(areaId, periodoId, cancellationToken);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Enviar)]
    public async Task<IActionResult> EnviarARevision(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken))
            return Forbid();

        if (await PeriodoCerradoAsync(periodoId, cancellationToken))
        {
            SetMessage("warning", "Período cerrado", "No es posible enviar el área a revisión mientras el período esté cerrado.");
            return RedirectToAction(nameof(Index));
        }

        var empleadoIds = await EmpleadosAreaAsync(areaId, cancellationToken);

        var evaluables = new List<int>();
        foreach (var empleadoId in empleadoIds)
        {
            if (await _userScope.CanEvaluateEmployeeAsync(empleadoId, periodoId, cancellationToken))
                evaluables.Add(empleadoId);
        }
        empleadoIds = evaluables.ToArray();
        if (empleadoIds.Length == 0)
        {
            SetMessage("warning", "Sin empleados", "El área no tiene empleados asociados.");
            return RedirectToAction(nameof(Index));
        }

        var consolidadas = await _context.EvaluacionesConsolidadas
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        if (consolidadas.Any(x => x.Estado == EstadoEvaluacionConsolidada.Cerrada))
        {
            SetMessage("warning", "Evaluación cerrada", "El área contiene al menos una consolidación cerrada. No se realizaron cambios.");
            return RedirectToAction(nameof(Index));
        }

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        var aprobadas = evaluaciones.Where(x => x.Estado == EstadoEvaluacion.Aprobado).ToList();
        if (aprobadas.Count == 0)
        {
            SetMessage("warning", "Sin KPI aprobados", "No se encontraron KPI aprobados en el área para enviar nuevamente a revisión.");
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var evaluacion in aprobadas)
            {
                evaluacion.Estado = EstadoEvaluacion.EnRevision;
                evaluacion.AprobadoPorUsuarioId = null;
                evaluacion.FechaAprobacion = null;
                evaluacion.FechaModificacion = DateTimeOffset.UtcNow;
            }

            await EliminarConsolidadasAsync(consolidadas, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        SetMessage("success", "Área enviada a revisión",
            $"Se revirtieron {aprobadas.Count} KPI aprobados. Los resultados capturados se conservaron para todos los empleados del área.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Reabrir)]
    public async Task<IActionResult> EnviarABorrador(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken))
            return Forbid();

        if (await PeriodoCerradoAsync(periodoId, cancellationToken))
        {
            SetMessage("warning", "Período cerrado", "No es posible enviar el área a borrador mientras el período esté cerrado.");
            return RedirectToAction(nameof(Index));
        }

        var empleadoIds = await EmpleadosAreaAsync(areaId, cancellationToken);

        var evaluables = new List<int>();
        foreach (var empleadoId in empleadoIds)
        {
            if (await _userScope.CanEvaluateEmployeeAsync(empleadoId, periodoId, cancellationToken))
                evaluables.Add(empleadoId);
        }
        empleadoIds = evaluables.ToArray();
        if (empleadoIds.Length == 0)
        {
            SetMessage("warning", "Sin empleados", "El área no tiene empleados asociados.");
            return RedirectToAction(nameof(Index));
        }

        var consolidadas = await _context.EvaluacionesConsolidadas
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        if (consolidadas.Any(x => x.Estado == EstadoEvaluacionConsolidada.Cerrada))
        {
            SetMessage("warning", "Evaluación cerrada", "El área contiene al menos una consolidación cerrada. No se realizaron cambios.");
            return RedirectToAction(nameof(Index));
        }

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        if (evaluaciones.Count == 0)
        {
            SetMessage("warning", "Sin resultados", "No se encontraron resultados del área para enviar a borrador.");
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            foreach (var evaluacion in evaluaciones)
            {
                evaluacion.Estado = EstadoEvaluacion.Borrador;
                evaluacion.EnviadoPorUsuarioId = null;
                evaluacion.AprobadoPorUsuarioId = null;
                evaluacion.FechaEnvio = null;
                evaluacion.FechaAprobacion = null;
                evaluacion.FechaModificacion = DateTimeOffset.UtcNow;
            }

            await EliminarConsolidadasAsync(consolidadas, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        SetMessage("success", "Área enviada a borrador",
            $"Se actualizaron {evaluaciones.Count} KPI. Los empleados del área podrán editar sus resultados y enviarlos nuevamente a revisión.");

        return RedirectToAction(nameof(Index));
    }

    private async Task<ConsolidacionAreaDetalleViewModel?> BuildDetailAsync(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var area = await _context.Areas.AsNoTracking()
            .FirstOrDefaultAsync(x => x.AreaId == areaId, cancellationToken);
        var periodo = await _context.Periodos.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (area is null || periodo is null)
            return null;

        var empleados = await _context.Empleados.AsNoTracking()
            .Where(x => x.AreaId == areaId)
            .OrderBy(x => x.Codigo)
            .ToListAsync(cancellationToken);

        var empleadoIds = empleados.Select(x => x.EmpleadoId).ToArray();
        var evaluaciones = await _context.EvaluacionesKPIs.AsNoTracking()
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        var referencias = evaluaciones
            .GroupBy(x => x.EmpleadoId!.Value)
            .Select(g => g.Min(x => x.EvaluacionKpiId))
            .ToArray();

        var consolidador = new ConsolidacionResultadosController(_context, _currentUser, _userScope);
        foreach (var referencia in referencias)
            await consolidador.ConsolidarAutomaticamenteAsync(referencia, cancellationToken);

        var perfilComponenteIds = evaluaciones.Select(x => x.PerfilComponenteId).Distinct().ToArray();
        var perfilComponentes = await _context.PerfilesComponentes.AsNoTracking()
            .Where(x => perfilComponenteIds.Contains(x.PerfilComponenteId))
            .ToDictionaryAsync(x => x.PerfilComponenteId, cancellationToken);
        var perfilIds = perfilComponentes.Values.Select(x => x.PerfilEvaluacionId).Distinct().ToArray();
        var perfiles = await _context.PerfilesEvaluacion.AsNoTracking()
            .Where(x => perfilIds.Contains(x.PerfilEvaluacionId))
            .ToDictionaryAsync(x => x.PerfilEvaluacionId, cancellationToken);
        var consolidadas = await _context.EvaluacionesConsolidadas.AsNoTracking()
            .Where(x => x.PeriodoId == periodoId &&
                        x.EmpleadoId.HasValue &&
                        empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        var items = new List<ConsolidacionAreaEmpleadoViewModel>();
        foreach (var empleado in empleados)
        {
            var evalEmpleado = evaluaciones.Where(x => x.EmpleadoId == empleado.EmpleadoId).ToList();
            if (evalEmpleado.Count == 0)
                continue;

            var referencia = evalEmpleado.OrderBy(x => x.EvaluacionKpiId).First();
            var perfilId = perfilComponentes.TryGetValue(referencia.PerfilComponenteId, out var pc)
                ? pc.PerfilEvaluacionId
                : 0;
            perfiles.TryGetValue(perfilId, out var perfil);
            var consolidada = consolidadas.FirstOrDefault(x =>
                x.EmpleadoId == empleado.EmpleadoId && x.PerfilEvaluacionId == perfilId);

            items.Add(new ConsolidacionAreaEmpleadoViewModel
            {
                EvaluacionKpiId = referencia.EvaluacionKpiId,
                EmpleadoId = empleado.EmpleadoId,
                EmpleadoCodigo = empleado.Codigo,
                EmpleadoNombre = empleado.NombreCompleto,
                PerfilCodigo = perfil?.Codigo ?? "-",
                PerfilNombre = perfil?.Nombre ?? "-",
                TotalKpis = evalEmpleado.Count,
                KpisAprobados = evalEmpleado.Count(x => x.Estado == EstadoEvaluacion.Aprobado),
                Estado = consolidada?.Estado.ToString() ?? "Pendiente",
                NotaFinal = consolidada?.NotaFinal
            });
        }

        return new ConsolidacionAreaDetalleViewModel
        {
            AreaId = area.AreaId,
            AreaCodigo = area.Codigo,
            AreaNombre = area.Nombre,
            PeriodoId = periodo.PeriodoId,
            PeriodoNombre = periodo.Nombre,
            PeriodoCerrado = periodo.Estado == EstadoPeriodo.Cerrado,
            Empleados = items,
            TotalEmpleados = items.Count,
            EmpleadosCalculados = items.Count(x => x.Estado is "Calculada" or "Cerrada"),
            TotalKpis = items.Sum(x => x.TotalKpis),
            KpisAprobados = items.Sum(x => x.KpisAprobados)
        };
    }

    private async Task<int[]> EmpleadosAreaAsync(int areaId, CancellationToken cancellationToken) =>
        await _context.Empleados.AsNoTracking()
            .Where(x => x.AreaId == areaId)
            .Select(x => x.EmpleadoId)
            .ToArrayAsync(cancellationToken);

    private async Task<bool> PeriodoCerradoAsync(int periodoId, CancellationToken cancellationToken) =>
        await _context.Periodos.AsNoTracking()
            .AnyAsync(x => x.PeriodoId == periodoId && x.Estado == EstadoPeriodo.Cerrado, cancellationToken);

    private async Task EliminarConsolidadasAsync(
        IReadOnlyCollection<GestionKPIs.Web.Models.Evaluacion.EvaluacionConsolidada> consolidadas,
        CancellationToken cancellationToken)
    {
        if (consolidadas.Count == 0)
            return;

        var ids = consolidadas.Select(x => x.EvaluacionConsolidadaId).ToArray();
        var detalles = await _context.EvaluacionesConsolidadasComponentes
            .Where(x => ids.Contains(x.EvaluacionConsolidadaId))
            .ToListAsync(cancellationToken);

        if (detalles.Count > 0)
            _context.EvaluacionesConsolidadasComponentes.RemoveRange(detalles);

        _context.EvaluacionesConsolidadas.RemoveRange(consolidadas);
    }

    private static string NormalizarEstadoFiltro(string? estado) =>
        (estado ?? "Todos").Trim().ToLowerInvariant() switch
        {
            "pendiente" => "Pendiente",
            "calculada" => "Calculada",
            "cerrada" => "Cerrada",
            _ => "Todos"
        };

    private static bool Contiene(string? value, string term) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Contains(term, StringComparison.OrdinalIgnoreCase);

    private void SetMessage(string type, string title, string text)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = text;
    }
    private async Task<List<GestionKPIs.Web.Models.Operacion.EvaluacionKpi>> FiltrarEvaluacionesVisiblesAsync(
        List<GestionKPIs.Web.Models.Operacion.EvaluacionKpi> evaluaciones,
        CancellationToken cancellationToken)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.IsAuthenticated)
            return new();

        if (scope.AlcanceGlobal)
            return evaluaciones;

        if (!scope.AreaId.HasValue)
            return new();

        var empleadoIds = evaluaciones
            .Where(x => x.EmpleadoId.HasValue)
            .Select(x => x.EmpleadoId!.Value)
            .Distinct()
            .ToArray();

        var permitidos = await _context.Empleados
            .AsNoTracking()
            .Where(x => empleadoIds.Contains(x.EmpleadoId) && x.AreaId == scope.AreaId.Value)
            .Select(x => x.EmpleadoId)
            .ToArrayAsync(cancellationToken);

        var set = permitidos.ToHashSet();
        return evaluaciones.Where(x => x.EmpleadoId.HasValue && set.Contains(x.EmpleadoId.Value)).ToList();
    }

}
