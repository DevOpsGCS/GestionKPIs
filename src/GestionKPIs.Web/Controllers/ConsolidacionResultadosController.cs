using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.ConsolidacionResultados;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ConsolidacionResultadosController : Controller
{
    private const int PageSize = 10;
    private const decimal ToleranciaPeso = 0.01m;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public ConsolidacionResultadosController(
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

        var evaluaciones =
            await _context.EvaluacionesKPIs
                .AsNoTracking()
                .ToListAsync(cancellationToken);

        evaluaciones = await FiltrarEvaluacionesVisiblesAsync(evaluaciones, cancellationToken);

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

        var evaluacionesPeriodoCerradoIds =
            evaluaciones
                .Where(x =>
                    periodos.TryGetValue(x.PeriodoId, out var periodo) &&
                    periodo.Estado.ToString().Equals(
                        "Cerrado",
                        StringComparison.OrdinalIgnoreCase))
                .Select(x => x.EvaluacionKpiId)
                .ToHashSet();

        ViewData["EvaluacionesPeriodoCerrado"] =
            evaluacionesPeriodoCerradoIds;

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

        var consolidadas =
            await _context.EvaluacionesConsolidadas
                .AsNoTracking()
                .Where(x =>
                    perfilIds.Contains(x.PerfilEvaluacionId)
                    &&
                    periodoIds.Contains(x.PeriodoId))
                .ToListAsync(cancellationToken);

        var consolidadasPorClave =
            consolidadas
                .GroupBy(x => BuildSubjectKey(
                    x.PerfilEvaluacionId,
                    x.PeriodoId,
                    x.EmpleadoId,
                    x.AreaId))
                .ToDictionary(
                    x => x.Key,
                    x => x.First());

        var filas = new List<FilaAgrupacion>();

        foreach (var evaluacion in evaluaciones)
        {
            if (!perfilComponentes.TryGetValue(
                    evaluacion.PerfilComponenteId,
                    out var perfilComponente))
            {
                continue;
            }

            // Una configuración de componente inactiva no debe participar
            // en la consolidación vigente.
            if (!perfilComponente.Activo)
                continue;

            if (!perfiles.TryGetValue(
                    perfilComponente.PerfilEvaluacionId,
                    out var perfil))
            {
                continue;
            }

            if (!periodos.TryGetValue(
                    evaluacion.PeriodoId,
                    out var periodo))
            {
                continue;
            }

            string sujetoCodigo;
            string sujetoNombre;

            if (evaluacion.EmpleadoId.HasValue)
            {
                if (!empleados.TryGetValue(
                        evaluacion.EmpleadoId.Value,
                        out var empleado))
                {
                    continue;
                }

                sujetoCodigo = empleado.Codigo;
                sujetoNombre = empleado.NombreCompleto;
            }
            else if (evaluacion.AreaId.HasValue)
            {
                if (!areas.TryGetValue(
                        evaluacion.AreaId.Value,
                        out var area))
                {
                    continue;
                }

                sujetoCodigo = area.Codigo;
                sujetoNombre = area.Nombre;
            }
            else
            {
                continue;
            }

            filas.Add(
                new FilaAgrupacion
                {
                    EvaluacionKpiId = evaluacion.EvaluacionKpiId,
                    PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                    PerfilCodigo = perfil.Codigo,
                    PerfilNombre = perfil.Nombre,
                    PeriodoId = evaluacion.PeriodoId,
                    PeriodoNombre = periodo.Nombre,
                    EmpleadoId = evaluacion.EmpleadoId,
                    AreaId = evaluacion.AreaId,
                    SujetoCodigo = sujetoCodigo,
                    SujetoNombre = sujetoNombre,
                    EstadoKpi = evaluacion.Estado.ToString()
                });
        }

        var items =
            filas
                .GroupBy(x => new
                {
                    x.PerfilEvaluacionId,
                    x.PeriodoId,
                    x.EmpleadoId,
                    x.AreaId,
                    x.PerfilCodigo,
                    x.PerfilNombre,
                    x.PeriodoNombre,
                    x.SujetoCodigo,
                    x.SujetoNombre
                })
                .Select(g =>
                {
                    var total = g.Count();
                    var aprobados =
                        g.Count(x =>
                            EstadoEs(x.EstadoKpi, "Aprobado"));

                    var clave =
                        BuildSubjectKey(
                            g.Key.PerfilEvaluacionId,
                            g.Key.PeriodoId,
                            g.Key.EmpleadoId,
                            g.Key.AreaId);

                    consolidadasPorClave.TryGetValue(
                        clave,
                        out var consolidada);

                    var estadoFila =
                        ResolverEstadoBandeja(
                            total,
                            aprobados,
                            consolidada?.Estado.ToString());

                    return new ConsolidacionResultadoItemViewModel
                    {
                        EvaluacionKpiId =
                            g.Min(x => x.EvaluacionKpiId),

                        PerfilCodigo = g.Key.PerfilCodigo,
                        PerfilNombre = g.Key.PerfilNombre,

                        SujetoCodigo = g.Key.SujetoCodigo,
                        SujetoNombre = g.Key.SujetoNombre,

                        PeriodoNombre = g.Key.PeriodoNombre,

                        TotalKpis = total,
                        KpisAprobados = aprobados,

                        Estado = estadoFila,
                        NotaFinal = consolidada?.NotaFinal
                    };
                })
                .ToList();

        // La consolidación es automática: si un sujeto ya tiene todos sus KPI
        // aprobados y todavía no posee resultado consolidado, se calcula aquí
        // sin requerir una acción manual del usuario.
        var seGeneroConsolidacion = false;

        foreach (var item in items.Where(x => x.Estado == "Listo").ToList())
        {
            if (evaluacionesPeriodoCerradoIds.Contains(item.EvaluacionKpiId))
                continue;

            var resultadoAutomatico =
                await ConsolidarSiCorrespondeAsync(
                    item.EvaluacionKpiId,
                    cancellationToken);

            if (resultadoAutomatico is
                ResultadoConsolidacionAutomatica.Creada or
                ResultadoConsolidacionAutomatica.Actualizada)
            {
                seGeneroConsolidacion = true;
            }
            else if (resultadoAutomatico !=
                     ResultadoConsolidacionAutomatica.Cerrada)
            {
                // Si todos los KPI están aprobados pero existe un problema de
                // ponderación/configuración, no se presenta como una acción
                // pendiente de cálculo manual: permanece Pendiente y el detalle
                // explica qué impide el cálculo automático.
                item.Estado = "Pendiente";
            }
        }

        if (seGeneroConsolidacion)
        {
            return RedirectToAction(
                nameof(Index),
                new
                {
                    q,
                    estado,
                    page
                });
        }

        var totalPendientes =
            items.Count(x => x.Estado == "Pendiente");

        var totalListos =
            items.Count(x => x.Estado == "Listo");

        var totalCalculados =
            items.Count(x => x.Estado == "Calculada");

        var totalCerrados =
            items.Count(x =>
                evaluacionesPeriodoCerradoIds.Contains(x.EvaluacionKpiId));

        var estadoFiltro = NormalizarEstadoFiltro(estado);

        items =
            items
                .Where(x =>
                    estadoFiltro == "Todos"
                    ||
                    x.Estado.Equals(
                        estadoFiltro,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            items =
                items
                    .Where(x =>
                        Contiene(x.PerfilCodigo, q)
                        || Contiene(x.PerfilNombre, q)
                        || Contiene(x.SujetoCodigo, q)
                        || Contiene(x.SujetoNombre, q)
                        || Contiene(x.PeriodoNombre, q))
                    .ToList();
        }

        items =
            items
                .OrderBy(x => x.PerfilCodigo)
                .ThenBy(x => x.SujetoNombre)
                .ThenBy(x => x.PeriodoNombre)
                .ToList();

        var totalRegistros = items.Count;
        var totalPaginas =
            Math.Max(
                1,
                (int)Math.Ceiling(
                    totalRegistros / (double)PageSize));

        page = Math.Min(page, totalPaginas);

        var pagina =
            items
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToList();

        return View(
            new ConsolidacionResultadosIndexViewModel
            {
                Busqueda = q,
                EstadoFiltro = estadoFiltro,
                Items = pagina,

                PaginaActual = page,
                TamanoPagina = PageSize,
                TotalPaginas = totalPaginas,
                TotalRegistros = totalRegistros,

                TotalPendientes = totalPendientes,
                TotalListos = totalListos,
                TotalCalculados = totalCalculados,
                TotalCerrados = totalCerrados
            });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeAccederEvaluacionAsync(id, requiereEvaluar: false, cancellationToken))
            return Forbid();

        var model =
            await BuildDetailModelAsync(
                id,
                cancellationToken);

        if (model is null)
            return NotFound();

        var periodoCerrado = await PeriodoEstaCerradoAsync(
            model.PeriodoId,
            cancellationToken);

        ViewData["PeriodoCerrado"] = periodoCerrado;

        if (!periodoCerrado &&
            model.EstadoConsolidacion == "Listo" &&
            model.PuedeCalcular)
        {
            var resultadoAutomatico =
                await ConsolidarSiCorrespondeAsync(
                    id,
                    cancellationToken);

            if (resultadoAutomatico is
                ResultadoConsolidacionAutomatica.Creada or
                ResultadoConsolidacionAutomatica.Actualizada)
            {
                model =
                    await BuildDetailModelAsync(
                        id,
                        cancellationToken);

                if (model is null)
                    return NotFound();
            }
        }

        return View(model);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Imprimir(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeAccederEvaluacionAsync(id, requiereEvaluar: false, cancellationToken))
            return Forbid();

        var model =
            await BuildDetailModelAsync(
                id,
                cancellationToken);

        if (model is null)
            return NotFound();

        if (model.EstadoConsolidacion != "Calculada" &&
            model.EstadoConsolidacion != "Cerrada")
        {
            TempData["WarningMessage"] =
                "La consolidación todavía no tiene una nota final definitiva para imprimir.";

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        ViewData["FechaImpresion"] = DateTimeOffset.Now;

        return View("Print", model);
    }

    // Se conserva esta acción únicamente por compatibilidad con enlaces antiguos.
    // La interfaz ya no solicita al usuario calcular manualmente.
    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Editar)]
    public async Task<IActionResult> Calcular(
        int EvaluacionKpiId,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeAccederEvaluacionAsync(EvaluacionKpiId, requiereEvaluar: true, cancellationToken))
            return Forbid();

        var evaluacion = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EvaluacionKpiId == EvaluacionKpiId,
                cancellationToken);

        if (evaluacion is null)
            return NotFound();

        if (await PeriodoEstaCerradoAsync(
                evaluacion.PeriodoId,
                cancellationToken))
        {
            TempData["WarningMessage"] =
                "El período está cerrado. No es posible recalcular la evaluación hasta reabrirlo.";

            return RedirectToAction(
                nameof(Details),
                new { id = EvaluacionKpiId });
        }

        await ConsolidarSiCorrespondeAsync(
            EvaluacionKpiId,
            cancellationToken);

        return RedirectToAction(
            nameof(Details),
            new { id = EvaluacionKpiId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Enviar)]
    public async Task<IActionResult> EnviarARevision(
        int EvaluacionKpiId,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeAccederEvaluacionAsync(EvaluacionKpiId, requiereEvaluar: true, cancellationToken))
            return Forbid();

        var model = await BuildDetailModelAsync(
            EvaluacionKpiId,
            cancellationToken);

        if (model is null)
            return NotFound();

        if (await PeriodoEstaCerradoAsync(
                model.PeriodoId,
                cancellationToken))
        {
            TempData["WarningMessage"] =
                "No es posible enviar la evaluación a revisión mientras el período esté cerrado.";

            return RedirectToAction(nameof(Index));
        }

        if (model.EstadoConsolidacion == "Cerrada")
        {
            TempData["WarningMessage"] =
                "La evaluación está cerrada y no puede enviarse nuevamente a revisión.";

            return RedirectToAction(nameof(Index));
        }

        var perfilComponenteIds = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == model.PerfilEvaluacionId &&
                x.Activo)
            .Select(x => x.PerfilComponenteId)
            .ToArrayAsync(cancellationToken);

        var evaluacionesQuery = _context.EvaluacionesKPIs
            .Where(x =>
                perfilComponenteIds.Contains(x.PerfilComponenteId) &&
                x.PeriodoId == model.PeriodoId);

        if (model.EmpleadoId.HasValue)
        {
            var empleadoId = model.EmpleadoId.Value;
            evaluacionesQuery = evaluacionesQuery.Where(x =>
                x.EmpleadoId == empleadoId);
        }
        else if (model.AreaId.HasValue)
        {
            var areaId = model.AreaId.Value;
            evaluacionesQuery = evaluacionesQuery.Where(x =>
                x.AreaId == areaId &&
                x.EmpleadoId == null);
        }

        var evaluaciones = await evaluacionesQuery
            .ToListAsync(cancellationToken);

        var aprobadas = evaluaciones
            .Where(x => EstadoEs(x.Estado.ToString(), "Aprobado"))
            .ToList();

        if (aprobadas.Count == 0)
        {
            TempData["WarningMessage"] =
                "No se encontraron KPI aprobados para devolver a revisión.";

            return RedirectToAction(nameof(Index));
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (var evaluacion in aprobadas)
            {
                // Esta reversa NO modifica los valores capturados. Únicamente
                // revierte la aprobación para que el aprobador vuelva a revisar.
                SetEnumProperty(
                    evaluacion,
                    "Estado",
                    "EnRevision");

                evaluacion.AprobadoPorUsuarioId = null;

                SetNullableDatePropertyIfExists(
                    evaluacion,
                    "FechaAprobacion",
                    null);

                SetAuditModification(evaluacion);
            }

            await EliminarConsolidacionAsync(
                model,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        TempData["SuccessMessage"] =
            $"La evaluación de {model.SujetoNombre} fue enviada nuevamente a revisión. " +
            "Los resultados capturados se conservaron y solo deberán aprobarse otra vez.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Reabrir)]
    public async Task<IActionResult> EnviarABorrador(
        int EvaluacionKpiId,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeAccederEvaluacionAsync(EvaluacionKpiId, requiereEvaluar: true, cancellationToken))
            return Forbid();

        var model = await BuildDetailModelAsync(
            EvaluacionKpiId,
            cancellationToken);

        if (model is null)
            return NotFound();

        if (await PeriodoEstaCerradoAsync(
                model.PeriodoId,
                cancellationToken))
        {
            TempData["WarningMessage"] =
                "No es posible enviar la evaluación a borrador mientras el período esté cerrado.";

            return RedirectToAction(nameof(Index));
        }

        if (model.EstadoConsolidacion == "Cerrada")
        {
            TempData["WarningMessage"] =
                "La evaluación está cerrada y no puede enviarse a borrador.";

            return RedirectToAction(nameof(Index));
        }

        var perfilComponenteIds = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == model.PerfilEvaluacionId &&
                x.Activo)
            .Select(x => x.PerfilComponenteId)
            .ToArrayAsync(cancellationToken);

        var evaluacionesQuery = _context.EvaluacionesKPIs
            .Where(x =>
                perfilComponenteIds.Contains(x.PerfilComponenteId) &&
                x.PeriodoId == model.PeriodoId);

        if (model.EmpleadoId.HasValue)
        {
            var empleadoId = model.EmpleadoId.Value;
            evaluacionesQuery = evaluacionesQuery.Where(x =>
                x.EmpleadoId == empleadoId);
        }
        else if (model.AreaId.HasValue)
        {
            var areaId = model.AreaId.Value;
            evaluacionesQuery = evaluacionesQuery.Where(x =>
                x.AreaId == areaId &&
                x.EmpleadoId == null);
        }

        var evaluaciones = await evaluacionesQuery
            .ToListAsync(cancellationToken);

        if (evaluaciones.Count == 0)
        {
            TempData["WarningMessage"] =
                "No se encontraron resultados para enviar a borrador.";

            return RedirectToAction(nameof(Index));
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (var evaluacion in evaluaciones)
            {
                SetEnumProperty(
                    evaluacion,
                    "Estado",
                    "Borrador");

                evaluacion.EnviadoPorUsuarioId = null;
                evaluacion.AprobadoPorUsuarioId = null;

                SetNullableDatePropertyIfExists(
                    evaluacion,
                    "FechaEnvio",
                    null);

                SetNullableDatePropertyIfExists(
                    evaluacion,
                    "FechaAprobacion",
                    null);

                SetAuditModification(evaluacion);
            }

            await EliminarConsolidacionAsync(
                model,
                cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        TempData["SuccessMessage"] =
            $"La evaluación de {model.SujetoNombre} fue enviada a borrador. " +
            "Los resultados pueden editarse nuevamente desde Captura de resultados y deberán enviarse otra vez a revisión.";

        return RedirectToAction(nameof(Index));
    }

    [NonAction]
    public async Task<bool> ConsolidarAutomaticamenteAsync(
        int evaluacionKpiId,
        CancellationToken cancellationToken = default)
    {
        var resultado = await ConsolidarSiCorrespondeAsync(
            evaluacionKpiId,
            cancellationToken);

        return resultado is
            ResultadoConsolidacionAutomatica.Creada or
            ResultadoConsolidacionAutomatica.Actualizada;
    }

    private async Task<ResultadoConsolidacionAutomatica>
        ConsolidarSiCorrespondeAsync(
            int evaluacionKpiId,
            CancellationToken cancellationToken)
    {
        var model =
            await BuildDetailModelAsync(
                evaluacionKpiId,
                cancellationToken);

        if (model is null)
            return ResultadoConsolidacionAutomatica.NoEncontrada;

        if (await PeriodoEstaCerradoAsync(
                model.PeriodoId,
                cancellationToken))
        {
            return ResultadoConsolidacionAutomatica.Cerrada;
        }

        if (model.EstadoConsolidacion == "Cerrada")
            return ResultadoConsolidacionAutomatica.Cerrada;

        if (!model.PuedeCalcular || !model.NotaProyectada.HasValue)
            return ResultadoConsolidacionAutomatica.NoLista;

        var datosOrganizativos =
            await ResolverDatosOrganizativosAsync(
                model,
                cancellationToken);

        if (datosOrganizativos is null)
            return ResultadoConsolidacionAutomatica.ErrorConfiguracion;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            var consolidadaQuery =
                _context.EvaluacionesConsolidadas
                    .Where(x =>
                        x.PerfilEvaluacionId == model.PerfilEvaluacionId
                        &&
                        x.PeriodoId == model.PeriodoId);

            if (model.EmpleadoId.HasValue)
            {
                var empleadoId = model.EmpleadoId.Value;
                consolidadaQuery =
                    consolidadaQuery.Where(x =>
                        x.EmpleadoId == empleadoId);
            }
            else if (model.AreaId.HasValue)
            {
                var areaId = model.AreaId.Value;
                consolidadaQuery =
                    consolidadaQuery.Where(x =>
                        x.AreaId == areaId
                        &&
                        x.EmpleadoId == null);
            }

            var consolidada =
                await consolidadaQuery
                    .FirstOrDefaultAsync(cancellationToken);

            if (consolidada is not null &&
                EstadoEs(
                    consolidada.Estado.ToString(),
                    "Cerrada"))
            {
                await transaction.RollbackAsync(cancellationToken);
                return ResultadoConsolidacionAutomatica.Cerrada;
            }

            var esNueva = consolidada is null;

            if (consolidada is null)
            {
                consolidada =
                    new EvaluacionConsolidada
                    {
                        PerfilEvaluacionId = model.PerfilEvaluacionId,
                        PeriodoId = model.PeriodoId,
                        DireccionId = datosOrganizativos.DireccionId,
                        AreaId = datosOrganizativos.AreaId,
                        EmpleadoId = datosOrganizativos.EmpleadoId,
                        NivelOrganizacionalId =
                            datosOrganizativos.NivelOrganizacionalId,
                        NotaFinal = model.NotaProyectada.Value
                    };

                SetEnumProperty(
                    consolidada,
                    "TipoSujeto",
                    model.TipoSujeto);

                if (!SetEnumPropertyByCandidates(
                        consolidada,
                        "Estado",
                        ["Calculada", "Calculado"]))
                {
                    throw new InvalidOperationException(
                        "No fue posible establecer el estado Calculada en EvaluacionConsolidada.");
                }

                SetDatePropertyIfExists(
                    consolidada,
                    "FechaCalculo",
                    DateTimeOffset.UtcNow);

                SetDatePropertyIfExists(
                    consolidada,
                    "FechaCreacion",
                    DateTimeOffset.UtcNow);

                SetPropertyIfExists(
                    consolidada,
                    "UsuarioCreacion",
                    _currentUser.AuditUser);

                _context.EvaluacionesConsolidadas.Add(
                    consolidada);

                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            else
            {
                consolidada.DireccionId =
                    datosOrganizativos.DireccionId;

                consolidada.AreaId =
                    datosOrganizativos.AreaId;

                consolidada.EmpleadoId =
                    datosOrganizativos.EmpleadoId;

                consolidada.NivelOrganizacionalId =
                    datosOrganizativos.NivelOrganizacionalId;

                consolidada.NotaFinal =
                    model.NotaProyectada.Value;

                SetEnumProperty(
                    consolidada,
                    "TipoSujeto",
                    model.TipoSujeto);

                if (!SetEnumPropertyByCandidates(
                        consolidada,
                        "Estado",
                        ["Calculada", "Calculado"]))
                {
                    throw new InvalidOperationException(
                        "No fue posible establecer el estado Calculada en EvaluacionConsolidada.");
                }

                SetDatePropertyIfExists(
                    consolidada,
                    "FechaCalculo",
                    DateTimeOffset.UtcNow);

                SetAuditModification(consolidada);
            }

            var detallesExistentes =
                await _context.EvaluacionesConsolidadasComponentes
                    .Where(x =>
                        x.EvaluacionConsolidadaId ==
                            consolidada.EvaluacionConsolidadaId)
                    .ToListAsync(cancellationToken);

            var existentesPorComponente =
                detallesExistentes
                    .ToDictionary(x => x.PerfilComponenteId);

            var componentesActuales =
                model.Componentes
                    .Where(x =>
                        x.ResultadoComponente.HasValue
                        &&
                        x.AporteNotaFinal.HasValue)
                    .ToList();

            var idsComponentesActuales =
                componentesActuales
                    .Select(x => x.PerfilComponenteId)
                    .ToHashSet();

            var sobrantes =
                detallesExistentes
                    .Where(x =>
                        !idsComponentesActuales.Contains(
                            x.PerfilComponenteId))
                    .ToList();

            if (sobrantes.Count > 0)
            {
                _context.EvaluacionesConsolidadasComponentes
                    .RemoveRange(sobrantes);
            }

            foreach (var componente in componentesActuales)
            {
                if (!existentesPorComponente.TryGetValue(
                        componente.PerfilComponenteId,
                        out var detalle))
                {
                    detalle =
                        new EvaluacionConsolidadaComponente
                        {
                            EvaluacionConsolidadaId =
                                consolidada.EvaluacionConsolidadaId,

                            PerfilComponenteId =
                                componente.PerfilComponenteId,

                            ResultadoComponente =
                                componente.ResultadoComponente!.Value,

                            PesoPctAplicado =
                                componente.PesoPct,

                            AporteNotaFinal =
                                componente.AporteNotaFinal!.Value
                        };

                    SetDatePropertyIfExists(
                        detalle,
                        "FechaCalculo",
                        DateTimeOffset.UtcNow);

                    _context.EvaluacionesConsolidadasComponentes
                        .Add(detalle);
                }
                else
                {
                    detalle.ResultadoComponente =
                        componente.ResultadoComponente!.Value;

                    detalle.PesoPctAplicado =
                        componente.PesoPct;

                    detalle.AporteNotaFinal =
                        componente.AporteNotaFinal!.Value;

                    SetDatePropertyIfExists(
                        detalle,
                        "FechaCalculo",
                        DateTimeOffset.UtcNow);
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return esNueva
                ? ResultadoConsolidacionAutomatica.Creada
                : ResultadoConsolidacionAutomatica.Actualizada;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task EliminarConsolidacionAsync(
        ConsolidacionResultadoDetalleViewModel model,
        CancellationToken cancellationToken)
    {
        var consolidadaQuery = _context.EvaluacionesConsolidadas
            .Where(x =>
                x.PerfilEvaluacionId == model.PerfilEvaluacionId &&
                x.PeriodoId == model.PeriodoId);

        if (model.EmpleadoId.HasValue)
        {
            var empleadoId = model.EmpleadoId.Value;
            consolidadaQuery = consolidadaQuery.Where(x =>
                x.EmpleadoId == empleadoId);
        }
        else if (model.AreaId.HasValue)
        {
            var areaId = model.AreaId.Value;
            consolidadaQuery = consolidadaQuery.Where(x =>
                x.AreaId == areaId &&
                x.EmpleadoId == null);
        }

        var consolidada = await consolidadaQuery
            .FirstOrDefaultAsync(cancellationToken);

        if (consolidada is null)
            return;

        var detalles = await _context.EvaluacionesConsolidadasComponentes
            .Where(x =>
                x.EvaluacionConsolidadaId ==
                    consolidada.EvaluacionConsolidadaId)
            .ToListAsync(cancellationToken);

        if (detalles.Count > 0)
        {
            _context.EvaluacionesConsolidadasComponentes
                .RemoveRange(detalles);
        }

        _context.EvaluacionesConsolidadas.Remove(consolidada);
    }

    private async Task<ConsolidacionResultadoDetalleViewModel?>
        BuildDetailModelAsync(
            int evaluacionKpiId,
            CancellationToken cancellationToken)
    {
        var referencia =
            await _context.EvaluacionesKPIs
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.EvaluacionKpiId == evaluacionKpiId,
                    cancellationToken);

        if (referencia is null)
            return null;

        var perfilComponenteReferencia =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilComponenteId ==
                            referencia.PerfilComponenteId,
                    cancellationToken);

        if (perfilComponenteReferencia is null)
            return null;

        var perfil =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId ==
                            perfilComponenteReferencia.PerfilEvaluacionId,
                    cancellationToken);

        if (perfil is null)
            return null;

        var periodo =
            await _context.Periodos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PeriodoId == referencia.PeriodoId,
                    cancellationToken);

        if (periodo is null)
            return null;

        string sujetoCodigo;
        string sujetoNombre;
        string tipoSujeto;

        if (referencia.EmpleadoId.HasValue)
        {
            var empleado =
                await _context.Empleados
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.EmpleadoId ==
                                referencia.EmpleadoId.Value,
                        cancellationToken);

            if (empleado is null)
                return null;

            sujetoCodigo = empleado.Codigo;
            sujetoNombre = empleado.NombreCompleto;
            tipoSujeto = "Empleado";
        }
        else if (referencia.AreaId.HasValue)
        {
            var area =
                await _context.Areas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.AreaId ==
                                referencia.AreaId.Value,
                        cancellationToken);

            if (area is null)
                return null;

            sujetoCodigo = area.Codigo;
            sujetoNombre = area.Nombre;
            tipoSujeto = "Area";
        }
        else
        {
            return null;
        }

        var perfilComponentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId ==
                        perfil.PerfilEvaluacionId
                    &&
                    x.Activo)
                .OrderBy(x => x.Orden)
                .ToListAsync(cancellationToken);

        var perfilComponenteIds =
            perfilComponentes
                .Select(x => x.PerfilComponenteId)
                .ToArray();

        var evaluacionesQuery =
            _context.EvaluacionesKPIs
                .AsNoTracking()
                .Where(x =>
                    perfilComponenteIds.Contains(
                        x.PerfilComponenteId)
                    &&
                    x.PeriodoId == referencia.PeriodoId);

        if (referencia.EmpleadoId.HasValue)
        {
            var empleadoId = referencia.EmpleadoId.Value;
            evaluacionesQuery =
                evaluacionesQuery.Where(x =>
                    x.EmpleadoId == empleadoId);
        }
        else
        {
            var areaId = referencia.AreaId!.Value;
            evaluacionesQuery =
                evaluacionesQuery.Where(x =>
                    x.AreaId == areaId
                    &&
                    x.EmpleadoId == null);
        }

        var evaluaciones =
            await evaluacionesQuery
                .ToListAsync(cancellationToken);

        var componenteEvaluacionIds =
            perfilComponentes
                .Select(x => x.ComponenteEvaluacionId)
                .Distinct()
                .ToArray();

        var componentes =
            await _context.ComponentesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    componenteEvaluacionIds.Contains(
                        x.ComponenteEvaluacionId))
                .ToDictionaryAsync(
                    x => x.ComponenteEvaluacionId,
                    cancellationToken);

        var kpiIds =
            evaluaciones
                .Select(x => x.KpiId)
                .Distinct()
                .ToArray();

        var kpis =
            await _context.KPIs
                .AsNoTracking()
                .Where(x =>
                    kpiIds.Contains(x.KpiId))
                .ToDictionaryAsync(
                    x => x.KpiId,
                    cancellationToken);

        var kpiSujetoIds =
            evaluaciones
                .Where(x =>
                    x.KpiSujetoMedicionId.HasValue)
                .Select(x =>
                    x.KpiSujetoMedicionId!.Value)
                .Distinct()
                .ToArray();

        var pesosAsignacion =
            await _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    kpiSujetoIds.Contains(
                        x.KpiSujetoMedicionId))
                .Select(x => new
                {
                    x.KpiSujetoMedicionId,
                    x.PesoPct
                })
                .ToDictionaryAsync(
                    x => x.KpiSujetoMedicionId,
                    x => x.PesoPct,
                    cancellationToken);

        var configuracionesKpi =
            await _context.PerfilesComponentesKPIs
                .AsNoTracking()
                .Where(x =>
                    perfilComponenteIds.Contains(
                        x.PerfilComponenteId)
                    &&
                    x.Activo)
                .Select(x => new
                {
                    x.PerfilComponenteId,
                    x.KpiId,
                    x.PesoPct
                })
                .ToListAsync(cancellationToken);

        var configuracionesPorKpi =
            configuracionesKpi
                .ToDictionary(
                    x =>
                        (x.PerfilComponenteId, x.KpiId),
                    x => x.PesoPct);

        var componentesVm =
            new List<ConsolidacionComponenteViewModel>();

        var problemas = new List<string>();

        var pesoComponentesTotal =
            perfilComponentes.Sum(x => x.PesoPct);

        if (Math.Abs(
                pesoComponentesTotal - 100m) >
            ToleranciaPeso)
        {
            problemas.Add(
                $"Los pesos de los componentes del perfil suman {pesoComponentesTotal:N2}% y deben sumar 100.00%.");
        }

        foreach (var perfilComponente in perfilComponentes)
        {
            componentes.TryGetValue(
                perfilComponente.ComponenteEvaluacionId,
                out var componente);

            var evaluacionesComponente =
                evaluaciones
                    .Where(x =>
                        x.PerfilComponenteId ==
                            perfilComponente.PerfilComponenteId)
                    .OrderBy(x =>
                        kpis.TryGetValue(x.KpiId, out var kpi)
                            ? kpi.Codigo
                            : string.Empty)
                    .ToList();

            var aprobados =
                evaluacionesComponente.Count(x =>
                    EstadoEs(
                        x.Estado.ToString(),
                        "Aprobado"));

            var modo =
                perfilComponente.ModoPonderacionKpi
                    .ToString();

            var componenteVm =
                new ConsolidacionComponenteViewModel
                {
                    PerfilComponenteId =
                        perfilComponente.PerfilComponenteId,

                    ComponenteCodigo =
                        componente?.Codigo ?? "-",

                    ComponenteNombre =
                        componente?.Nombre ?? "Componente",

                    PesoPct = perfilComponente.PesoPct,
                    ModoPonderacion = modo,

                    TotalKpis = evaluacionesComponente.Count,
                    KpisAprobados = aprobados
                };

            if (evaluacionesComponente.Count == 0)
            {
                componenteVm.Observacion =
                    "El componente no tiene KPI con resultado para este sujeto y período.";

                problemas.Add(
                    $"El componente '{componenteVm.ComponenteNombre}' no tiene KPI con resultado.");

                componentesVm.Add(componenteVm);
                continue;
            }

            var todosAprobados =
                aprobados == evaluacionesComponente.Count;

            if (!todosAprobados)
            {
                componenteVm.Observacion =
                    $"Faltan {evaluacionesComponente.Count - aprobados} KPI por aprobar.";

                problemas.Add(
                    $"El componente '{componenteVm.ComponenteNombre}' aún tiene KPI pendientes de aprobación.");
            }

            var esPonderacionIgual =
                modo.Equals(
                    "Igual",
                    StringComparison.OrdinalIgnoreCase);

            var pesosValidos = true;
            decimal sumaPesos = 0m;

            foreach (var evaluacion in evaluacionesComponente)
            {
                kpis.TryGetValue(
                    evaluacion.KpiId,
                    out var kpi);

                decimal? pesoAplicado;
                string fuentePeso;

                if (esPonderacionIgual)
                {
                    pesoAplicado =
                        100m / evaluacionesComponente.Count;

                    fuentePeso = "Equitativo";
                }
                else
                {
                    pesoAplicado = null;
                    fuentePeso = "-";

                    if (evaluacion.KpiSujetoMedicionId.HasValue &&
                        pesosAsignacion.TryGetValue(
                            evaluacion.KpiSujetoMedicionId.Value,
                            out var pesoAsignado) &&
                        pesoAsignado.HasValue)
                    {
                        pesoAplicado = pesoAsignado.Value;
                        fuentePeso = "Asignación";
                    }
                    else if (configuracionesPorKpi.TryGetValue(
                                 (
                                     perfilComponente.PerfilComponenteId,
                                     evaluacion.KpiId
                                 ),
                                 out var pesoPerfil) &&
                             pesoPerfil.HasValue)
                    {
                        pesoAplicado = pesoPerfil.Value;
                        fuentePeso = "Perfil";
                    }

                    if (!pesoAplicado.HasValue)
                    {
                        pesosValidos = false;
                    }
                }

                if (pesoAplicado.HasValue)
                    sumaPesos += pesoAplicado.Value;

                componenteVm.Kpis.Add(
                    new ConsolidacionKpiViewModel
                    {
                        EvaluacionKpiId =
                            evaluacion.EvaluacionKpiId,

                        KpiCodigo = kpi?.Codigo ?? "-",
                        KpiNombre = kpi?.Nombre ?? "KPI",

                        Cumplimiento =
                            evaluacion.PorcentajeCumplimiento,

                        PesoAplicado =
                            pesoAplicado.HasValue
                                ? Math.Round(
                                    pesoAplicado.Value,
                                    4,
                                    MidpointRounding.AwayFromZero)
                                : null,

                        FuentePeso = fuentePeso,
                        Estado = evaluacion.Estado.ToString()
                    });
            }

            if (!esPonderacionIgual)
            {
                if (!pesosValidos)
                {
                    componenteVm.Observacion =
                        "Faltan pesos para uno o más KPI de ponderación manual.";

                    problemas.Add(
                        $"El componente '{componenteVm.ComponenteNombre}' tiene KPI sin peso configurado.");
                }
                else if (Math.Abs(
                             sumaPesos - 100m) >
                         ToleranciaPeso)
                {
                    pesosValidos = false;

                    componenteVm.Observacion =
                        $"Los pesos de los KPI suman {sumaPesos:N2}% y deben sumar 100.00%.";

                    problemas.Add(
                        $"Los pesos de los KPI del componente '{componenteVm.ComponenteNombre}' suman {sumaPesos:N2}% y deben sumar 100.00%.");
                }
            }

            var cumplimientosValidos =
                evaluacionesComponente.All(x =>
                    x.PorcentajeCumplimiento.HasValue);

            if (todosAprobados &&
                !cumplimientosValidos)
            {
                componenteVm.Observacion =
                    "Existe al menos un KPI aprobado sin porcentaje de cumplimiento.";

                problemas.Add(
                    $"El componente '{componenteVm.ComponenteNombre}' tiene un KPI aprobado sin porcentaje de cumplimiento.");
            }

            if (todosAprobados &&
                pesosValidos &&
                cumplimientosValidos)
            {
                decimal resultadoComponente;

                if (esPonderacionIgual)
                {
                    resultadoComponente =
                        evaluacionesComponente
                            .Average(x =>
                                x.PorcentajeCumplimiento!.Value);
                }
                else
                {
                    resultadoComponente =
                        componenteVm.Kpis.Sum(x =>
                            x.Cumplimiento!.Value
                            *
                            x.PesoAplicado!.Value)
                        /
                        sumaPesos;
                }

                resultadoComponente =
                    Math.Round(
                        resultadoComponente,
                        4,
                        MidpointRounding.AwayFromZero);

                var aporte =
                    Math.Round(
                        resultadoComponente
                        *
                        perfilComponente.PesoPct
                        /
                        100m,
                        4,
                        MidpointRounding.AwayFromZero);

                componenteVm.ResultadoComponente =
                    resultadoComponente;

                componenteVm.AporteNotaFinal =
                    aporte;

                componenteVm.Completo = true;
                componenteVm.Observacion = null;
            }

            componentesVm.Add(componenteVm);
        }

        var totalKpis = evaluaciones.Count;
        var kpisAprobados =
            evaluaciones.Count(x =>
                EstadoEs(
                    x.Estado.ToString(),
                    "Aprobado"));

        var todosComponentesCompletos =
            perfilComponentes.Count > 0
            &&
            componentesVm.Count == perfilComponentes.Count
            &&
            componentesVm.All(x => x.Completo);

        var puedeCalcular =
            problemas.Count == 0
            &&
            totalKpis > 0
            &&
            kpisAprobados == totalKpis
            &&
            todosComponentesCompletos;

        decimal? notaProyectada = null;

        if (puedeCalcular)
        {
            notaProyectada =
                Math.Round(
                    componentesVm.Sum(x =>
                        x.AporteNotaFinal!.Value),
                    4,
                    MidpointRounding.AwayFromZero);
        }

        var consolidadaQuery =
            _context.EvaluacionesConsolidadas
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId ==
                        perfil.PerfilEvaluacionId
                    &&
                    x.PeriodoId == referencia.PeriodoId);

        if (referencia.EmpleadoId.HasValue)
        {
            var empleadoId = referencia.EmpleadoId.Value;
            consolidadaQuery =
                consolidadaQuery.Where(x =>
                    x.EmpleadoId == empleadoId);
        }
        else
        {
            var areaId = referencia.AreaId!.Value;
            consolidadaQuery =
                consolidadaQuery.Where(x =>
                    x.AreaId == areaId
                    &&
                    x.EmpleadoId == null);
        }

        var consolidada =
            await consolidadaQuery
                .FirstOrDefaultAsync(cancellationToken);

        var estadoConsolidacion =
            consolidada is null
                ? (puedeCalcular ? "Listo" : "Pendiente")
                : NormalizarEstadoConsolidado(
                    consolidada.Estado.ToString());

        // Una evaluación cerrada nunca debe mostrar posibilidad de recálculo.
        if (estadoConsolidacion == "Cerrada")
            puedeCalcular = false;

        return new ConsolidacionResultadoDetalleViewModel
        {
            EvaluacionKpiId = evaluacionKpiId,

            PerfilEvaluacionId = perfil.PerfilEvaluacionId,
            PeriodoId = referencia.PeriodoId,
            EmpleadoId = referencia.EmpleadoId,
            AreaId = referencia.AreaId,
            TipoSujeto = tipoSujeto,

            PerfilCodigo = perfil.Codigo,
            PerfilNombre = perfil.Nombre,

            SujetoCodigo = sujetoCodigo,
            SujetoNombre = sujetoNombre,

            PeriodoNombre = periodo.Nombre,
            Periodicidad = periodo.Periodicidad.ToString(),

            TotalKpis = totalKpis,
            KpisAprobados = kpisAprobados,

            PesoComponentesTotal = pesoComponentesTotal,

            EstadoConsolidacion = estadoConsolidacion,
            NotaFinal = consolidada?.NotaFinal,
            NotaProyectada = notaProyectada,

            PuedeCalcular = puedeCalcular,
            MensajeBloqueo =
                problemas.Count == 0
                    ? null
                    : string.Join(" ", problemas.Distinct()),

            Componentes = componentesVm
        };
    }

    private async Task<DatosOrganizativos?>
        ResolverDatosOrganizativosAsync(
            ConsolidacionResultadoDetalleViewModel model,
            CancellationToken cancellationToken)
    {
        if (model.EmpleadoId.HasValue)
        {
            var empleadoId = model.EmpleadoId.Value;

            var empleado =
                await _context.Empleados
                    .AsNoTracking()
                    .Where(x =>
                        x.EmpleadoId == empleadoId)
                    .Select(x => new
                    {
                        x.DireccionId,
                        x.AreaId
                    })
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (empleado is null)
                return null;

            var nivelId =
                await _context.PerfilesEvaluacion
                    .AsNoTracking()
                    .Where(x =>
                        x.PerfilEvaluacionId ==
                            model.PerfilEvaluacionId)
                    .Select(x =>
                        x.NivelOrganizacionalId)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (!nivelId.HasValue)
                return null;

            return new DatosOrganizativos
            {
                DireccionId = empleado.DireccionId,
                AreaId = empleado.AreaId,
                EmpleadoId = empleadoId,
                NivelOrganizacionalId = nivelId.Value
            };
        }

        if (model.AreaId.HasValue)
        {
            var areaId = model.AreaId.Value;

            var area =
                await _context.Areas
                    .AsNoTracking()
                    .Where(x =>
                        x.AreaId == areaId)
                    .Select(x => new
                    {
                        x.DireccionId
                    })
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (area is null)
                return null;

            return new DatosOrganizativos
            {
                DireccionId = area.DireccionId,
                AreaId = areaId,
                EmpleadoId = null,
                NivelOrganizacionalId = null
            };
        }

        return null;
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

    private static string ResolverEstadoBandeja(
        int totalKpis,
        int kpisAprobados,
        string? estadoConsolidado)
    {
        var normalizado =
            NormalizarEstadoConsolidado(
                estadoConsolidado);

        if (normalizado == "Cerrada")
            return "Cerrada";

        if (normalizado == "Calculada")
            return "Calculada";

        return totalKpis > 0 &&
               kpisAprobados == totalKpis
            ? "Listo"
            : "Pendiente";
    }

    private static string NormalizarEstadoConsolidado(
        string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return string.Empty;

        if (estado.Equals(
                "Cerrada",
                StringComparison.OrdinalIgnoreCase)
            ||
            estado.Equals(
                "Cerrado",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Cerrada";
        }

        if (estado.Equals(
                "Calculada",
                StringComparison.OrdinalIgnoreCase)
            ||
            estado.Equals(
                "Calculado",
                StringComparison.OrdinalIgnoreCase))
        {
            return "Calculada";
        }

        return estado;
    }

    private static string NormalizarEstadoFiltro(
        string? estado)
    {
        if (string.IsNullOrWhiteSpace(estado))
            return "Todos";

        return estado.Trim().ToLowerInvariant() switch
        {
            "pendiente" => "Pendiente",
            "listo" => "Pendiente",
            "calculada" => "Calculada",
            "calculado" => "Calculada",
            "cerrada" => "Cerrada",
            "cerrado" => "Cerrada",
            _ => "Todos"
        };
    }

    private static string BuildSubjectKey(
        int perfilEvaluacionId,
        int periodoId,
        int? empleadoId,
        int? areaId)
    {
        if (empleadoId.HasValue)
        {
            return $"{perfilEvaluacionId}|{periodoId}|E|{empleadoId.Value}";
        }

        return $"{perfilEvaluacionId}|{periodoId}|A|{areaId?.ToString() ?? "0"}";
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

        var names = Enum.GetNames(target);

        foreach (var candidate in candidates)
        {
            var match =
                names.FirstOrDefault(x =>
                    x.Equals(
                        candidate,
                        StringComparison.OrdinalIgnoreCase));

            if (match is null)
                continue;

            property.SetValue(
                entity,
                Enum.Parse(target, match));

            return true;
        }

        return false;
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

        var name =
            Enum.GetNames(target)
                .FirstOrDefault(x =>
                    x.Equals(
                        enumValue,
                        StringComparison.OrdinalIgnoreCase));

        if (name is null)
        {
            throw new InvalidOperationException(
                $"El valor '{enumValue}' no existe en el enum {target.Name}.");
        }

        property.SetValue(
            entity,
            Enum.Parse(target, name));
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

        if (target == typeof(DateTimeOffset))
        {
            property.SetValue(entity, value);
        }
        else if (target == typeof(DateTime))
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
        var property = entity.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);

        if (property is null || !property.CanWrite)
            return;

        if (!value.HasValue)
        {
            property.SetValue(entity, null);
            return;
        }

        var target = Nullable.GetUnderlyingType(property.PropertyType)
                     ?? property.PropertyType;

        if (target == typeof(DateTimeOffset))
            property.SetValue(entity, value.Value);
        else if (target == typeof(DateTime))
            property.SetValue(entity, value.Value.UtcDateTime);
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

        property.SetValue(entity, value);
    }

    private enum ResultadoConsolidacionAutomatica
    {
        NoEncontrada,
        NoLista,
        Cerrada,
        ErrorConfiguracion,
        Creada,
        Actualizada
    }

    private sealed class FilaAgrupacion
    {
        public int EvaluacionKpiId { get; init; }
        public int PerfilEvaluacionId { get; init; }
        public int PeriodoId { get; init; }
        public int? EmpleadoId { get; init; }
        public int? AreaId { get; init; }

        public string PerfilCodigo { get; init; } = string.Empty;
        public string PerfilNombre { get; init; } = string.Empty;
        public string PeriodoNombre { get; init; } = string.Empty;
        public string SujetoCodigo { get; init; } = string.Empty;
        public string SujetoNombre { get; init; } = string.Empty;
        public string EstadoKpi { get; init; } = string.Empty;
    }

    private sealed class DatosOrganizativos
    {
        public int DireccionId { get; init; }
        public int? AreaId { get; init; }
        public int? EmpleadoId { get; init; }
        public int? NivelOrganizacionalId { get; init; }
    }
    private async Task<bool> PuedeAccederEvaluacionAsync(
        int evaluacionKpiId,
        bool requiereEvaluar,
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
        {
            return requiereEvaluar
                ? await _userScope.CanEvaluateEmployeeAsync(evaluacion.EmpleadoId.Value, evaluacion.PeriodoId, cancellationToken)
                : await _userScope.CanAccessEmployeeAsync(evaluacion.EmpleadoId.Value, cancellationToken);
        }

        if (evaluacion.AreaId.HasValue)
            return await _userScope.CanAccessAreaAsync(evaluacion.AreaId.Value, cancellationToken);

        return false;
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

        var areasEmpleado = await _context.Empleados
            .AsNoTracking()
            .Where(x => empleadoIds.Contains(x.EmpleadoId))
            .Select(x => new { x.EmpleadoId, x.AreaId })
            .ToDictionaryAsync(x => x.EmpleadoId, cancellationToken);

        return evaluaciones.Where(x =>
        {
            if (x.EmpleadoId.HasValue)
                return areasEmpleado.TryGetValue(x.EmpleadoId.Value, out var emp) && emp.AreaId == scope.AreaId.Value;

            if (x.AreaId.HasValue)
                return x.AreaId.Value == scope.AreaId.Value;

            return false;
        }).ToList();
    }

}
