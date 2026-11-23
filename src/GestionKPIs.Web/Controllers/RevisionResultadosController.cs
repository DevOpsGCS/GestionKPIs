using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.ViewModels.RevisionResultados;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class RevisionResultadosController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public RevisionResultadosController(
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

        var todasEvaluaciones =
            await _context.EvaluacionesKPIs
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        todasEvaluaciones = await FiltrarEvaluacionesRevisablesAsync(todasEvaluaciones, cancellationToken);

        // Los indicadores superiores continúan mostrando cantidad de KPI,
        // mientras que la bandeja se presenta agrupada por sujeto.
        var totalEnRevision =
            todasEvaluaciones.Count(x =>
                EstadoEs(x.Estado.ToString(), "EnRevision"));

        var totalReenviados =
            todasEvaluaciones.Count(x =>
                EstadoEs(x.Estado.ToString(), "Reenviado"));

        var totalAprobados =
            todasEvaluaciones.Count(x =>
                EstadoEs(x.Estado.ToString(), "Aprobado"));

        var totalDevueltos =
            todasEvaluaciones.Count(x =>
                EstadoEs(x.Estado.ToString(), "DevueltoCorreccion")
                || EstadoEs(x.Estado.ToString(), "Devuelto"));

        var estadoFiltro = NormalizarEstadoFiltro(estado);

        var evaluaciones =
            todasEvaluaciones
                .Where(x =>
                    CoincideEstado(
                        x.Estado.ToString(),
                        estadoFiltro))
                .ToList();

        var perfilComponenteIds =
            evaluaciones
                .Select(x => x.PerfilComponenteId)
                .Distinct()
                .ToArray();

        var perfilComponentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    perfilComponenteIds.Contains(x.PerfilComponenteId))
                .ToDictionaryAsync(
                    x => x.PerfilComponenteId,
                    cancellationToken);

        var perfilIds =
            perfilComponentes.Values
                .Select(x => x.PerfilEvaluacionId)
                .Distinct()
                .ToArray();

        var perfiles =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    perfilIds.Contains(x.PerfilEvaluacionId))
                .ToDictionaryAsync(
                    x => x.PerfilEvaluacionId,
                    cancellationToken);

        var periodoIds =
            evaluaciones
                .Select(x => x.PeriodoId)
                .Distinct()
                .ToArray();

        var periodos =
            await _context.Periodos
                .AsNoTracking()
                .Where(x =>
                    periodoIds.Contains(x.PeriodoId))
                .ToDictionaryAsync(
                    x => x.PeriodoId,
                    cancellationToken);

        var empleadoIds =
            evaluaciones
                .Where(x => x.EmpleadoId.HasValue)
                .Select(x => x.EmpleadoId!.Value)
                .Distinct()
                .ToArray();

        var empleados =
            await _context.Empleados
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId))
                .ToDictionaryAsync(
                    x => x.EmpleadoId,
                    cancellationToken);

        var areaIds =
            evaluaciones
                .Where(x => x.AreaId.HasValue)
                .Select(x => x.AreaId!.Value)
                .Distinct()
                .ToArray();

        var areas =
            await _context.Areas
                .AsNoTracking()
                .Where(x =>
                    areaIds.Contains(x.AreaId))
                .ToDictionaryAsync(
                    x => x.AreaId,
                    cancellationToken);

        // Primero se construye una fila auxiliar por KPI para poder resolver
        // perfil/sujeto/período; luego se consolida a una sola fila por sujeto.
        var filas = new List<(
            int EvaluacionKpiId,
            int PerfilEvaluacionId,
            string PerfilCodigo,
            string PerfilNombre,
            string SujetoCodigo,
            string SujetoNombre,
            string PeriodoNombre,
            string Estado)>();

        foreach (var evaluacion in evaluaciones)
        {
            if (!perfilComponentes.TryGetValue(
                    evaluacion.PerfilComponenteId,
                    out var perfilComponente))
            {
                continue;
            }

            perfiles.TryGetValue(
                perfilComponente.PerfilEvaluacionId,
                out var perfil);

            periodos.TryGetValue(
                evaluacion.PeriodoId,
                out var periodo);

            string sujetoCodigo;
            string sujetoNombre;

            if (evaluacion.EmpleadoId.HasValue
                && empleados.TryGetValue(
                    evaluacion.EmpleadoId.Value,
                    out var empleado))
            {
                sujetoCodigo = empleado.Codigo;
                sujetoNombre = empleado.NombreCompleto;
            }
            else if (evaluacion.AreaId.HasValue
                && areas.TryGetValue(
                    evaluacion.AreaId.Value,
                    out var area))
            {
                sujetoCodigo = area.Codigo;
                sujetoNombre = area.Nombre;
            }
            else
            {
                sujetoCodigo = "-";
                sujetoNombre = "-";
            }

            filas.Add((
                evaluacion.EvaluacionKpiId,
                perfilComponente.PerfilEvaluacionId,
                perfil?.Codigo ?? "-",
                perfil?.Nombre ?? "-",
                sujetoCodigo,
                sujetoNombre,
                periodo?.Nombre ?? "-",
                evaluacion.Estado.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();

            filas = filas
                .Where(x =>
                    Contiene(x.PerfilCodigo, term)
                    || Contiene(x.PerfilNombre, term)
                    || Contiene(x.SujetoCodigo, term)
                    || Contiene(x.SujetoNombre, term)
                    || Contiene(x.PeriodoNombre, term))
                .ToList();
        }

        var items =
            filas
                .GroupBy(x => new
                {
                    x.PerfilEvaluacionId,
                    x.PerfilCodigo,
                    x.PerfilNombre,
                    x.SujetoCodigo,
                    x.SujetoNombre,
                    x.PeriodoNombre
                })
                .Select(g =>
                    new RevisionResultadoItemViewModel
                    {
                        EvaluacionKpiId =
                            g.Min(x => x.EvaluacionKpiId),

                        PerfilCodigo = g.Key.PerfilCodigo,
                        PerfilNombre = g.Key.PerfilNombre,
                        SujetoCodigo = g.Key.SujetoCodigo,
                        SujetoNombre = g.Key.SujetoNombre,
                        PeriodoNombre = g.Key.PeriodoNombre,
                        TotalKpis = g.Count(),
                        KpisPendientes = g.Count(x =>
                            EsPendienteRevision(x.Estado))
                    })
                .OrderBy(x => x.PerfilCodigo)
                .ThenBy(x => x.SujetoCodigo)
                .ThenBy(x => x.PeriodoNombre)
                .ToList();

        var total = items.Count;

        var totalPaginas =
            total == 0
                ? 0
                : (int)Math.Ceiling(total / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var pageItems =
            items
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToList();

        return View(
            new RevisionResultadosIndexViewModel
            {
                Busqueda = q ?? string.Empty,
                EstadoFiltro = estadoFiltro,
                Items = pageItems,
                PaginaActual = page,
                TamanoPagina = PageSize,
                TotalPaginas = totalPaginas,
                TotalRegistros = total,
                TotalEnRevision = totalEnRevision,
                TotalReenviados = totalReenviados,
                TotalAprobados = totalAprobados,
                TotalDevueltos = totalDevueltos
            });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Areas(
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

        evaluaciones = await FiltrarEvaluacionesRevisablesAsync(evaluaciones, cancellationToken);

        var empleadoIds = evaluaciones
            .Where(x => x.EmpleadoId.HasValue)
            .Select(x => x.EmpleadoId!.Value)
            .Distinct()
            .ToArray();

        var empleados = await _context.Empleados
            .AsNoTracking()
            .Where(x => empleadoIds.Contains(x.EmpleadoId) && x.AreaId.HasValue)
            .ToDictionaryAsync(x => x.EmpleadoId, cancellationToken);

        var areaIds = empleados.Values
            .Where(x => x.AreaId.HasValue)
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

        var filas = evaluaciones
            .Where(x => x.EmpleadoId.HasValue && empleados.ContainsKey(x.EmpleadoId.Value))
            .Select(x =>
            {
                var empleado = empleados[x.EmpleadoId!.Value];
                var areaId = empleado.AreaId!.Value;
                areas.TryGetValue(areaId, out var area);
                periodos.TryGetValue(x.PeriodoId, out var periodo);

                return new
                {
                    AreaId = areaId,
                    AreaCodigo = area?.Codigo ?? "-",
                    AreaNombre = area?.Nombre ?? "-",
                    x.PeriodoId,
                    PeriodoNombre = periodo?.Nombre ?? "-",
                    EmpleadoId = empleado.EmpleadoId,
                    Estado = x.Estado.ToString()
                };
            })
            .ToList();

        var todosItems = filas
            .GroupBy(x => new
            {
                x.AreaId,
                x.AreaCodigo,
                x.AreaNombre,
                x.PeriodoId,
                x.PeriodoNombre
            })
            .Select(g => new RevisionAreaItemViewModel
            {
                AreaId = g.Key.AreaId,
                AreaCodigo = g.Key.AreaCodigo,
                AreaNombre = g.Key.AreaNombre,
                PeriodoId = g.Key.PeriodoId,
                PeriodoNombre = g.Key.PeriodoNombre,
                TotalEmpleados = g.Select(x => x.EmpleadoId).Distinct().Count(),
                TotalKpis = g.Count(),
                KpisPendientes = g.Count(x => EsPendienteRevision(x.Estado)),
                KpisAprobados = g.Count(x => EstadoEs(x.Estado, "Aprobado")),
                KpisDevueltos = g.Count(x =>
                    EstadoEs(x.Estado, "DevueltoCorreccion") ||
                    EstadoEs(x.Estado, "Devuelto"))
            })
            .OrderBy(x => x.AreaCodigo)
            .ThenBy(x => x.PeriodoNombre)
            .ToList();

        var estadoFiltro = (estado ?? "Pendientes").Trim();
        var items = todosItems.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            items = items.Where(x =>
                Contiene(x.AreaCodigo, term) ||
                Contiene(x.AreaNombre, term) ||
                Contiene(x.PeriodoNombre, term));
        }

        items = estadoFiltro.ToLowerInvariant() switch
        {
            "devueltos" => items.Where(x => x.TieneDevueltos),
            "aprobados" => items.Where(x => x.EstaCompleta),
            "todos" => items,
            _ => items.Where(x => x.TienePendientes)
        };

        var lista = items.ToList();
        var total = lista.Count;
        var totalPaginas = total == 0 ? 0 : (int)Math.Ceiling(total / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var pageItems = lista
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return View(new RevisionAreasIndexViewModel
        {
            Busqueda = q ?? string.Empty,
            EstadoFiltro = estadoFiltro,
            Items = pageItems,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = total,
            TotalAreasPendientes = todosItems.Count(x => x.TienePendientes),
            TotalEmpleados = todosItems.Sum(x => x.TotalEmpleados),
            TotalKpisPendientes = todosItems.Sum(x => x.KpisPendientes),
            TotalKpisDevueltos = todosItems.Sum(x => x.KpisDevueltos)
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> AreaDetails(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken))
            return Forbid();

        var model = await ConstruirDetalleAreaAsync(areaId, periodoId, cancellationToken);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Aprobar)]
    public async Task<IActionResult> AprobarArea(
        RevisionAprobacionAreaViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(model.AreaId, cancellationToken))
            return Forbid();

        var area = await _context.Areas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AreaId == model.AreaId, cancellationToken);

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == model.PeriodoId, cancellationToken);

        if (area is null || periodo is null)
            return NotFound();

        if (await PeriodoEstaCerradoAsync(model.PeriodoId, cancellationToken))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "No es posible aprobar el área mientras el período esté cerrado.");

            return RedirectToAction(nameof(AreaDetails), new
            {
                areaId = model.AreaId,
                periodoId = model.PeriodoId
            });
        }

        var empleadoIds = await _context.Empleados
            .AsNoTracking()
            .Where(x => x.AreaId == model.AreaId)
            .Select(x => x.EmpleadoId)
            .ToArrayAsync(cancellationToken);

        var empleadosEvaluables = new List<int>();
        foreach (var empleadoId in empleadoIds)
        {
            if (await _userScope.CanEvaluateEmployeeAsync(empleadoId, model.PeriodoId, cancellationToken))
                empleadosEvaluables.Add(empleadoId);
        }
        empleadoIds = empleadosEvaluables.ToArray();

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x =>
                x.PeriodoId == model.PeriodoId &&
                x.EmpleadoId.HasValue &&
                empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        var pendientes = evaluaciones
            .Where(x => EsPendienteRevision(x.Estado.ToString()))
            .ToList();

        if (pendientes.Count == 0)
        {
            SetUiMessage(
                "warning",
                "Sin KPI pendientes",
                "El área no tiene KPI en revisión o reenviados para aprobar.");

            return RedirectToAction(nameof(AreaDetails), new
            {
                areaId = model.AreaId,
                periodoId = model.PeriodoId
            });
        }

        var usuarioId = await ObtenerUsuarioActualIdAsync(cancellationToken);
        var fecha = DateTimeOffset.UtcNow;
        var empleadosAfectados = new HashSet<int>();

        foreach (var evaluacion in pendientes)
        {
            var anterior = evaluacion.Estado.ToString();

            SetEnumProperty(evaluacion, "Estado", "Aprobado");
            evaluacion.AprobadoPorUsuarioId = usuarioId;
            SetDatePropertyIfExists(evaluacion, "FechaAprobacion", fecha);
            SetAuditModification(evaluacion);

            await RegistrarRevisionAsync(
                evaluacion.EvaluacionKpiId,
                anterior,
                "Aprobado",
                usuarioId,
                $"Aprobación masiva del área {area.Codigo} - {area.Nombre}.",
                accion: "Aprobar",
                cancellationToken);

            if (evaluacion.EmpleadoId.HasValue)
                empleadosAfectados.Add(evaluacion.EmpleadoId.Value);
        }

        await _context.SaveChangesAsync(cancellationToken);

        // La aprobación es masiva por área, pero la consolidación se mantiene
        // individual por empleado y conserva los pesos de su perfil.
        var consolidacionController = new ConsolidacionResultadosController(
            _context,
            _currentUser,
            _userScope);

        var consolidados = 0;
        foreach (var empleadoId in empleadosAfectados)
        {
            var referenciaId = evaluaciones
                .Where(x => x.EmpleadoId == empleadoId)
                .Select(x => x.EvaluacionKpiId)
                .FirstOrDefault();

            if (referenciaId <= 0)
                continue;

            if (await consolidacionController.ConsolidarAutomaticamenteAsync(
                    referenciaId,
                    cancellationToken))
            {
                consolidados++;
            }
        }

        SetUiMessage(
            "success",
            "Área aprobada",
            $"Se aprobaron {pendientes.Count} KPI de {empleadosAfectados.Count} empleado(s). " +
            $"Se consolidaron automáticamente {consolidados} empleado(s) que quedaron completamente aprobados.");

        return RedirectToAction(nameof(AreaDetails), new
        {
            areaId = model.AreaId,
            periodoId = model.PeriodoId
        });
    }

    private async Task<RevisionAreaDetalleViewModel?> ConstruirDetalleAreaAsync(
        int areaId,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var area = await _context.Areas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AreaId == areaId, cancellationToken);

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (area is null || periodo is null)
            return null;

        var empleados = await _context.Empleados
            .AsNoTracking()
            .Where(x => x.AreaId == areaId)
            .ToListAsync(cancellationToken);

        var empleadoIds = empleados.Select(x => x.EmpleadoId).ToArray();

        var evaluaciones = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x =>
                x.PeriodoId == periodoId &&
                x.EmpleadoId.HasValue &&
                empleadoIds.Contains(x.EmpleadoId.Value))
            .ToListAsync(cancellationToken);

        var perfilComponenteIds = evaluaciones
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .ToArray();

        var perfilComponentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x => perfilComponenteIds.Contains(x.PerfilComponenteId))
            .ToDictionaryAsync(x => x.PerfilComponenteId, cancellationToken);

        var perfilIds = perfilComponentes.Values
            .Select(x => x.PerfilEvaluacionId)
            .Distinct()
            .ToArray();

        var perfiles = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .Where(x => perfilIds.Contains(x.PerfilEvaluacionId))
            .ToDictionaryAsync(x => x.PerfilEvaluacionId, cancellationToken);

        var empleadosVm = new List<RevisionAreaEmpleadoViewModel>();

        foreach (var empleado in empleados.OrderBy(x => x.Codigo))
        {
            var evaluacionesEmpleado = evaluaciones
                .Where(x => x.EmpleadoId == empleado.EmpleadoId)
                .ToList();

            if (evaluacionesEmpleado.Count == 0)
                continue;

            var perfilesEmpleado = evaluacionesEmpleado
                .Select(x =>
                {
                    if (!perfilComponentes.TryGetValue(x.PerfilComponenteId, out var pc))
                        return null;

                    return perfiles.TryGetValue(pc.PerfilEvaluacionId, out var perfil)
                        ? perfil
                        : null;
                })
                .Where(x => x is not null)
                .DistinctBy(x => x!.PerfilEvaluacionId)
                .ToList();

            var perfilCodigo = perfilesEmpleado.Count == 0
                ? "-"
                : string.Join(" / ", perfilesEmpleado.Select(x => x!.Codigo));

            var perfilNombre = perfilesEmpleado.Count == 0
                ? "-"
                : string.Join(" / ", perfilesEmpleado.Select(x => x!.Nombre));

            empleadosVm.Add(new RevisionAreaEmpleadoViewModel
            {
                EmpleadoId = empleado.EmpleadoId,
                EmpleadoCodigo = empleado.Codigo,
                EmpleadoNombre = empleado.NombreCompleto,
                PerfilCodigo = perfilCodigo,
                PerfilNombre = perfilNombre,
                ReferenciaEvaluacionKpiId = evaluacionesEmpleado.Min(x => x.EvaluacionKpiId),
                TotalKpis = evaluacionesEmpleado.Count,
                KpisPendientes = evaluacionesEmpleado.Count(x =>
                    EsPendienteRevision(x.Estado.ToString())),
                KpisAprobados = evaluacionesEmpleado.Count(x =>
                    EstadoEs(x.Estado.ToString(), "Aprobado")),
                KpisDevueltos = evaluacionesEmpleado.Count(x =>
                    EstadoEs(x.Estado.ToString(), "DevueltoCorreccion") ||
                    EstadoEs(x.Estado.ToString(), "Devuelto")),
                KpisOtros = evaluacionesEmpleado.Count(x =>
                    !EsPendienteRevision(x.Estado.ToString()) &&
                    !EstadoEs(x.Estado.ToString(), "Aprobado") &&
                    !EstadoEs(x.Estado.ToString(), "DevueltoCorreccion") &&
                    !EstadoEs(x.Estado.ToString(), "Devuelto"))
            });
        }

        return new RevisionAreaDetalleViewModel
        {
            AreaId = area.AreaId,
            AreaCodigo = area.Codigo,
            AreaNombre = area.Nombre,
            PeriodoId = periodo.PeriodoId,
            PeriodoNombre = periodo.Nombre,
            Periodicidad = periodo.Periodicidad.ToString(),
            PeriodoCerrado = await PeriodoEstaCerradoAsync(periodo.PeriodoId, cancellationToken),
            Empleados = empleadosVm
        };
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeRevisarEvaluacionAsync(id, cancellationToken))
            return Forbid();

        var model =
            await ConstruirDetalleAsync(
                id,
                cancellationToken);

        if (model is null)
            return NotFound();

        ViewData["PeriodoCerrado"] =
            await EvaluacionPerteneceAPeriodoCerradoAsync(
                id,
                cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Aprobar)]
    public async Task<IActionResult> Aprobar(
        RevisionDecisionViewModel model,
        CancellationToken cancellationToken = default)
    {
        var evaluacion =
            await _context.EvaluacionesKPIs
                .FirstOrDefaultAsync(
                    x =>
                        x.EvaluacionKpiId ==
                        model.EvaluacionKpiId,
                    cancellationToken);

        if (evaluacion is null)
            return NotFound();

        if (!await PuedeRevisarEvaluacionAsync(evaluacion.EvaluacionKpiId, cancellationToken))
            return Forbid();

        if (await PeriodoEstaCerradoAsync(
                evaluacion.PeriodoId,
                cancellationToken))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "No es posible aprobar resultados mientras el período esté cerrado.");

            return RedirectToAction(
                nameof(Details),
                new { id = model.EvaluacionKpiId });
        }

        var anterior =
            evaluacion.Estado.ToString();

        if (!EsPendienteRevision(
                anterior))
        {
            SetUiMessage(
                "warning",
                "Resultado no disponible",
                "La evaluación ya no se encuentra pendiente de revisión.");

            return RedirectToAction(
                nameof(Details),
                new
                {
                    id =
                        model.EvaluacionKpiId
                });
        }

        var usuarioId =
            await ObtenerUsuarioActualIdAsync(
                cancellationToken);

        SetEnumProperty(
            evaluacion,
            "Estado",
            "Aprobado");

        evaluacion.AprobadoPorUsuarioId =
            usuarioId;

        SetDatePropertyIfExists(
            evaluacion,
            "FechaAprobacion",
            DateTimeOffset.UtcNow);

        SetAuditModification(
            evaluacion);

        await RegistrarRevisionAsync(
            evaluacion.EvaluacionKpiId,
            anterior,
            "Aprobado",
            usuarioId,
            model.Comentario,
            accion: "Aprobar",
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        // Si este fue el último KPI pendiente del sujeto, la nota final se
        // consolida inmediatamente. Si aún faltan KPI, la llamada no realiza
        // ningún cambio.
        var consolidacionController =
            new ConsolidacionResultadosController(
                _context,
                _currentUser,
                _userScope);

        await consolidacionController.ConsolidarAutomaticamenteAsync(
            model.EvaluacionKpiId,
            cancellationToken);

        SetUiMessage(
            "success",
            "Resultado aprobado",
            "La evaluación fue aprobada correctamente.");

        return RedirectToAction(
            nameof(Details),
            new
            {
                id =
                    model.EvaluacionKpiId
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Aprobar)]
    public async Task<IActionResult> AprobarSeleccion(
        RevisionAprobacionSeleccionViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeRevisarEvaluacionAsync(model.ReferenciaEvaluacionKpiId, cancellationToken))
            return Forbid();

        var detalle = await ConstruirDetalleAsync(
            model.ReferenciaEvaluacionKpiId,
            cancellationToken);

        if (detalle is null)
            return NotFound();

        if (await EvaluacionPerteneceAPeriodoCerradoAsync(
                model.ReferenciaEvaluacionKpiId,
                cancellationToken))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "No es posible aprobar resultados mientras el período esté cerrado.");

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReferenciaEvaluacionKpiId });
        }

        var permitidas = detalle.Kpis
            .Where(x => x.PuedeRevisar)
            .Select(x => x.EvaluacionKpiId)
            .ToHashSet();

        var seleccionadas = (model.EvaluacionKpiIds ?? new List<int>())
            .Distinct()
            .Where(permitidas.Contains)
            .ToArray();

        if (seleccionadas.Length == 0)
        {
            SetUiMessage(
                "warning",
                "Sin KPI seleccionados",
                "Seleccione por lo menos un KPI pendiente de revisión para aprobar.");

            return RedirectToAction(
                nameof(Details),
                new { id = model.ReferenciaEvaluacionKpiId });
        }

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x => seleccionadas.Contains(x.EvaluacionKpiId))
            .ToListAsync(cancellationToken);

        var usuarioId = await ObtenerUsuarioActualIdAsync(
            cancellationToken);

        var aprobadas = 0;

        foreach (var evaluacion in evaluaciones)
        {
            var anterior = evaluacion.Estado.ToString();

            if (!EsPendienteRevision(anterior))
                continue;

            SetEnumProperty(
                evaluacion,
                "Estado",
                "Aprobado");

            evaluacion.AprobadoPorUsuarioId = usuarioId;

            SetDatePropertyIfExists(
                evaluacion,
                "FechaAprobacion",
                DateTimeOffset.UtcNow);

            SetAuditModification(evaluacion);

            await RegistrarRevisionAsync(
                evaluacion.EvaluacionKpiId,
                anterior,
                "Aprobado",
                usuarioId,
                comentario: null,
                accion: "Aprobar",
                cancellationToken);

            aprobadas++;
        }

        await _context.SaveChangesAsync(cancellationToken);

        if (aprobadas > 0)
        {
            var consolidacionController =
                new ConsolidacionResultadosController(
                    _context,
                    _currentUser,
                    _userScope);

            await consolidacionController.ConsolidarAutomaticamenteAsync(
                model.ReferenciaEvaluacionKpiId,
                cancellationToken);
        }

        if (aprobadas == 0)
        {
            SetUiMessage(
                "warning",
                "Sin cambios",
                "Los KPI seleccionados ya no se encuentran pendientes de revisión.");
        }
        else
        {
            SetUiMessage(
                "success",
                "Selección aprobada",
                $"Se aprobaron {aprobadas} KPI correctamente.");
        }

        return RedirectToAction(
            nameof(Details),
            new { id = model.ReferenciaEvaluacionKpiId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Devolver)]
    public async Task<IActionResult> Devolver(
        RevisionDecisionViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeRevisarEvaluacionAsync(model.EvaluacionKpiId, cancellationToken))
            return Forbid();

        if (await EvaluacionPerteneceAPeriodoCerradoAsync(
                model.EvaluacionKpiId,
                cancellationToken))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "No es posible devolver resultados mientras el período esté cerrado.");

            return RedirectToAction(
                nameof(Details),
                new { id = model.EvaluacionKpiId });
        }

        if (string.IsNullOrWhiteSpace(
                model.Comentario))
        {
            ModelState.AddModelError(
                nameof(model.Comentario),
                "El comentario es obligatorio para devolver un resultado.");

            var detail =
                await ConstruirDetalleAsync(
                    model.EvaluacionKpiId,
                    cancellationToken);

            if (detail is null)
                return NotFound();

            return View(
                "Details",
                detail);
        }

        var evaluacion =
            await _context.EvaluacionesKPIs
                .FirstOrDefaultAsync(
                    x =>
                        x.EvaluacionKpiId ==
                        model.EvaluacionKpiId,
                    cancellationToken);

        if (evaluacion is null)
            return NotFound();

        var anterior =
            evaluacion.Estado.ToString();

        if (!EsPendienteRevision(
                anterior))
        {
            SetUiMessage(
                "warning",
                "Resultado no disponible",
                "La evaluación ya no se encuentra pendiente de revisión.");

            return RedirectToAction(
                nameof(Details),
                new
                {
                    id =
                        model.EvaluacionKpiId
                });
        }

        var usuarioId =
            await ObtenerUsuarioActualIdAsync(
                cancellationToken);

        SetEnumProperty(
            evaluacion,
            "Estado",
            "DevueltoCorreccion");

        evaluacion.AprobadoPorUsuarioId =
            null;

        SetNullableDatePropertyIfExists(
            evaluacion,
            "FechaAprobacion",
            null);

        SetAuditModification(
            evaluacion);

        await RegistrarRevisionAsync(
            evaluacion.EvaluacionKpiId,
            anterior,
            "DevueltoCorreccion",
            usuarioId,
            model.Comentario!.Trim(),
            accion: "Devolver",
            cancellationToken);

        await _context.SaveChangesAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Resultado devuelto",
            "La evaluación fue devuelta para corrección.");

        return RedirectToAction(
            nameof(Details),
            new
            {
                id =
                    model.EvaluacionKpiId
            });
    }

    private async Task<RevisionResultadoDetalleViewModel?>
        ConstruirDetalleAsync(
            int evaluacionKpiId,
            CancellationToken cancellationToken)
    {
        var referencia =
            await _context.EvaluacionesKPIs
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.EvaluacionKpiId == evaluacionKpiId,
                    cancellationToken);

        if (referencia is null)
            return null;

        var perfilComponenteReferencia =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.PerfilComponenteId == referencia.PerfilComponenteId,
                    cancellationToken);

        if (perfilComponenteReferencia is null)
            return null;

        var perfil =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.PerfilEvaluacionId ==
                         perfilComponenteReferencia.PerfilEvaluacionId,
                    cancellationToken);

        var periodo =
            await _context.Periodos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.PeriodoId == referencia.PeriodoId,
                    cancellationToken);

        string sujetoCodigo;
        string sujetoNombre;

        if (referencia.EmpleadoId.HasValue)
        {
            var empleado =
                await _context.Empleados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.EmpleadoId == referencia.EmpleadoId.Value,
                        cancellationToken);

            sujetoCodigo = empleado?.Codigo ?? "-";
            sujetoNombre = empleado?.NombreCompleto ?? "-";
        }
        else if (referencia.AreaId.HasValue)
        {
            var area =
                await _context.Areas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.AreaId == referencia.AreaId.Value,
                        cancellationToken);

            sujetoCodigo = area?.Codigo ?? "-";
            sujetoNombre = area?.Nombre ?? "-";
        }
        else
        {
            sujetoCodigo = "-";
            sujetoNombre = "-";
        }

        var perfilComponentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId ==
                    perfilComponenteReferencia.PerfilEvaluacionId)
                .ToListAsync(cancellationToken);

        var perfilComponenteIds =
            perfilComponentes
                .Select(x => x.PerfilComponenteId)
                .ToArray();

        var evaluaciones =
            await _context.EvaluacionesKPIs
                .AsNoTracking()
                .Where(x =>
                    x.PeriodoId == referencia.PeriodoId
                    && x.EmpleadoId == referencia.EmpleadoId
                    && x.AreaId == referencia.AreaId
                    && perfilComponenteIds.Contains(x.PerfilComponenteId))
                .ToListAsync(cancellationToken);

        var componenteIds =
            perfilComponentes
                .Select(x => x.ComponenteEvaluacionId)
                .Distinct()
                .ToArray();

        var componentes =
            await _context.ComponentesEvaluacion
                .AsNoTracking()
                .Where(x => componenteIds.Contains(x.ComponenteEvaluacionId))
                .ToDictionaryAsync(
                    x => x.ComponenteEvaluacionId,
                    x => x.Nombre,
                    cancellationToken);

        var perfilComponentePorId =
            perfilComponentes.ToDictionary(x => x.PerfilComponenteId);

        var kpiIds =
            evaluaciones
                .Select(x => x.KpiId)
                .Distinct()
                .ToArray();

        var kpis =
            await _context.KPIs
                .AsNoTracking()
                .Where(x => kpiIds.Contains(x.KpiId))
                .ToDictionaryAsync(
                    x => x.KpiId,
                    cancellationToken);

        var metaIds =
            evaluaciones
                .Select(x => x.KpiMetaId)
                .Distinct()
                .ToArray();

        var metas =
            await _context.KPIsMetas
                .AsNoTracking()
                .Where(x => metaIds.Contains(x.KpiMetaId))
                .ToDictionaryAsync(
                    x => x.KpiMetaId,
                    cancellationToken);

        var metodoIds =
            evaluaciones
                .Select(x => x.KpiMetodoId)
                .Distinct()
                .ToArray();

        var metodos =
            await _context.KPIsMetodos
                .AsNoTracking()
                .Where(x => metodoIds.Contains(x.KpiMetodoId))
                .ToDictionaryAsync(
                    x => x.KpiMetodoId,
                    cancellationToken);

        var evaluacionIds =
            evaluaciones
                .Select(x => x.EvaluacionKpiId)
                .ToArray();

        var formulaValores =
            await _context.FormulaValores
                .AsNoTracking()
                .Where(x => evaluacionIds.Contains(x.EvaluacionKpiId))
                .ToListAsync(cancellationToken);

        var formulaVariableIds =
            formulaValores
                .Select(x => x.FormulaVariableId)
                .Distinct()
                .ToArray();

        var formulaVariables =
            await _context.FormulaVariables
                .AsNoTracking()
                .Where(x => formulaVariableIds.Contains(x.FormulaVariableId))
                .ToDictionaryAsync(
                    x => x.FormulaVariableId,
                    cancellationToken);

        var respuestasEncuesta =
            await _context.EncuestaRespuestas
                .AsNoTracking()
                .Where(x => evaluacionIds.Contains(x.EvaluacionKpiId))
                .ToListAsync(cancellationToken);

        var preguntaIds =
            respuestasEncuesta
                .Select(x => x.EncuestaPreguntaId)
                .Distinct()
                .ToArray();

        var preguntasEncuesta =
            await _context.EncuestaPreguntas
                .AsNoTracking()
                .Where(x => preguntaIds.Contains(x.EncuestaPreguntaId))
                .ToDictionaryAsync(
                    x => x.EncuestaPreguntaId,
                    cancellationToken);

        var revisiones =
            await _context.Revisiones
                .AsNoTracking()
                .Where(x => evaluacionIds.Contains(x.EvaluacionKpiId))
                .OrderBy(x => x.CicloRevision)
                .ToListAsync(cancellationToken);

        var revisorIds =
            revisiones
                .Select(x => x.RevisorUsuarioId)
                .Distinct()
                .ToArray();

        var revisores =
            await _context.Usuarios
                .AsNoTracking()
                .Where(x => revisorIds.Contains(x.UsuarioId))
                .ToDictionaryAsync(
                    x => x.UsuarioId,
                    x => x.Nombre,
                    cancellationToken);

        var detalleKpis = new List<RevisionResultadoKpiViewModel>();

        foreach (var evaluacion in evaluaciones)
        {
            perfilComponentePorId.TryGetValue(
                evaluacion.PerfilComponenteId,
                out var perfilComponente);

            string componenteNombre = "-";

            if (perfilComponente is not null
                && componentes.TryGetValue(
                    perfilComponente.ComponenteEvaluacionId,
                    out var nombreComponente)
                && !string.IsNullOrWhiteSpace(nombreComponente))
            {
                componenteNombre = nombreComponente;
            }

            kpis.TryGetValue(evaluacion.KpiId, out var kpi);

            GestionKPIs.Web.Models.Indicadores.KpiMeta? meta = null;
            if (evaluacion.KpiMetaId.HasValue)
            {
                metas.TryGetValue(
                    evaluacion.KpiMetaId.Value,
                    out meta);
            }

            metodos.TryGetValue(evaluacion.KpiMetodoId, out var metodo);

            var variablesVm =
                formulaValores
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .Select(x =>
                    {
                        formulaVariables.TryGetValue(x.FormulaVariableId, out var variable);

                        return new RevisionFormulaVariableViewModel
                        {
                            Codigo = variable?.Codigo ?? $"V{x.FormulaVariableId}",
                            Nombre = variable?.Nombre ?? $"Variable {x.FormulaVariableId}",
                            Valor = x.ValorNumero
                        };
                    })
                    .OrderBy(x => x.Codigo)
                    .ThenBy(x => x.Nombre)
                    .ToList();

            var preguntasVm =
                respuestasEncuesta
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .Select(x =>
                    {
                        preguntasEncuesta.TryGetValue(x.EncuestaPreguntaId, out var pregunta);

                        decimal? valorRespuesta = x.ValorRespuesta;
                        var peso = pregunta?.PesoPct;

                        return new RevisionPreguntaRespuestaViewModel
                        {
                            Pregunta = pregunta?.Pregunta ?? $"Pregunta {x.EncuestaPreguntaId}",
                            PesoPct = peso,
                            ValorRespuesta = valorRespuesta,
                            AportePonderado = valorRespuesta.HasValue && peso.HasValue
                                ? valorRespuesta.Value * peso.Value / 100m
                                : null
                        };
                    })
                    .ToList();

            var historial =
                revisiones
                    .Where(x =>
                        x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .Select(x =>
                        new RevisionHistorialViewModel
                        {
                            CicloRevision = x.CicloRevision,
                            Accion = x.Accion.ToString(),
                            EstadoAnterior = x.EstadoAnterior.ToString(),
                            EstadoNuevo = x.EstadoNuevo.ToString(),
                            Comentario = x.Comentario,
                            Revisor = revisores.TryGetValue(
                                x.RevisorUsuarioId,
                                out var nombre)
                                    ? nombre
                                    : $"Usuario {x.RevisorUsuarioId}",
                            FechaRevision = ObtenerFechaRevision(x)
                        })
                    .ToList();

            detalleKpis.Add(
                new RevisionResultadoKpiViewModel
                {
                    EvaluacionKpiId = evaluacion.EvaluacionKpiId,
                    ComponenteNombre = componenteNombre,
                    KpiCodigo = kpi?.Codigo ?? "-",
                    KpiNombre = kpi?.Nombre ?? "-",
                    MetodoNombre = metodo?.Nombre ?? "Sin método",
                    TipoMetodo = metodo?.TipoMetodo.ToString() ?? string.Empty,
                    UnidadResultado = metodo?.UnidadResultado ?? string.Empty,
                    MetaTexto = meta is null ? "-" : FormatearMeta(meta),
                    ResultadoCalculado = evaluacion.ResultadoCalculado ?? 0m,
                    PorcentajeCumplimiento = evaluacion.PorcentajeCumplimiento ?? 0m,
                    FormulaExpresion = metodo?.FormulaExpresion,
                    ResultadoCapturado = CalcularResultadoCapturado(evaluacion, metodo?.TipoMetodo.ToString(), variablesVm, preguntasVm),
                    EscalaSeleccionada = MetodoEsEscala(metodo?.TipoMetodo.ToString())
                        ? evaluacion.ResultadoCalculado
                        : null,
                    Estado = evaluacion.Estado.ToString(),
                    ComentarioResponsable = evaluacion.ComentarioResponsable,
                    Variables = variablesVm,
                    Preguntas = preguntasVm,
                    Historial = historial
                });
        }

        detalleKpis =
            detalleKpis
                .OrderBy(x => x.ComponenteNombre)
                .ThenBy(x => x.KpiCodigo)
                .ToList();

        return new RevisionResultadoDetalleViewModel
        {
            EvaluacionKpiId = referencia.EvaluacionKpiId,
            PerfilCodigo = perfil?.Codigo ?? "-",
            PerfilNombre = perfil?.Nombre ?? "-",
            SujetoCodigo = sujetoCodigo,
            SujetoNombre = sujetoNombre,
            PeriodoNombre = periodo?.Nombre ?? "-",
            Periodicidad = periodo?.Periodicidad.ToString() ?? "-",
            Kpis = detalleKpis
        };
    }

    private static decimal? CalcularResultadoCapturado(
        EvaluacionKpi evaluacion,
        string? tipoMetodo,
        IReadOnlyCollection<RevisionFormulaVariableViewModel> variables,
        IReadOnlyCollection<RevisionPreguntaRespuestaViewModel> preguntas)
    {
        if (MetodoEsFormula(tipoMetodo) || MetodoEsEscala(tipoMetodo))
            return null;

        if (MetodoEsEncuesta(tipoMetodo))
            return null;

        return evaluacion.ResultadoCalculado;
    }

    private static bool MetodoEsFormula(string? tipoMetodo)
    {
        if (string.IsNullOrWhiteSpace(tipoMetodo))
            return false;

        return tipoMetodo.Contains("Formula", StringComparison.OrdinalIgnoreCase)
               || tipoMetodo.Contains("Fórmula", StringComparison.OrdinalIgnoreCase)
               || tipoMetodo.Contains("Calcul", StringComparison.OrdinalIgnoreCase);
    }

    private static bool MetodoEsEncuesta(string? tipoMetodo)
    {
        if (string.IsNullOrWhiteSpace(tipoMetodo))
            return false;

        return tipoMetodo.Contains("Encuesta", StringComparison.OrdinalIgnoreCase)
               || tipoMetodo.Contains("Checklist", StringComparison.OrdinalIgnoreCase)
               || tipoMetodo.Contains("Pregunta", StringComparison.OrdinalIgnoreCase)
               || tipoMetodo.Contains("Cuestionario", StringComparison.OrdinalIgnoreCase);
    }

    private static bool MetodoEsEscala(string? tipoMetodo)
    {
        if (string.IsNullOrWhiteSpace(tipoMetodo))
            return false;

        return tipoMetodo.Contains("Escala", StringComparison.OrdinalIgnoreCase)
               && !MetodoEsEncuesta(tipoMetodo);
    }

    private async Task RegistrarRevisionAsync(
        int evaluacionKpiId,
        string estadoAnterior,
        string estadoNuevo,
        int revisorUsuarioId,
        string? comentario,
        string accion,
        CancellationToken cancellationToken)
    {
        var ultimoCiclo =
            await _context.Revisiones
                .AsNoTracking()
                .Where(x =>
                    x.EvaluacionKpiId ==
                    evaluacionKpiId)
                .Select(x =>
                    (int?)x.CicloRevision)
                .MaxAsync(
                    cancellationToken)
            ??
            0;

        var revision =
            new Revision
            {
                EvaluacionKpiId =
                    evaluacionKpiId,

                CicloRevision =
                    ultimoCiclo + 1,

                RevisorUsuarioId =
                    revisorUsuarioId,

                Comentario =
                    string.IsNullOrWhiteSpace(
                        comentario)
                        ? null
                        : comentario.Trim()
            };

        SetEnumPropertyByCandidates(
            revision,
            "Accion",
            accion.Equals(
                "Aprobar",
                StringComparison.OrdinalIgnoreCase)
                ? new[]
                {
                    "Aprobar",
                    "Aprobacion",
                    "Aprobado"
                }
                : new[]
                {
                    "Devolver",
                    "Devolucion",
                    "Devuelto",
                    "Correccion"
                });

        SetEnumProperty(
            revision,
            "EstadoAnterior",
            estadoAnterior);

        SetEnumProperty(
            revision,
            "EstadoNuevo",
            estadoNuevo);

        SetDatePropertyIfExists(
            revision,
            "FechaRevision",
            DateTimeOffset.UtcNow);

        SetDatePropertyIfExists(
            revision,
            "FechaCreacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            revision,
            "UsuarioCreacion",
            _currentUser.AuditUser);

        _context.Revisiones.Add(
            revision);
    }

    private static bool SetEnumPropertyByCandidates(
        object entity,
        string propertyName,
        IReadOnlyCollection<string> candidates)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null ||
            !property.CanWrite)
        {
            return false;
        }

        var target =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (!target.IsEnum)
            return false;

        var names =
            Enum.GetNames(
                target);

        foreach (var candidate in candidates)
        {
            var exact =
                names.FirstOrDefault(
                    x =>
                        x.Equals(
                            candidate,
                            StringComparison.OrdinalIgnoreCase));

            if (exact is not null)
            {
                property.SetValue(
                    entity,
                    Enum.Parse(
                        target,
                        exact));

                return true;
            }
        }

        foreach (var candidate in candidates)
        {
            var partial =
                names.FirstOrDefault(
                    x =>
                        x.Contains(
                            candidate,
                            StringComparison.OrdinalIgnoreCase)
                        ||
                        candidate.Contains(
                            x,
                            StringComparison.OrdinalIgnoreCase));

            if (partial is not null)
            {
                property.SetValue(
                    entity,
                    Enum.Parse(
                        target,
                        partial));

                return true;
            }
        }

        return false;
    }

    private static string FormatearMeta(
        GestionKPIs.Web.Models.Indicadores.KpiMeta meta)
    {
        var tipo =
            meta.TipoComparacion.ToString();

        return tipo switch
        {
            "MayorIgual" =>
                $">= {meta.ValorObjetivo:N2}",

            "MenorIgual" =>
                $"<= {meta.ValorObjetivo:N2}",

            "Igual" =>
                $"= {meta.ValorObjetivo:N2}",

            "Entre" =>
                $"{meta.ValorMinimo:N2} - {meta.ValorMaximo:N2}",

            _ =>
                tipo
        };
    }

    private static DateTimeOffset?
        ObtenerFechaRevision(
            Revision revision)
    {
        var property =
            revision.GetType()
                .GetProperty(
                    "FechaRevision",
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null)
            return null;

        var value =
            property.GetValue(
                revision);

        if (value is DateTimeOffset dto)
            return dto;

        if (value is DateTime dt)
            return new DateTimeOffset(
                dt);

        return null;
    }

    private static string NormalizarEstadoFiltro(
        string? estado)
    {
        estado =
            (estado ?? "Pendientes")
                .Trim();

        return estado.ToLowerInvariant() switch
        {
            "enrevision" =>
                "EnRevision",

            "reenviado" =>
                "Reenviado",

            "aprobado" =>
                "Aprobado",

            "devuelto" =>
                "Devuelto",

            "todos" =>
                "Todos",

            _ =>
                "Pendientes"
        };
    }

    private static bool CoincideEstado(
        string estado,
        string filtro)
    {
        if (filtro ==
            "Todos")
        {
            return estado.Equals(
                       "EnRevision",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   estado.Equals(
                       "Reenviado",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   estado.Equals(
                       "Aprobado",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   estado.Equals(
                       "DevueltoCorreccion",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   estado.Equals(
                       "Devuelto",
                       StringComparison.OrdinalIgnoreCase);
        }

        if (filtro ==
            "Pendientes")
        {
            return EsPendienteRevision(
                estado);
        }

        if (filtro ==
            "Devuelto")
        {
            return estado.Equals(
                       "DevueltoCorreccion",
                       StringComparison.OrdinalIgnoreCase)
                   ||
                   estado.Equals(
                       "Devuelto",
                       StringComparison.OrdinalIgnoreCase);
        }

        return estado.Equals(
            filtro,
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsPendienteRevision(
        string estado)
    {
        return estado.Equals(
                   "EnRevision",
                   StringComparison.OrdinalIgnoreCase)
               ||
               estado.Equals(
                   "Reenviado",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool EstadoEs(
        string estado,
        string esperado)
    {
        return estado.Equals(
            esperado,
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool Contiene(
        string value,
        string term)
    {
        return value.Contains(
            term,
            StringComparison.OrdinalIgnoreCase);
    }

    private async Task<int>
        ObtenerUsuarioActualIdAsync(
            CancellationToken cancellationToken)
    {
        var entraObjectId =
            _currentUser.EntraObjectId?.Trim();

        var email =
            _currentUser.Email?.Trim();

        var usuarioId =
            await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.Activo)
                .Where(x =>
                    (
                        !string.IsNullOrWhiteSpace(
                            entraObjectId)
                        &&
                        x.EntraObjectId ==
                            entraObjectId
                    )
                    ||
                    (
                        !string.IsNullOrWhiteSpace(
                            email)
                        &&
                        x.Correo ==
                            email
                    ))
                .Select(x =>
                    (int?)x.UsuarioId)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (usuarioId.HasValue)
            return usuarioId.Value;

        if (!_currentUser.IsDevelopmentUser)
        {
            throw new InvalidOperationException(
                "El usuario autenticado no está registrado o activo en el catálogo de usuarios.");
        }

        var rolAdministrador =
            await _context.Roles
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.Codigo ==
                        "ADMINISTRADOR")
                .Select(x =>
                    new
                    {
                        x.RolId
                    })
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (rolAdministrador is null)
        {
            throw new InvalidOperationException(
                "No existe el rol activo ADMINISTRADOR.");
        }

        var usuarioDesarrollo =
            new Usuario
            {
                EntraObjectId =
                    string.IsNullOrWhiteSpace(
                        entraObjectId)
                        ? "DEV-ADMIN"
                        : entraObjectId,

                Correo =
                    string.IsNullOrWhiteSpace(
                        email)
                        ? "dev.admin@localhost"
                        : email,

                Nombre =
                    string.IsNullOrWhiteSpace(
                        _currentUser.DisplayName)
                        ? "Administrador Desarrollo"
                        : _currentUser.DisplayName,

                RolId =
                    rolAdministrador.RolId,

                Activo =
                    true
            };

        SetDatePropertyIfExists(
            usuarioDesarrollo,
            "FechaCreacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            usuarioDesarrollo,
            "UsuarioCreacion",
            "DEV-BOOTSTRAP");

        _context.Usuarios.Add(
            usuarioDesarrollo);

        try
        {
            await _context.SaveChangesAsync(
                cancellationToken);

            return usuarioDesarrollo.UsuarioId;
        }
        catch (DbUpdateException)
        {
            _context.Entry(
                    usuarioDesarrollo)
                .State =
                EntityState.Detached;

            var existente =
                await _context.Usuarios
                    .AsNoTracking()
                    .Where(x =>
                        x.Activo &&
                        (
                            x.EntraObjectId ==
                                usuarioDesarrollo.EntraObjectId
                            ||
                            x.Correo ==
                                usuarioDesarrollo.Correo
                        ))
                    .Select(x =>
                        (int?)x.UsuarioId)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (existente.HasValue)
                return existente.Value;

            throw;
        }
    }

    private void SetAuditModification(
        object entity)
    {
        SetDatePropertyIfExists(
            entity,
            "FechaModificacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            entity,
            "UsuarioModificacion",
            _currentUser.AuditUser);
    }

    private static void SetEnumProperty(
        object entity,
        string propertyName,
        string enumValue)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null ||
            !property.CanWrite)
        {
            return;
        }

        var target =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (!target.IsEnum)
            return;

        var parsed =
            Enum.Parse(
                target,
                enumValue,
                ignoreCase: true);

        property.SetValue(
            entity,
            parsed);
    }

    private static void SetDatePropertyIfExists(
        object entity,
        string propertyName,
        DateTimeOffset value)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null ||
            !property.CanWrite)
        {
            return;
        }

        var target =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (target ==
            typeof(DateTimeOffset))
        {
            property.SetValue(
                entity,
                value);
        }
        else if (target ==
                 typeof(DateTime))
        {
            property.SetValue(
                entity,
                value.UtcDateTime);
        }
    }

    private static void SetNullableDatePropertyIfExists(
        object entity,
        string propertyName,
        DateTimeOffset? value)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null ||
            !property.CanWrite)
        {
            return;
        }

        if (!value.HasValue)
        {
            property.SetValue(
                entity,
                null);

            return;
        }

        SetDatePropertyIfExists(
            entity,
            propertyName,
            value.Value);
    }

    private static void SetPropertyIfExists(
        object entity,
        string propertyName,
        object? value)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null ||
            !property.CanWrite)
        {
            return;
        }

        property.SetValue(
            entity,
            value);
    }

    private async Task<bool> EvaluacionPerteneceAPeriodoCerradoAsync(
        int evaluacionKpiId,
        CancellationToken cancellationToken)
    {
        var periodoId = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x => x.EvaluacionKpiId == evaluacionKpiId)
            .Select(x => (int?)x.PeriodoId)
            .FirstOrDefaultAsync(cancellationToken);

        return periodoId.HasValue &&
               await PeriodoEstaCerradoAsync(
                   periodoId.Value,
                   cancellationToken);
    }

    private async Task<bool> PeriodoEstaCerradoAsync(
        int periodoId,
        CancellationToken cancellationToken)
    {
        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PeriodoId == periodoId,
                cancellationToken);

        return periodo is not null &&
               periodo.Estado.ToString().Equals(
                   "Cerrado",
                   StringComparison.OrdinalIgnoreCase);
    }

    private void SetUiMessage(
        string type,
        string title,
        string text)
    {
        TempData["UiMessage.Type"] =
            type;

        TempData["UiMessage.Title"] =
            title;

        TempData["UiMessage.Text"] =
            text;
    }
    private async Task<bool> PuedeRevisarEvaluacionAsync(
        int evaluacionKpiId,
        CancellationToken cancellationToken)
    {
        var evaluacion = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x => x.EvaluacionKpiId == evaluacionKpiId)
            .Select(x => new { x.EmpleadoId, x.AreaId, x.PeriodoId })
            .FirstOrDefaultAsync(cancellationToken);

        if (evaluacion is null)
            return false;

        if (evaluacion.EmpleadoId.HasValue)
            return await _userScope.CanEvaluateEmployeeAsync(
                evaluacion.EmpleadoId.Value, evaluacion.PeriodoId, cancellationToken);

        if (evaluacion.AreaId.HasValue)
            return await _userScope.CanAccessAreaAsync(evaluacion.AreaId.Value, cancellationToken);

        return false;
    }

    private async Task<List<EvaluacionKpi>> FiltrarEvaluacionesRevisablesAsync(
        List<EvaluacionKpi> evaluaciones,
        CancellationToken cancellationToken)
    {
        if (evaluaciones.Count == 0)
            return evaluaciones;

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.IsAuthenticated)
            return new List<EvaluacionKpi>();

        var empleadoIds = evaluaciones
            .Where(x => x.EmpleadoId.HasValue)
            .Select(x => x.EmpleadoId!.Value)
            .Distinct()
            .ToArray();

        var empleados = await _context.Empleados
            .AsNoTracking()
            .Where(x => empleadoIds.Contains(x.EmpleadoId))
            .Select(x => new { x.EmpleadoId, x.AreaId })
            .ToDictionaryAsync(x => x.EmpleadoId, cancellationToken);

        var periodoIds = evaluaciones.Select(x => x.PeriodoId).Distinct().ToArray();
        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x => periodoIds.Contains(x.PeriodoId))
            .Select(x => new { x.PeriodoId, x.PermiteAutoevaluacion })
            .ToDictionaryAsync(x => x.PeriodoId, cancellationToken);

        return evaluaciones.Where(x =>
        {
            if (x.EmpleadoId.HasValue)
            {
                if (!empleados.TryGetValue(x.EmpleadoId.Value, out var empleado))
                    return false;

                if (!scope.AlcanceGlobal && (!scope.AreaId.HasValue || empleado.AreaId != scope.AreaId))
                    return false;

                if (scope.EmpleadoId == x.EmpleadoId &&
                    periodos.TryGetValue(x.PeriodoId, out var periodo) &&
                    !periodo.PermiteAutoevaluacion)
                    return false;

                return true;
            }

            if (x.AreaId.HasValue)
                return scope.AlcanceGlobal || (scope.AreaId.HasValue && x.AreaId == scope.AreaId);

            return false;
        }).ToList();
    }

}
