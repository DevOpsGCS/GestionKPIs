using System.Data;
using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.ViewModels.ResultadoAreas;
using GestionKPIs.Web.Models.ViewModels.Resultados;
using GestionKPIs.Web.Security;
using GestionKPIs.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ResultadoAreasController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public ResultadoAreasController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    // =========================================================
    // ÁREAS DISPONIBLES
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Index(
        int? esquemaId,
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var esquemas = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                _context.PerfilesEvaluacion.Any(p =>
                    p.EsquemaEvaluacionId == x.EsquemaEvaluacionId &&
                    p.Activo &&
                    p.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    p.NivelOrganizacionalId.HasValue))
            .OrderByDescending(x => x.VigenciaDesde)
            .ThenBy(x => x.Nombre)
            .Select(x => new ResultadoAreaEsquemaOptionViewModel
            {
                EsquemaEvaluacionId = x.EsquemaEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre
            })
            .ToListAsync(cancellationToken);

        if (esquemas.Count == 0)
        {
            return View(new ResultadoAreaIndexViewModel
            {
                Busqueda = q ?? string.Empty,
                Esquemas = esquemas
            });
        }

        if (!esquemaId.HasValue ||
            esquemas.All(x => x.EsquemaEvaluacionId != esquemaId.Value))
        {
            esquemaId = esquemas[0].EsquemaEvaluacionId;
        }

        var areasQuery = _context.Areas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo)
            .Select(x => new
            {
                x.AreaId,
                x.Codigo,
                x.Nombre,
                DireccionNombre = x.Direccion.Nombre,
                TotalEmpleados = _context.Empleados.Count(e =>
                    e.Activo && e.AreaId == x.AreaId)
            });

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal)
        {
            if (!scope.AreaId.HasValue) areasQuery = areasQuery.Where(x => false);
            else
            {
                var areaPermitidaId = scope.AreaId.Value;
                areasQuery = areasQuery.Where(x => x.AreaId == areaPermitidaId);
            }
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            areasQuery = areasQuery.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                x.DireccionNombre.Contains(q));
        }

        var total = await areasQuery.CountAsync(cancellationToken);
        var totalPaginas = total == 0
            ? 0
            : (int)Math.Ceiling(total / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var areas = await areasQuery
            .OrderBy(x => x.DireccionNombre)
            .ThenBy(x => x.Nombre)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var items = new List<ResultadoAreaListItemViewModel>();

        foreach (var area in areas)
        {
            var runtime = await CargarRuntimeAsync(
                esquemaId.Value,
                area.AreaId,
                cancellationToken);

            items.Add(new ResultadoAreaListItemViewModel
            {
                AreaId = area.AreaId,
                Codigo = area.Codigo,
                Nombre = area.Nombre,
                DireccionNombre = area.DireccionNombre,
                TotalEmpleados = area.TotalEmpleados,
                EmpleadosIncluidos = runtime?.Empleados.Count ?? 0,
                EmpleadosExcluidos = runtime?.EmpleadosExcluidos ?? area.TotalEmpleados,
                TotalPerfiles = runtime?.Perfiles.Count ?? 0,
                KpisArea = runtime?.Asignaciones
                    .GroupBy(x => new { x.ComponenteEvaluacionId, x.KpiId })
                    .Count() ?? 0
            });
        }

        return View(new ResultadoAreaIndexViewModel
        {
            EsquemaEvaluacionId = esquemaId,
            EsquemaNombre = esquemas
                .First(x => x.EsquemaEvaluacionId == esquemaId.Value)
                .Nombre,
            Busqueda = q ?? string.Empty,
            Esquemas = esquemas,
            Items = items,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = total
        });
    }

    // =========================================================
    // CAPTURA POR ÁREA
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        int esquemaId,
        int areaId,
        int? periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken)) return Forbid();

        var model = await ConstruirModeloAsync(
            esquemaId,
            areaId,
            periodoId,
            cancellationToken);

        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        ResultadoAreaConfigureViewModel posted,
        string operacion = "guardar",
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(posted.AreaId, cancellationToken)) return Forbid();

        if (!posted.PeriodoId.HasValue)
        {
            return RedirectToAction(nameof(Configure), new
            {
                esquemaId = posted.EsquemaEvaluacionId,
                areaId = posted.AreaId
            });
        }

        var model = await ConstruirModeloAsync(
            posted.EsquemaEvaluacionId,
            posted.AreaId,
            posted.PeriodoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        var postedByKey = (posted.Lineas ?? new())
            .GroupBy(x => Key(x.ComponenteEvaluacionId, x.KpiId))
            .ToDictionary(x => x.Key, x => x.First());

        foreach (var linea in model.Lineas)
        {
            if (!postedByKey.TryGetValue(
                    Key(linea.ComponenteEvaluacionId, linea.KpiId),
                    out var input))
            {
                continue;
            }

            linea.ResultadoIngresado = input.ResultadoIngresado;
            linea.ComentarioResponsable = input.ComentarioResponsable;
            linea.EscalaPorcentajeSeleccionado = input.EscalaPorcentajeSeleccionado;

            foreach (var variable in linea.Variables)
            {
                var postedVariable = input.Variables?
                    .FirstOrDefault(x => x.FormulaVariableId == variable.FormulaVariableId);

                if (postedVariable is not null)
                    variable.Valor = postedVariable.Valor;
            }

            foreach (var pregunta in linea.Preguntas)
            {
                var postedPregunta = input.Preguntas?
                    .FirstOrDefault(x => x.EncuestaPreguntaId == pregunta.EncuestaPreguntaId);

                if (postedPregunta is not null)
                    pregunta.PorcentajeSeleccionado = postedPregunta.PorcentajeSeleccionado;
            }
        }

        if (!model.PeriodoId.HasValue)
            return BadRequest("El período es obligatorio.");

        var periodoId = model.PeriodoId.Value;

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (periodo is null)
            return NotFound();

        if (!string.Equals(periodo.Estado.ToString(), "Abierto", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "El período está cerrado y no admite captura de resultados por área.");
        }

        var calculados = new Dictionary<string, decimal>();
        var hayCapturas = false;

        foreach (var linea in model.Lineas.Where(x => x.PuedeEditar))
        {
            if (!linea.KpiMetodoId.HasValue || !TieneCaptura(linea))
                continue;

            hayCapturas = true;

            try
            {
                var resultado = await CalcularResultadoLineaAsync(linea, cancellationToken);
                resultado = Math.Round(
                    resultado,
                    Math.Clamp(linea.Decimales, 0, 6),
                    MidpointRounding.AwayFromZero);

                calculados[Key(linea.ComponenteEvaluacionId, linea.KpiId)] = resultado;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"{linea.KpiCodigo} - {linea.KpiNombre}: {ex.Message}");
            }
        }

        if (!hayCapturas)
        {
            ModelState.AddModelError(
                string.Empty,
                "Ingrese por lo menos un resultado del área antes de guardar.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var runtime = await CargarRuntimeAsync(
            model.EsquemaEvaluacionId,
            model.AreaId,
            cancellationToken);

        if (runtime is null)
            return NotFound();

        var usuarioId = await ObtenerUsuarioActualIdAsync(cancellationToken);
        var kpisActualizados = 0;
        var evaluacionesActualizadas = 0;

        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        try
        {
            foreach (var linea in model.Lineas.Where(x => x.PuedeEditar))
            {
                var key = Key(linea.ComponenteEvaluacionId, linea.KpiId);
                if (!calculados.TryGetValue(key, out var resultado) ||
                    !linea.KpiMetodoId.HasValue)
                {
                    continue;
                }

                var objetivos = await ObtenerObjetivosLineaAsync(
                    runtime,
                    linea.ComponenteEvaluacionId,
                    linea.KpiId,
                    linea.PeriodoId,
                    cancellationToken);

                if (objetivos.Count != runtime.Empleados.Count)
                {
                    throw new InvalidOperationException(
                        $"El KPI {linea.KpiCodigo} ya no tiene cobertura completa en el área. " +
                        "Corrija primero la asignación por área.");
                }

                if (objetivos.Any(x => x.Meta is null))
                {
                    throw new InvalidOperationException(
                        $"El KPI {linea.KpiCodigo} no tiene meta para todos los empleados del área.");
                }

                if (objetivos.Any(x =>
                    x.Evaluacion is not null &&
                    EsEstadoAprobado(x.Evaluacion.Estado.ToString())))
                {
                    throw new InvalidOperationException(
                        $"El KPI {linea.KpiCodigo} tiene resultados aprobados. " +
                        "Primero utiliza 'Enviar a borrador' desde Consolidación de resultados.");
                }

                var plantilla = await SeleccionarPlantillaAreaAsync(
                    objetivos,
                    linea.TipoMetodo,
                    cancellationToken);

                if (plantilla is not null &&
                    await CapturaSinCambiosAsync(
                        plantilla,
                        linea,
                        resultado,
                        cancellationToken))
                {
                    continue;
                }

                kpisActualizados++;

                foreach (var objetivo in objetivos)
                {
                    if (objetivo.Meta is null)
                        continue;

                    var evaluacion = objetivo.Evaluacion;
                    if (evaluacion is not null &&
                        !EsEstadoActualizableArea(evaluacion.Estado.ToString()))
                    {
                        throw new InvalidOperationException(
                            $"La evaluación de {linea.KpiCodigo} para {objetivo.EmpleadoNombre} " +
                            $"está en estado {evaluacion.Estado} y no puede modificarse.");
                    }

                    var cumplimiento = KpiResultadoCalculator.CalcularCumplimiento(
                        objetivo.Meta.TipoComparacion.ToString(),
                        resultado,
                        objetivo.Meta.ValorObjetivo,
                        objetivo.Meta.ValorMinimo,
                        objetivo.Meta.ValorMaximo);

                    if (evaluacion is null)
                    {
                        evaluacion = new EvaluacionKpi
                        {
                            PerfilComponenteId = objetivo.PerfilComponenteId,
                            KpiId = linea.KpiId,
                            TipoSujeto = TipoSujetoMedicion.Empleado,
                            AreaId = null,
                            EmpleadoId = objetivo.EmpleadoId,
                            KpiSujetoMedicionId = objetivo.KpiSujetoMedicionId,
                            PeriodoId = linea.PeriodoId,
                            KpiMetodoId = linea.KpiMetodoId.Value,
                            KpiMetaId = objetivo.Meta.KpiMetaId,
                            ResponsableUsuarioId = usuarioId
                        };

                        SetEnumProperty(evaluacion, "Estado", "Borrador");
                        SetAuditCreation(evaluacion);
                        _context.EvaluacionesKPIs.Add(evaluacion);
                    }
                    else
                    {
                        var estadoAnterior = evaluacion.Estado.ToString();
                        evaluacion.KpiSujetoMedicionId = objetivo.KpiSujetoMedicionId;
                        evaluacion.KpiMetodoId = linea.KpiMetodoId.Value;
                        evaluacion.KpiMetaId = objetivo.Meta.KpiMetaId;
                        evaluacion.ResponsableUsuarioId = usuarioId;

                        if (EsEstadoRevision(estadoAnterior))
                        {
                            SetEnumProperty(evaluacion, "Estado", "DevueltoCorreccion");
                            evaluacion.AprobadoPorUsuarioId = null;
                            SetNullableDatePropertyIfExists(evaluacion, "FechaAprobacion", null);
                        }
                        else if (EsEstadoDevuelto(estadoAnterior))
                        {
                            SetEnumProperty(evaluacion, "Estado", "Borrador");
                            evaluacion.EnviadoPorUsuarioId = null;
                            evaluacion.AprobadoPorUsuarioId = null;
                            SetNullableDatePropertyIfExists(evaluacion, "FechaEnvio", null);
                            SetNullableDatePropertyIfExists(evaluacion, "FechaAprobacion", null);
                        }

                        SetAuditModification(evaluacion);
                    }

                    evaluacion.ResultadoCalculado = resultado;
                    evaluacion.PorcentajeCumplimiento = cumplimiento;
                    evaluacion.ComentarioResponsable =
                        string.IsNullOrWhiteSpace(linea.ComentarioResponsable)
                            ? null
                            : linea.ComentarioResponsable.Trim();

                    await _context.SaveChangesAsync(cancellationToken);

                    await ReemplazarDetalleMetodoAsync(
                        evaluacion.EvaluacionKpiId,
                        linea,
                        usuarioId,
                        cancellationToken);

                    evaluacionesActualizadas++;
                }
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch (InvalidOperationException ex)
        {
            await transaction.RollbackAsync(cancellationToken);
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        var guardarYEnviar = string.Equals(
            operacion,
            "guardar-enviar",
            StringComparison.OrdinalIgnoreCase);

        if (guardarYEnviar)
        {
            var envio = await EnviarAreaARevisionAsync(
                runtime,
                periodoId,
                usuarioId,
                cancellationToken);

            if (!envio.Ok)
            {
                SetUiMessage(
                    "warning",
                    envio.Titulo,
                    $"Los resultados del área fueron guardados. {envio.Mensaje}");
            }
            else
            {
                SetUiMessage(
                    "success",
                    "Área enviada a revisión",
                    $"Se actualizaron {kpisActualizados} KPI en {evaluacionesActualizadas} evaluación(es) y " +
                    $"{envio.Cantidad} resultado(s) fueron enviados a revisión.");
            }
        }
        else
        {
            SetUiMessage(
                "success",
                "Resultados por área guardados",
                $"Se actualizaron {kpisActualizados} KPI en {evaluacionesActualizadas} evaluación(es). " +
                "Los resultados modificados que estaban en revisión fueron devueltos a corrección.");
        }

        return RedirectToAction(nameof(Configure), new
        {
            esquemaId = model.EsquemaEvaluacionId,
            areaId = model.AreaId,
            periodoId = model.PeriodoId
        });
    }

    // =========================================================
    // CONSTRUCCIÓN DEL MODELO
    // =========================================================

    private async Task<ResultadoAreaConfigureViewModel?> ConstruirModeloAsync(
        int esquemaId,
        int areaId,
        int? periodoId,
        CancellationToken cancellationToken)
    {
        var runtime = await CargarRuntimeAsync(esquemaId, areaId, cancellationToken);
        if (runtime is null)
            return null;

        var model = new ResultadoAreaConfigureViewModel
        {
            EsquemaEvaluacionId = runtime.EsquemaEvaluacionId,
            AreaId = runtime.AreaId,
            EsquemaCodigo = runtime.EsquemaCodigo,
            EsquemaNombre = runtime.EsquemaNombre,
            AreaCodigo = runtime.AreaCodigo,
            AreaNombre = runtime.AreaNombre,
            DireccionNombre = runtime.DireccionNombre,
            TotalEmpleados = runtime.TotalEmpleados,
            EmpleadosIncluidos = runtime.Empleados.Count,
            EmpleadosExcluidos = runtime.EmpleadosExcluidos,
            Perfiles = runtime.Perfiles
                .OrderBy(x => x.Codigo)
                .Select(x => new ResultadoAreaPerfilViewModel
                {
                    PerfilEvaluacionId = x.PerfilEvaluacionId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre,
                    NivelNombre = x.NivelNombre,
                    TotalEmpleados = x.TotalEmpleados
                })
                .ToList()
        };

        if (runtime.Empleados.Count == 0 || runtime.Asignaciones.Count == 0)
            return model;

        var kpiIds = runtime.Asignaciones
            .Select(x => x.KpiId)
            .Distinct()
            .ToArray();

        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x => x.Activo && kpiIds.Contains(x.KpiId))
            .ToDictionaryAsync(x => x.KpiId, cancellationToken);

        if (kpis.Count == 0)
            return model;

        var periodicidades = kpis.Values
            .Select(x => x.Periodicidad)
            .Distinct()
            .ToArray();

        var fin = runtime.EsquemaVigenciaHasta ?? new DateOnly(9999, 12, 31);

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(x.Periodicidad) &&
                x.FechaInicio >= runtime.EsquemaVigenciaDesde &&
                x.FechaFin <= fin)
            .OrderBy(x => x.FechaInicio)
            .ThenBy(x => x.NumeroPeriodo)
            .ToListAsync(cancellationToken);

        model.Periodos = periodos
            .Select(x => new ResultadoPeriodoOpcionViewModel
            {
                PeriodoId = x.PeriodoId,
                Nombre = x.Nombre,
                Periodicidad = x.Periodicidad.ToString(),
                Estado = x.Estado.ToString(),
                FechaInicio = x.FechaInicio,
                FechaFin = x.FechaFin
            })
            .ToList();

        if (model.Periodos.Count == 0)
            return model;

        var selectedId = periodoId.HasValue &&
                         model.Periodos.Any(x => x.PeriodoId == periodoId.Value)
            ? periodoId.Value
            : model.Periodos
                .OrderByDescending(x => x.Estado == "Abierto")
                .ThenBy(x => x.FechaInicio)
                .First()
                .PeriodoId;

        model.PeriodoId = selectedId;
        var selectedPeriodo = periodos.First(x => x.PeriodoId == selectedId);
        model.PeriodoNombre = selectedPeriodo.Nombre;
        model.EstadoPeriodo = selectedPeriodo.Estado.ToString();

        var alcanceActual = await _userScope.GetCurrentAsync(cancellationToken);
        if (!selectedPeriodo.PermiteAutoevaluacion && alcanceActual.EmpleadoId.HasValue)
        {
            var propio = alcanceActual.EmpleadoId.Value;
            runtime.Empleados.RemoveAll(x => x.EmpleadoId == propio);
            runtime.Asignaciones.RemoveAll(x => x.EmpleadoId == propio);
            runtime.EmpleadosExcluidos = runtime.TotalEmpleados - runtime.Empleados.Count;
            runtime.Perfiles = runtime.Empleados
                .GroupBy(x => new { x.PerfilEvaluacionId, x.PerfilCodigo, x.PerfilNombre, x.NivelNombre })
                .Select(x => new PerfilRuntime
                {
                    PerfilEvaluacionId = x.Key.PerfilEvaluacionId,
                    Codigo = x.Key.PerfilCodigo,
                    Nombre = x.Key.PerfilNombre,
                    NivelNombre = x.Key.NivelNombre,
                    TotalEmpleados = x.Count()
                }).ToList();
            model.EmpleadosIncluidos = runtime.Empleados.Count;
            model.EmpleadosExcluidos = runtime.EmpleadosExcluidos;
        }

        var grupos = runtime.Asignaciones
            .GroupBy(x => new { x.ComponenteEvaluacionId, x.KpiId })
            .OrderBy(x => x.Min(y => y.ComponenteOrden))
            .ThenBy(x => x.Key.KpiId)
            .ToList();

        foreach (var grupo in grupos)
        {
            if (!kpis.TryGetValue(grupo.Key.KpiId, out var kpi) ||
                !kpi.Periodicidad.Equals(selectedPeriodo.Periodicidad))
            {
                continue;
            }

            var metodo = await _context.KPIsMetodos
                .AsNoTracking()
                .Where(x =>
                    x.KpiId == kpi.KpiId &&
                    x.Activo &&
                    x.VigenciaDesde <= selectedPeriodo.FechaFin &&
                    (x.VigenciaHasta == null || x.VigenciaHasta >= selectedPeriodo.FechaInicio))
                .OrderByDescending(x => x.Version)
                .FirstOrDefaultAsync(cancellationToken);

            var objetivos = await ObtenerObjetivosLineaAsync(
                runtime,
                grupo.Key.ComponenteEvaluacionId,
                grupo.Key.KpiId,
                selectedId,
                cancellationToken);

            var conAsignacion = objetivos.Count;
            var conMeta = objetivos.Count(x => x.Meta is not null);
            var evaluaciones = objetivos.Where(x => x.Evaluacion is not null).ToList();
            var aprobadas = evaluaciones.Count(x => EsEstadoAprobado(x.Evaluacion!.Estado.ToString()));
            var enRevision = evaluaciones.Count(x => EsEstadoRevision(x.Evaluacion!.Estado.ToString()));
            var bloqueadas = evaluaciones.Count(x =>
                !EsEstadoActualizableArea(x.Evaluacion!.Estado.ToString()) &&
                !EsEstadoAprobado(x.Evaluacion.Estado.ToString()));

            var plantilla = metodo is null
                ? null
                : await SeleccionarPlantillaAreaAsync(
                    objetivos,
                    metodo.TipoMetodo.ToString(),
                    cancellationToken);

            var metas = objetivos
                .Where(x => x.Meta is not null)
                .Select(x => x.Meta!)
                .ToList();

            var linea = new ResultadoAreaLineaViewModel
            {
                ComponenteEvaluacionId = grupo.Key.ComponenteEvaluacionId,
                KpiId = kpi.KpiId,
                PeriodoId = selectedId,
                KpiMetodoId = metodo?.KpiMetodoId,
                KpiCodigo = kpi.Codigo,
                KpiNombre = kpi.Nombre,
                InstruccionesCaptura = kpi.InstruccionesCaptura ?? string.Empty,
                MetodoNombre = metodo?.Nombre ?? "Sin método",
                TipoMetodo = metodo?.TipoMetodo.ToString() ?? string.Empty,
                UnidadResultado = metodo?.UnidadResultado ?? string.Empty,
                Decimales = metodo?.Decimales ?? 2,
                MetaTexto = FormatearMetasArea(metas),
                EmpleadosObjetivo = runtime.Empleados.Count,
                EmpleadosConAsignacion = conAsignacion,
                EmpleadosConMeta = conMeta,
                EvaluacionesExistentes = evaluaciones.Count,
                EvaluacionesEnRevision = enRevision,
                EvaluacionesAprobadas = aprobadas,
                EvaluacionesBloqueadas = bloqueadas,
                ResultadoAreaActual = plantilla?.ResultadoCalculado,
                ComentarioResponsable = plantilla?.ComentarioResponsable
            };

            linea.EstadoArea = aprobadas > 0
                ? "Aprobado"
                : evaluaciones.Count == 0
                    ? "Pendiente"
                    : evaluaciones.Count < runtime.Empleados.Count
                        ? "Parcial"
                        : plantilla is not null
                            ? "Uniforme"
                            : "Diferente";

            var periodoAbierto = string.Equals(
                selectedPeriodo.Estado.ToString(),
                "Abierto",
                StringComparison.OrdinalIgnoreCase);

            linea.PuedeEditar =
                periodoAbierto &&
                metodo is not null &&
                runtime.Empleados.Count > 0 &&
                conAsignacion == runtime.Empleados.Count &&
                conMeta == runtime.Empleados.Count &&
                aprobadas == 0 &&
                bloqueadas == 0;

            if (!periodoAbierto)
                linea.MensajeBloqueo = "El período está cerrado.";
            else if (conAsignacion != runtime.Empleados.Count)
                linea.MensajeBloqueo = $"Cobertura incompleta: {conAsignacion} de {runtime.Empleados.Count} empleados tienen este KPI.";
            else if (conMeta != runtime.Empleados.Count)
                linea.MensajeBloqueo = $"Faltan metas para {runtime.Empleados.Count - conMeta} empleado(s).";
            else if (metodo is null)
                linea.MensajeBloqueo = "El KPI no tiene un método de medición activo para este período.";
            else if (aprobadas > 0)
                linea.MensajeBloqueo = $"{aprobadas} evaluación(es) ya están aprobadas. Primero utiliza 'Enviar a borrador' desde Consolidación.";
            else if (bloqueadas > 0)
                linea.MensajeBloqueo = $"{bloqueadas} evaluación(es) están en un estado que no permite actualización masiva.";

            if (metodo is not null)
            {
                await CargarDetalleMetodoAsync(
                    linea,
                    metodo,
                    plantilla,
                    cancellationToken);
            }

            var pcReferencia = runtime.PerfilesComponentes
                .FirstOrDefault(x => x.ComponenteEvaluacionId == grupo.Key.ComponenteEvaluacionId);

            var componente = model.Componentes.FirstOrDefault(x =>
                x.ComponenteEvaluacionId == grupo.Key.ComponenteEvaluacionId);

            if (componente is null)
            {
                componente = new ResultadoAreaComponenteViewModel
                {
                    ComponenteEvaluacionId = grupo.Key.ComponenteEvaluacionId,
                    Codigo = pcReferencia?.ComponenteCodigo ?? string.Empty,
                    Nombre = pcReferencia?.ComponenteNombre ?? $"Componente {grupo.Key.ComponenteEvaluacionId}"
                };
                model.Componentes.Add(componente);
            }

            var index = model.Lineas.Count;
            model.Lineas.Add(linea);
            componente.IndicesLineas.Add(index);
        }

        return model;
    }

    // =========================================================
    // RUNTIME ÁREA / PERFIL
    // =========================================================

    private async Task<AreaRuntime?> CargarRuntimeAsync(
        int esquemaId,
        int areaId,
        CancellationToken cancellationToken)
    {
        var esquema = await _context.EsquemasEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EsquemaEvaluacionId == esquemaId, cancellationToken);

        var area = await _context.Areas
            .AsNoTracking()
            .Where(x => x.AreaId == areaId)
            .Select(x => new
            {
                x.AreaId,
                x.Codigo,
                x.Nombre,
                DireccionNombre = x.Direccion.Nombre
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (esquema is null || area is null)
            return null;

        var empleadosBase = await _context.Empleados
            .AsNoTracking()
            .Where(x => x.Activo && x.AreaId == areaId)
            .Select(x => new
            {
                x.EmpleadoId,
                x.Codigo,
                Nombre = x.NombreCompleto
            })
            .OrderBy(x => x.Codigo)
            .ToListAsync(cancellationToken);

        var empleadoIds = empleadosBase.Select(x => x.EmpleadoId).ToArray();
        var fin = esquema.VigenciaHasta ?? new DateOnly(9999, 12, 31);

        var niveles = empleadoIds.Length == 0
            ? new List<EmpleadoNivelRuntime>()
            : await _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId) &&
                    x.Activo &&
                    x.VigenciaDesde <= fin &&
                    (x.VigenciaHasta == null || x.VigenciaHasta >= esquema.VigenciaDesde))
                .Select(x => new EmpleadoNivelRuntime
                {
                    EmpleadoId = x.EmpleadoId,
                    NivelOrganizacionalId = x.NivelOrganizacionalId,
                    VigenciaDesde = x.VigenciaDesde
                })
                .ToListAsync(cancellationToken);

        var nivelPorEmpleado = niveles
            .GroupBy(x => x.EmpleadoId)
            .ToDictionary(
                x => x.Key,
                x => x.OrderByDescending(y => y.VigenciaDesde).First().NivelOrganizacionalId);

        var perfilesDb = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .Where(x =>
                x.EsquemaEvaluacionId == esquemaId &&
                x.Activo &&
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.NivelOrganizacionalId.HasValue)
            .ToListAsync(cancellationToken);

        var perfilesPorNivel = perfilesDb
            .GroupBy(x => x.NivelOrganizacionalId!.Value)
            .ToDictionary(x => x.Key, x => x.ToList());

        var nivelIds = perfilesDb
            .Where(x => x.NivelOrganizacionalId.HasValue)
            .Select(x => x.NivelOrganizacionalId!.Value)
            .Distinct()
            .ToArray();

        var nombresNivel = await _context.NivelesOrganizacionales
            .AsNoTracking()
            .Where(x => nivelIds.Contains(x.NivelOrganizacionalId))
            .ToDictionaryAsync(x => x.NivelOrganizacionalId, x => x.Nombre, cancellationToken);

        var empleados = new List<EmpleadoRuntime>();

        foreach (var empleado in empleadosBase)
        {
            if (!nivelPorEmpleado.TryGetValue(empleado.EmpleadoId, out var nivelId) ||
                !perfilesPorNivel.TryGetValue(nivelId, out var perfilesNivel) ||
                perfilesNivel.Count != 1)
            {
                continue;
            }

            var perfil = perfilesNivel[0];
            empleados.Add(new EmpleadoRuntime
            {
                EmpleadoId = empleado.EmpleadoId,
                Codigo = empleado.Codigo,
                Nombre = empleado.Nombre,
                NivelOrganizacionalId = nivelId,
                NivelNombre = nombresNivel.TryGetValue(nivelId, out var nn) ? nn : $"Nivel {nivelId}",
                PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                PerfilCodigo = perfil.Codigo,
                PerfilNombre = perfil.Nombre
            });
        }

        var perfilIds = empleados
            .Select(x => x.PerfilEvaluacionId)
            .Distinct()
            .ToArray();

        var componentesDb = perfilIds.Length == 0
            ? new List<PerfilComponente>()
            : await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x => perfilIds.Contains(x.PerfilEvaluacionId) && x.Activo)
                .ToListAsync(cancellationToken);

        var componenteCatalogoIds = componentesDb
            .Select(x => x.ComponenteEvaluacionId)
            .Distinct()
            .ToArray();

        var componentesCatalogo = await _context.ComponentesEvaluacion
            .AsNoTracking()
            .Where(x => componenteCatalogoIds.Contains(x.ComponenteEvaluacionId))
            .ToDictionaryAsync(x => x.ComponenteEvaluacionId, cancellationToken);

        var perfilesComponentes = componentesDb
            .Select(x => new PerfilComponenteRuntime
            {
                PerfilComponenteId = x.PerfilComponenteId,
                PerfilEvaluacionId = x.PerfilEvaluacionId,
                ComponenteEvaluacionId = x.ComponenteEvaluacionId,
                ComponenteCodigo = componentesCatalogo.TryGetValue(x.ComponenteEvaluacionId, out var c) ? c.Codigo : string.Empty,
                ComponenteNombre = componentesCatalogo.TryGetValue(x.ComponenteEvaluacionId, out c) ? c.Nombre : $"Componente {x.ComponenteEvaluacionId}",
                Orden = x.Orden
            })
            .ToList();

        var pcIds = perfilesComponentes
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .ToArray();

        var elegiblesIds = empleados.Select(x => x.EmpleadoId).ToArray();

        var asignacionesDb = elegiblesIds.Length == 0 || pcIds.Length == 0
            ? new List<KpiSujetoMedicion>()
            : await _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    elegiblesIds.Contains(x.EmpleadoId.Value) &&
                    x.PerfilComponenteId.HasValue &&
                    pcIds.Contains(x.PerfilComponenteId.Value) &&
                    x.VigenciaDesde <= fin &&
                    (x.VigenciaHasta == null || x.VigenciaHasta >= esquema.VigenciaDesde))
                .ToListAsync(cancellationToken);

        var pcById = perfilesComponentes.ToDictionary(x => x.PerfilComponenteId);

        var asignaciones = asignacionesDb
            .Where(x => x.EmpleadoId.HasValue && x.PerfilComponenteId.HasValue)
            .GroupBy(x => new
            {
                EmpleadoId = x.EmpleadoId!.Value,
                PerfilComponenteId = x.PerfilComponenteId!.Value,
                x.KpiId
            })
            .Select(x => x.OrderByDescending(y => y.VigenciaDesde).First())
            .Where(x => pcById.ContainsKey(x.PerfilComponenteId!.Value))
            .Select(x =>
            {
                var pc = pcById[x.PerfilComponenteId!.Value];
                return new AsignacionRuntime
                {
                    KpiSujetoMedicionId = x.KpiSujetoMedicionId,
                    EmpleadoId = x.EmpleadoId!.Value,
                    PerfilComponenteId = x.PerfilComponenteId!.Value,
                    PerfilEvaluacionId = pc.PerfilEvaluacionId,
                    ComponenteEvaluacionId = pc.ComponenteEvaluacionId,
                    ComponenteOrden = pc.Orden,
                    KpiId = x.KpiId,
                    VigenciaDesde = x.VigenciaDesde
                };
            })
            .ToList();

        var perfiles = empleados
            .GroupBy(x => new
            {
                x.PerfilEvaluacionId,
                x.PerfilCodigo,
                x.PerfilNombre,
                x.NivelNombre
            })
            .Select(x => new PerfilRuntime
            {
                PerfilEvaluacionId = x.Key.PerfilEvaluacionId,
                Codigo = x.Key.PerfilCodigo,
                Nombre = x.Key.PerfilNombre,
                NivelNombre = x.Key.NivelNombre,
                TotalEmpleados = x.Count()
            })
            .ToList();

        return new AreaRuntime
        {
            EsquemaEvaluacionId = esquema.EsquemaEvaluacionId,
            EsquemaCodigo = esquema.Codigo,
            EsquemaNombre = esquema.Nombre,
            EsquemaVigenciaDesde = esquema.VigenciaDesde,
            EsquemaVigenciaHasta = esquema.VigenciaHasta,
            AreaId = area.AreaId,
            AreaCodigo = area.Codigo,
            AreaNombre = area.Nombre,
            DireccionNombre = area.DireccionNombre,
            TotalEmpleados = empleadosBase.Count,
            EmpleadosExcluidos = empleadosBase.Count - empleados.Count,
            Empleados = empleados,
            Perfiles = perfiles,
            PerfilesComponentes = perfilesComponentes,
            Asignaciones = asignaciones
        };
    }

    private async Task<List<AreaTarget>> ObtenerObjetivosLineaAsync(
        AreaRuntime runtime,
        int componenteEvaluacionId,
        int kpiId,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var asignaciones = runtime.Asignaciones
            .Where(x =>
                x.ComponenteEvaluacionId == componenteEvaluacionId &&
                x.KpiId == kpiId)
            .GroupBy(x => x.EmpleadoId)
            .Select(x => x.OrderByDescending(y => y.VigenciaDesde).First())
            .ToList();

        if (asignaciones.Count == 0)
            return new();

        var empleadoIds = asignaciones.Select(x => x.EmpleadoId).Distinct().ToArray();
        var pcIds = asignaciones.Select(x => x.PerfilComponenteId).Distinct().ToArray();

        var metas = await _context.KPIsMetas
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId.HasValue &&
                empleadoIds.Contains(x.EmpleadoId.Value) &&
                x.PerfilComponenteId.HasValue &&
                pcIds.Contains(x.PerfilComponenteId.Value) &&
                x.KpiId == kpiId &&
                x.PeriodoId == periodoId)
            .ToListAsync(cancellationToken);

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId.HasValue &&
                empleadoIds.Contains(x.EmpleadoId.Value) &&
                pcIds.Contains(x.PerfilComponenteId) &&
                x.KpiId == kpiId &&
                x.PeriodoId == periodoId)
            .ToListAsync(cancellationToken);

        var empleadosById = runtime.Empleados.ToDictionary(x => x.EmpleadoId);
        var result = new List<AreaTarget>();

        foreach (var asignacion in asignaciones)
        {
            if (!empleadosById.TryGetValue(asignacion.EmpleadoId, out var empleado))
                continue;

            var meta = metas
                .Where(x =>
                    x.EmpleadoId == asignacion.EmpleadoId &&
                    x.PerfilComponenteId == asignacion.PerfilComponenteId)
                .OrderByDescending(x => x.Version)
                .FirstOrDefault();

            var evaluacion = evaluaciones
                .FirstOrDefault(x =>
                    x.EmpleadoId == asignacion.EmpleadoId &&
                    x.PerfilComponenteId == asignacion.PerfilComponenteId);

            result.Add(new AreaTarget
            {
                EmpleadoId = empleado.EmpleadoId,
                EmpleadoCodigo = empleado.Codigo,
                EmpleadoNombre = empleado.Nombre,
                PerfilEvaluacionId = empleado.PerfilEvaluacionId,
                PerfilComponenteId = asignacion.PerfilComponenteId,
                KpiSujetoMedicionId = asignacion.KpiSujetoMedicionId,
                Meta = meta,
                Evaluacion = evaluacion
            });
        }

        return result;
    }

    // =========================================================
    // MÉTODOS DE CAPTURA
    // =========================================================

    private async Task CargarDetalleMetodoAsync(
        ResultadoAreaLineaViewModel linea,
        KpiMetodo metodo,
        EvaluacionKpi? plantilla,
        CancellationToken cancellationToken)
    {
        if (linea.EsEncuestaOChecklist || linea.EsEscala)
        {
            linea.EscalaOpciones = await CargarOpcionesEscalaAsync(
                metodo.KpiMetodoId,
                cancellationToken);
        }

        if (linea.EsFormula)
        {
            var variables = await _context.FormulaVariables
                .AsNoTracking()
                .Where(x => x.KpiMetodoId == metodo.KpiMetodoId)
                .OrderBy(x => x.Orden)
                .ToListAsync(cancellationToken);

            var valores = new Dictionary<int, decimal>();
            if (plantilla is not null)
            {
                valores = await _context.FormulaValores
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                    .ToDictionaryAsync(x => x.FormulaVariableId, x => x.ValorNumero, cancellationToken);
            }

            linea.Variables = variables
                .Select(x => new ResultadoFormulaVariableViewModel
                {
                    FormulaVariableId = x.FormulaVariableId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre,
                    Descripcion = x.Descripcion ?? string.Empty,
                    TipoDato = x.TipoDato.ToString(),
                    ValorMinimo = x.ValorMinimo,
                    ValorMaximo = x.ValorMaximo,
                    Valor = valores.TryGetValue(x.FormulaVariableId, out var valor) ? valor : null
                })
                .ToList();
        }
        else if (linea.EsEncuestaOChecklist)
        {
            var preguntas = await _context.EncuestaPreguntas
                .AsNoTracking()
                .Where(x => x.KpiMetodoId == metodo.KpiMetodoId)
                .OrderBy(x => x.Orden)
                .ToListAsync(cancellationToken);

            var respuestas = new Dictionary<int, decimal>();
            if (plantilla is not null)
            {
                respuestas = await _context.EncuestaRespuestas
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                    .ToDictionaryAsync(x => x.EncuestaPreguntaId, x => x.ValorRespuesta, cancellationToken);
            }

            linea.Preguntas = preguntas
                .Select(x => new ResultadoPreguntaViewModel
                {
                    EncuestaPreguntaId = x.EncuestaPreguntaId,
                    Pregunta = x.Pregunta,
                    PesoPct = x.PesoPct,
                    PorcentajeSeleccionado = respuestas.TryGetValue(x.EncuestaPreguntaId, out var respuesta)
                        ? respuesta
                        : null
                })
                .ToList();
        }
        else if (linea.EsEscala && plantilla?.ResultadoCalculado is decimal escala)
        {
            linea.EscalaPorcentajeSeleccionado = escala;
        }
        else if (linea.EsManual && plantilla?.ResultadoCalculado is decimal manual)
        {
            linea.ResultadoIngresado = manual;
        }
    }

    private async Task<decimal> CalcularResultadoLineaAsync(
        ResultadoAreaLineaViewModel linea,
        CancellationToken cancellationToken)
    {
        if (linea.EsFormula)
        {
            if (!linea.Variables.Any())
                throw new InvalidOperationException("El método no tiene variables configuradas.");

            foreach (var variable in linea.Variables)
            {
                if (!variable.Valor.HasValue)
                    throw new InvalidOperationException($"Debe ingresar un valor para {variable.Nombre}.");

                if (variable.ValorMinimo.HasValue && variable.Valor.Value < variable.ValorMinimo.Value)
                    throw new InvalidOperationException($"{variable.Nombre} no puede ser menor que {variable.ValorMinimo.Value:N2}.");

                if (variable.ValorMaximo.HasValue && variable.Valor.Value > variable.ValorMaximo.Value)
                    throw new InvalidOperationException($"{variable.Nombre} no puede ser mayor que {variable.ValorMaximo.Value:N2}.");
            }

            var metodo = await _context.KPIsMetodos
                .AsNoTracking()
                .FirstAsync(x => x.KpiMetodoId == linea.KpiMetodoId!.Value, cancellationToken);

            var values = linea.Variables.ToDictionary(
                x => x.Codigo,
                x => x.Valor!.Value,
                StringComparer.OrdinalIgnoreCase);

            return KpiResultadoCalculator.EvaluarFormula(
                metodo.FormulaExpresion ?? string.Empty,
                values);
        }

        if (linea.EsEncuestaOChecklist)
        {
            if (!linea.Preguntas.Any())
                throw new InvalidOperationException("El método no tiene preguntas configuradas.");

            if (linea.Preguntas.Any(x => !x.PorcentajeSeleccionado.HasValue))
                throw new InvalidOperationException("Debe responder todas las preguntas.");

            var sumaPesos = linea.Preguntas
                .Where(x => x.PesoPct.HasValue)
                .Sum(x => x.PesoPct!.Value);

            if (sumaPesos > 100.0001m)
                throw new InvalidOperationException("La suma de pesos de las preguntas supera 100%.");

            decimal total = 0m;
            foreach (var pregunta in linea.Preguntas)
            {
                total += pregunta.PorcentajeSeleccionado!.Value *
                         CalcularPesoPregunta(linea.Preguntas, pregunta) / 100m;
            }

            return total;
        }

        if (linea.EsEscala)
        {
            if (!linea.EscalaPorcentajeSeleccionado.HasValue)
                throw new InvalidOperationException("Debe seleccionar una opción de la escala.");

            return linea.EscalaPorcentajeSeleccionado.Value;
        }

        if (!linea.ResultadoIngresado.HasValue)
            throw new InvalidOperationException("Debe ingresar el resultado obtenido.");

        return linea.ResultadoIngresado.Value;
    }

    private async Task ReemplazarDetalleMetodoAsync(
        int evaluacionKpiId,
        ResultadoAreaLineaViewModel linea,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var formulaAnteriores = await _context.FormulaValores
            .Where(x => x.EvaluacionKpiId == evaluacionKpiId)
            .ToListAsync(cancellationToken);

        if (formulaAnteriores.Count > 0)
            _context.FormulaValores.RemoveRange(formulaAnteriores);

        var respuestasAnteriores = await _context.EncuestaRespuestas
            .Where(x => x.EvaluacionKpiId == evaluacionKpiId)
            .ToListAsync(cancellationToken);

        if (respuestasAnteriores.Count > 0)
            _context.EncuestaRespuestas.RemoveRange(respuestasAnteriores);

        if (formulaAnteriores.Count > 0 || respuestasAnteriores.Count > 0)
            await _context.SaveChangesAsync(cancellationToken);

        if (linea.EsFormula)
        {
            foreach (var variable in linea.Variables.Where(x => x.Valor.HasValue))
            {
                var valor = new FormulaValor
                {
                    EvaluacionKpiId = evaluacionKpiId,
                    FormulaVariableId = variable.FormulaVariableId,
                    ValorNumero = variable.Valor!.Value
                };

                SetPropertyIfExists(valor, "UsuarioRegistroId", usuarioId);
                SetPropertyIfExists(valor, "FechaRegistro", DateTimeOffset.UtcNow);
                SetAuditCreation(valor);
                _context.FormulaValores.Add(valor);
            }
        }
        else if (linea.EsEncuestaOChecklist)
        {
            foreach (var pregunta in linea.Preguntas.Where(x => x.PorcentajeSeleccionado.HasValue))
            {
                var peso = CalcularPesoPregunta(linea.Preguntas, pregunta);
                var porcentaje = pregunta.PorcentajeSeleccionado!.Value;

                var respuesta = new EncuestaRespuesta
                {
                    EvaluacionKpiId = evaluacionKpiId,
                    EncuestaPreguntaId = pregunta.EncuestaPreguntaId,
                    ValorRespuesta = porcentaje,
                    PorcentajePregunta = porcentaje,
                    PesoPctAplicado = peso,
                    AportePonderado = porcentaje * peso / 100m
                };

                SetPropertyIfExists(respuesta, "UsuarioRegistroId", usuarioId);
                SetPropertyIfExists(respuesta, "FechaRegistro", DateTimeOffset.UtcNow);
                SetAuditCreation(respuesta);
                _context.EncuestaRespuestas.Add(respuesta);
            }
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<ResultadoEscalaOpcionViewModel>> CargarOpcionesEscalaAsync(
        int kpiMetodoId,
        CancellationToken cancellationToken)
    {
        var result = new List<ResultadoEscalaOpcionViewModel>();
        var connection = _context.Database.GetDbConnection();
        var closeAfter = connection.State != ConnectionState.Open;

        if (closeAfter)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT KpiMetodoEscalaOpcionId, Codigo, Etiqueta,
                       PorcentajeCumplimiento, Orden
                FROM kpi.KPIsMetodosEscalaOpciones
                WHERE KpiMetodoId = @KpiMetodoId
                  AND Activo = 1
                ORDER BY Orden;
                """;

            var parameter = command.CreateParameter();
            parameter.ParameterName = "@KpiMetodoId";
            parameter.Value = kpiMetodoId;
            command.Parameters.Add(parameter);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(new ResultadoEscalaOpcionViewModel
                {
                    KpiMetodoEscalaOpcionId = reader.GetInt32(0),
                    Codigo = reader.GetString(1),
                    Etiqueta = reader.GetString(2),
                    PorcentajeCumplimiento = reader.GetDecimal(3),
                    Orden = reader.GetInt32(4)
                });
            }
        }
        finally
        {
            if (closeAfter)
                await connection.CloseAsync();
        }

        return result;
    }

    // =========================================================
    // UNIFORMIDAD / CAMBIOS
    // =========================================================

    private async Task<EvaluacionKpi?> SeleccionarPlantillaAreaAsync(
        IReadOnlyCollection<AreaTarget> objetivos,
        string tipoMetodo,
        CancellationToken cancellationToken)
    {
        if (objetivos.Count == 0 ||
            objetivos.Any(x => x.Evaluacion?.ResultadoCalculado is null))
        {
            return null;
        }

        var evaluaciones = objetivos.Select(x => x.Evaluacion!).ToList();
        var primera = evaluaciones[0];
        var resultado = primera.ResultadoCalculado!.Value;
        var comentario = NormalizarTexto(primera.ComentarioResponsable);

        if (evaluaciones.Any(x =>
            !x.ResultadoCalculado.HasValue ||
            Math.Abs(x.ResultadoCalculado.Value - resultado) > 0.000001m ||
            !string.Equals(NormalizarTexto(x.ComentarioResponsable), comentario, StringComparison.Ordinal)))
        {
            return null;
        }

        if (MetodoEsFormula(tipoMetodo))
        {
            var referencia = await _context.FormulaValores
                .AsNoTracking()
                .Where(x => x.EvaluacionKpiId == primera.EvaluacionKpiId)
                .ToDictionaryAsync(x => x.FormulaVariableId, x => x.ValorNumero, cancellationToken);

            foreach (var evaluacion in evaluaciones.Skip(1))
            {
                var actual = await _context.FormulaValores
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .ToDictionaryAsync(x => x.FormulaVariableId, x => x.ValorNumero, cancellationToken);

                if (!DiccionariosIguales(referencia, actual))
                    return null;
            }
        }
        else if (MetodoEsEncuesta(tipoMetodo))
        {
            var referencia = await _context.EncuestaRespuestas
                .AsNoTracking()
                .Where(x => x.EvaluacionKpiId == primera.EvaluacionKpiId)
                .ToDictionaryAsync(x => x.EncuestaPreguntaId, x => x.ValorRespuesta, cancellationToken);

            foreach (var evaluacion in evaluaciones.Skip(1))
            {
                var actual = await _context.EncuestaRespuestas
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .ToDictionaryAsync(x => x.EncuestaPreguntaId, x => x.ValorRespuesta, cancellationToken);

                if (!DiccionariosIguales(referencia, actual))
                    return null;
            }
        }

        return primera;
    }

    private async Task<bool> CapturaSinCambiosAsync(
        EvaluacionKpi plantilla,
        ResultadoAreaLineaViewModel linea,
        decimal resultado,
        CancellationToken cancellationToken)
    {
        if (!plantilla.ResultadoCalculado.HasValue ||
            Math.Abs(plantilla.ResultadoCalculado.Value - resultado) > 0.000001m)
        {
            return false;
        }

        if (!string.Equals(
                NormalizarTexto(plantilla.ComentarioResponsable),
                NormalizarTexto(linea.ComentarioResponsable),
                StringComparison.Ordinal))
        {
            return false;
        }

        if (linea.EsFormula)
        {
            var anteriores = await _context.FormulaValores
                .AsNoTracking()
                .Where(x => x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                .ToDictionaryAsync(x => x.FormulaVariableId, x => x.ValorNumero, cancellationToken);

            var nuevos = linea.Variables
                .Where(x => x.Valor.HasValue)
                .ToDictionary(x => x.FormulaVariableId, x => x.Valor!.Value);

            return DiccionariosIguales(anteriores, nuevos);
        }

        if (linea.EsEncuestaOChecklist)
        {
            var anteriores = await _context.EncuestaRespuestas
                .AsNoTracking()
                .Where(x => x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                .ToDictionaryAsync(x => x.EncuestaPreguntaId, x => x.ValorRespuesta, cancellationToken);

            var nuevos = linea.Preguntas
                .Where(x => x.PorcentajeSeleccionado.HasValue)
                .ToDictionary(x => x.EncuestaPreguntaId, x => x.PorcentajeSeleccionado!.Value);

            return DiccionariosIguales(anteriores, nuevos);
        }

        return true;
    }

    private static bool DiccionariosIguales(
        IReadOnlyDictionary<int, decimal> a,
        IReadOnlyDictionary<int, decimal> b)
    {
        if (a.Count != b.Count)
            return false;

        foreach (var item in a)
        {
            if (!b.TryGetValue(item.Key, out var value) ||
                Math.Abs(item.Value - value) > 0.000001m)
            {
                return false;
            }
        }

        return true;
    }

    // =========================================================
    // ENVÍO MASIVO A REVISIÓN
    // =========================================================

    private async Task<(bool Ok, string Titulo, string Mensaje, int Cantidad)>
        EnviarAreaARevisionAsync(
            AreaRuntime runtime,
            int periodoId,
            int usuarioId,
            CancellationToken cancellationToken)
    {
        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (periodo is null)
            return (false, "Período no encontrado", "No fue posible identificar el período.", 0);

        var preparaciones = new List<EnvioEmpleadoPreparacion>();
        var errores = new List<string>();

        foreach (var empleado in runtime.Empleados)
        {
            var preparacion = await PrepararEnvioEmpleadoAsync(
                runtime,
                empleado,
                periodo,
                cancellationToken);

            if (!preparacion.Ok)
                errores.Add($"{empleado.Codigo} - {empleado.Nombre}: {preparacion.Mensaje}");
            else
                preparaciones.Add(preparacion);
        }

        if (errores.Count > 0)
        {
            var detalle = string.Join(" ", errores.Take(3));
            if (errores.Count > 3)
                detalle += $" Hay {errores.Count - 3} empleado(s) adicional(es) con captura incompleta.";

            return (
                false,
                "Área guardada como borrador",
                "No se envió ningún empleado a revisión porque el área aún no está completa. " + detalle,
                0);
        }

        var candidatas = preparaciones
            .SelectMany(x => x.Candidatas)
            .GroupBy(x => x.EvaluacionKpiId)
            .Select(x => x.First())
            .ToList();

        if (candidatas.Count == 0)
        {
            return (
                true,
                "Sin nuevos resultados para enviar",
                "Todos los resultados completos ya estaban dentro del flujo de revisión.",
                0);
        }

        var ids = candidatas.Select(x => x.EvaluacionKpiId).ToArray();
        var historial = await _context.Revisiones
            .AsNoTracking()
            .Where(x => ids.Contains(x.EvaluacionKpiId))
            .OrderBy(x => x.EvaluacionKpiId)
            .ThenBy(x => x.CicloRevision)
            .ToListAsync(cancellationToken);

        var ultimaFueDevolucion = historial
            .GroupBy(x => x.EvaluacionKpiId)
            .ToDictionary(
                x => x.Key,
                x => EsEstadoDevuelto(
                    x.OrderByDescending(y => y.CicloRevision)
                     .First().EstadoNuevo.ToString()));

        foreach (var evaluacion in candidatas)
        {
            var estadoAnterior = evaluacion.Estado.ToString();
            var vieneDeCorreccion = EsEstadoDevuelto(estadoAnterior) ||
                (ultimaFueDevolucion.TryGetValue(evaluacion.EvaluacionKpiId, out var devuelta) && devuelta);

            SetEnumProperty(evaluacion, "Estado", vieneDeCorreccion ? "Reenviado" : "EnRevision");
            evaluacion.EnviadoPorUsuarioId = usuarioId;
            SetDatePropertyIfExists(evaluacion, "FechaEnvio", DateTimeOffset.UtcNow);
            SetAuditModification(evaluacion);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return (
            true,
            "Enviado a revisión",
            $"{candidatas.Count} resultado(s) fueron enviados correctamente.",
            candidatas.Count);
    }

    private async Task<EnvioEmpleadoPreparacion> PrepararEnvioEmpleadoAsync(
        AreaRuntime runtime,
        EmpleadoRuntime empleado,
        Periodo periodo,
        CancellationToken cancellationToken)
    {
        var componentes = runtime.PerfilesComponentes
            .Where(x => x.PerfilEvaluacionId == empleado.PerfilEvaluacionId)
            .ToList();

        var pcIds = componentes.Select(x => x.PerfilComponenteId).ToArray();

        var comunes = await _context.PerfilesComponentesKPIs
            .AsNoTracking()
            .Where(x => pcIds.Contains(x.PerfilComponenteId))
            .Select(x => new EfectivoRuntime
            {
                PerfilComponenteId = x.PerfilComponenteId,
                KpiId = x.KpiId
            })
            .ToListAsync(cancellationToken);

        var especificos = await _context.KPIsSujetosMedicion
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId == empleado.EmpleadoId &&
                x.PerfilComponenteId.HasValue &&
                pcIds.Contains(x.PerfilComponenteId.Value) &&
                x.VigenciaDesde <= periodo.FechaFin &&
                (x.VigenciaHasta == null || x.VigenciaHasta >= periodo.FechaInicio))
            .Select(x => new EfectivoRuntime
            {
                PerfilComponenteId = x.PerfilComponenteId!.Value,
                KpiId = x.KpiId,
                KpiSujetoMedicionId = x.KpiSujetoMedicionId,
                VigenciaDesde = x.VigenciaDesde
            })
            .ToListAsync(cancellationToken);

        var efectivos = new List<EfectivoRuntime>();

        foreach (var componente in componentes)
        {
            var comunesComp = comunes
                .Where(x => x.PerfilComponenteId == componente.PerfilComponenteId)
                .GroupBy(x => x.KpiId)
                .Select(x => x.First())
                .ToList();

            if (comunesComp.Count > 0)
            {
                efectivos.AddRange(comunesComp);
                continue;
            }

            efectivos.AddRange(especificos
                .Where(x => x.PerfilComponenteId == componente.PerfilComponenteId)
                .GroupBy(x => x.KpiId)
                .Select(x => x.OrderByDescending(y => y.VigenciaDesde).First()));
        }

        if (efectivos.Count == 0)
            return EnvioEmpleadoPreparacion.Error("no tiene KPI efectivos para este período.");

        var kpiIds = efectivos.Select(x => x.KpiId).Distinct().ToArray();
        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x => x.Activo && kpiIds.Contains(x.KpiId))
            .ToDictionaryAsync(x => x.KpiId, cancellationToken);

        efectivos = efectivos
            .Where(x =>
                kpis.TryGetValue(x.KpiId, out var kpi) &&
                kpi.Periodicidad.Equals(periodo.Periodicidad))
            .ToList();

        var esperadas = new HashSet<string>();

        foreach (var efectivo in efectivos)
        {
            var metaExiste = await _context.KPIsMetas
                .AsNoTracking()
                .AnyAsync(x =>
                    x.Activo &&
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId == empleado.EmpleadoId &&
                    x.PerfilComponenteId == efectivo.PerfilComponenteId &&
                    x.KpiId == efectivo.KpiId &&
                    x.PeriodoId == periodo.PeriodoId,
                    cancellationToken);

            var metodoExiste = await _context.KPIsMetodos
                .AsNoTracking()
                .AnyAsync(x =>
                    x.KpiId == efectivo.KpiId &&
                    x.Activo &&
                    x.VigenciaDesde <= periodo.FechaFin &&
                    (x.VigenciaHasta == null || x.VigenciaHasta >= periodo.FechaInicio),
                    cancellationToken);

            if (metaExiste && metodoExiste)
                esperadas.Add(Key(efectivo.PerfilComponenteId, efectivo.KpiId));
        }

        if (esperadas.Count == 0)
            return EnvioEmpleadoPreparacion.Error("no tiene resultados esperados con meta y método configurados.");

        var evaluaciones = await _context.EvaluacionesKPIs
            .Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId == empleado.EmpleadoId &&
                x.PeriodoId == periodo.PeriodoId &&
                pcIds.Contains(x.PerfilComponenteId))
            .ToListAsync(cancellationToken);

        var capturadas = evaluaciones
            .Where(x => esperadas.Contains(Key(x.PerfilComponenteId, x.KpiId)))
            .Select(x => Key(x.PerfilComponenteId, x.KpiId))
            .Distinct()
            .ToHashSet();

        if (capturadas.Count < esperadas.Count)
        {
            return EnvioEmpleadoPreparacion.Error(
                $"captura incompleta ({capturadas.Count}/{esperadas.Count}).");
        }

        var candidatas = evaluaciones
            .Where(x =>
                esperadas.Contains(Key(x.PerfilComponenteId, x.KpiId)) &&
                EsEstadoEnviable(x.Estado.ToString()))
            .ToList();

        return EnvioEmpleadoPreparacion.Success(candidatas);
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private static bool TieneCaptura(ResultadoAreaLineaViewModel linea)
    {
        if (!string.IsNullOrWhiteSpace(linea.ComentarioResponsable))
            return true;
        if (linea.EsFormula)
            return linea.Variables.Any(x => x.Valor.HasValue);
        if (linea.EsEncuestaOChecklist)
            return linea.Preguntas.Any(x => x.PorcentajeSeleccionado.HasValue);
        if (linea.EsEscala)
            return linea.EscalaPorcentajeSeleccionado.HasValue;
        return linea.ResultadoIngresado.HasValue;
    }

    private static decimal CalcularPesoPregunta(
        IReadOnlyCollection<ResultadoPreguntaViewModel> preguntas,
        ResultadoPreguntaViewModel pregunta)
    {
        if (pregunta.PesoPct.HasValue)
            return pregunta.PesoPct.Value;

        var conPeso = preguntas.Where(x => x.PesoPct.HasValue).Sum(x => x.PesoPct!.Value);
        var sinPeso = preguntas.Count(x => !x.PesoPct.HasValue);
        return sinPeso == 0 ? 0m : Math.Max(0m, 100m - conPeso) / sinPeso;
    }

    private static string FormatearMetasArea(IReadOnlyCollection<KpiMeta> metas)
    {
        if (metas.Count == 0)
            return "Sin metas configuradas";

        var textos = metas
            .Select(FormatearMeta)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return textos.Count == 1 ? textos[0] : "Según empleado / perfil";
    }

    private static string FormatearMeta(KpiMeta meta)
    {
        var tipo = meta.TipoComparacion.ToString();
        return tipo switch
        {
            "MayorIgual" => $">= {meta.ValorObjetivo:N2}",
            "MenorIgual" => $"<= {meta.ValorObjetivo:N2}",
            "Igual" => $"= {meta.ValorObjetivo:N2}",
            "Entre" => $"{meta.ValorMinimo:N2} - {meta.ValorMaximo:N2}",
            _ => tipo
        };
    }

    private static bool MetodoEsFormula(string? tipoMetodo) =>
        !string.IsNullOrWhiteSpace(tipoMetodo) &&
        (tipoMetodo.Contains("Formula", StringComparison.OrdinalIgnoreCase) ||
         tipoMetodo.Contains("Fórmula", StringComparison.OrdinalIgnoreCase) ||
         tipoMetodo.Contains("Calcul", StringComparison.OrdinalIgnoreCase));

    private static bool MetodoEsEncuesta(string? tipoMetodo) =>
        !string.IsNullOrWhiteSpace(tipoMetodo) &&
        (tipoMetodo.Contains("Encuesta", StringComparison.OrdinalIgnoreCase) ||
         tipoMetodo.Contains("Checklist", StringComparison.OrdinalIgnoreCase) ||
         tipoMetodo.Contains("Pregunta", StringComparison.OrdinalIgnoreCase) ||
         tipoMetodo.Contains("Cuestionario", StringComparison.OrdinalIgnoreCase));

    private static bool EsEstadoEditable(string estado) =>
        estado.Equals("Borrador", StringComparison.OrdinalIgnoreCase) ||
        EsEstadoDevuelto(estado);

    private static bool EsEstadoRevision(string estado) =>
        estado.Equals("EnRevision", StringComparison.OrdinalIgnoreCase) ||
        estado.Equals("Reenviado", StringComparison.OrdinalIgnoreCase);

    private static bool EsEstadoDevuelto(string estado) =>
        estado.Equals("DevueltoCorreccion", StringComparison.OrdinalIgnoreCase) ||
        estado.Equals("Devuelto", StringComparison.OrdinalIgnoreCase);

    private static bool EsEstadoAprobado(string estado) =>
        estado.Equals("Aprobado", StringComparison.OrdinalIgnoreCase);

    private static bool EsEstadoActualizableArea(string estado) =>
        EsEstadoEditable(estado) || EsEstadoRevision(estado);

    private static bool EsEstadoEnviable(string estado) =>
        estado.Equals("Borrador", StringComparison.OrdinalIgnoreCase) ||
        EsEstadoDevuelto(estado);

    private async Task<int> ObtenerUsuarioActualIdAsync(CancellationToken cancellationToken)
    {
        var entraObjectId = _currentUser.EntraObjectId?.Trim();
        var email = _currentUser.Email?.Trim();

        var usuarioId = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo)
            .Where(x =>
                (!string.IsNullOrWhiteSpace(entraObjectId) && x.EntraObjectId == entraObjectId) ||
                (!string.IsNullOrWhiteSpace(email) && x.Correo == email))
            .Select(x => (int?)x.UsuarioId)
            .FirstOrDefaultAsync(cancellationToken);

        if (usuarioId.HasValue)
            return usuarioId.Value;

        if (!_currentUser.IsDevelopmentUser)
            throw new InvalidOperationException("El usuario autenticado no está registrado o activo en el catálogo de usuarios del sistema.");

        var rolId = await _context.Roles
            .AsNoTracking()
            .Where(x => x.Activo && x.Codigo == "ADMINISTRADOR")
            .Select(x => (int?)x.RolId)
            .FirstOrDefaultAsync(cancellationToken);

        if (!rolId.HasValue)
            throw new InvalidOperationException("No existe el rol activo ADMINISTRADOR. Ejecute primero los seeds de seguridad.");

        var usuario = new Usuario
        {
            EntraObjectId = string.IsNullOrWhiteSpace(entraObjectId) ? "DEV-ADMIN" : entraObjectId,
            Correo = string.IsNullOrWhiteSpace(email) ? "dev.admin@localhost" : email,
            Nombre = string.IsNullOrWhiteSpace(_currentUser.DisplayName) ? "Administrador Desarrollo" : _currentUser.DisplayName,
            RolId = rolId.Value,
            Activo = true
        };

        SetPropertyIfExists(usuario, "FechaCreacion", DateTimeOffset.UtcNow);
        SetPropertyIfExists(usuario, "UsuarioCreacion", "DEV-BOOTSTRAP");
        _context.Usuarios.Add(usuario);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return usuario.UsuarioId;
        }
        catch (DbUpdateException)
        {
            _context.Entry(usuario).State = EntityState.Detached;
            var existente = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.Activo)
                .Where(x => x.EntraObjectId == usuario.EntraObjectId || x.Correo == usuario.Correo)
                .Select(x => (int?)x.UsuarioId)
                .FirstOrDefaultAsync(cancellationToken);

            if (existente.HasValue)
                return existente.Value;
            throw;
        }
    }

    private void SetAuditCreation(object entity)
    {
        SetPropertyIfExists(entity, "FechaCreacion", DateTimeOffset.UtcNow);
        SetPropertyIfExists(entity, "UsuarioCreacion", _currentUser.AuditUser);
    }

    private void SetAuditModification(object entity)
    {
        SetPropertyIfExists(entity, "FechaModificacion", DateTimeOffset.UtcNow);
        SetPropertyIfExists(entity, "UsuarioModificacion", _currentUser.AuditUser);
    }

    private static void SetEnumProperty(object entity, string propertyName, string enumValue)
    {
        var property = entity.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || !property.CanWrite)
            return;

        var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (!targetType.IsEnum)
            return;

        property.SetValue(entity, Enum.Parse(targetType, enumValue, ignoreCase: true));
    }

    private static void SetNullableDatePropertyIfExists(
        object entity,
        string propertyName,
        DateTimeOffset? value)
    {
        var property = entity.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || !property.CanWrite)
            return;

        if (!value.HasValue)
        {
            property.SetValue(entity, null);
            return;
        }

        var target = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (target == typeof(DateTimeOffset))
            property.SetValue(entity, value.Value);
        else if (target == typeof(DateTime))
            property.SetValue(entity, value.Value.UtcDateTime);
    }

    private static void SetDatePropertyIfExists(object entity, string propertyName, DateTimeOffset value)
    {
        var property = entity.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || !property.CanWrite)
            return;

        var target = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (target == typeof(DateTimeOffset))
            property.SetValue(entity, value);
        else if (target == typeof(DateTime))
            property.SetValue(entity, value.UtcDateTime);
    }

    private static void SetPropertyIfExists(object entity, string propertyName, object? value)
    {
        var property = entity.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (property is null || !property.CanWrite)
            return;

        if (value is null)
        {
            property.SetValue(entity, null);
            return;
        }

        var targetType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
        if (targetType.IsAssignableFrom(value.GetType()))
        {
            property.SetValue(entity, value);
            return;
        }

        property.SetValue(entity, Convert.ChangeType(value, targetType));
    }

    private void SetUiMessage(string type, string title, string text)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = text;
    }

    private static string Key(int a, int b) => $"{a}|{b}";
    private static string NormalizarTexto(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();

    private sealed class AreaRuntime
    {
        public int EsquemaEvaluacionId { get; set; }
        public string EsquemaCodigo { get; set; } = string.Empty;
        public string EsquemaNombre { get; set; } = string.Empty;
        public DateOnly EsquemaVigenciaDesde { get; set; }
        public DateOnly? EsquemaVigenciaHasta { get; set; }
        public int AreaId { get; set; }
        public string AreaCodigo { get; set; } = string.Empty;
        public string AreaNombre { get; set; } = string.Empty;
        public string DireccionNombre { get; set; } = string.Empty;
        public int TotalEmpleados { get; set; }
        public int EmpleadosExcluidos { get; set; }
        public List<EmpleadoRuntime> Empleados { get; set; } = new();
        public List<PerfilRuntime> Perfiles { get; set; } = new();
        public List<PerfilComponenteRuntime> PerfilesComponentes { get; set; } = new();
        public List<AsignacionRuntime> Asignaciones { get; set; } = new();
    }

    private sealed class EmpleadoNivelRuntime
    {
        public int EmpleadoId { get; set; }
        public int NivelOrganizacionalId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }

    private sealed class EmpleadoRuntime
    {
        public int EmpleadoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int NivelOrganizacionalId { get; set; }
        public string NivelNombre { get; set; } = string.Empty;
        public int PerfilEvaluacionId { get; set; }
        public string PerfilCodigo { get; set; } = string.Empty;
        public string PerfilNombre { get; set; } = string.Empty;
    }

    private sealed class PerfilRuntime
    {
        public int PerfilEvaluacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string NivelNombre { get; set; } = string.Empty;
        public int TotalEmpleados { get; set; }
    }

    private sealed class PerfilComponenteRuntime
    {
        public int PerfilComponenteId { get; set; }
        public int PerfilEvaluacionId { get; set; }
        public int ComponenteEvaluacionId { get; set; }
        public string ComponenteCodigo { get; set; } = string.Empty;
        public string ComponenteNombre { get; set; } = string.Empty;
        public int Orden { get; set; }
    }

    private sealed class AsignacionRuntime
    {
        public int KpiSujetoMedicionId { get; set; }
        public int EmpleadoId { get; set; }
        public int PerfilEvaluacionId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int ComponenteEvaluacionId { get; set; }
        public int ComponenteOrden { get; set; }
        public int KpiId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }

    private sealed class AreaTarget
    {
        public int EmpleadoId { get; set; }
        public string EmpleadoCodigo { get; set; } = string.Empty;
        public string EmpleadoNombre { get; set; } = string.Empty;
        public int PerfilEvaluacionId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int KpiSujetoMedicionId { get; set; }
        public KpiMeta? Meta { get; set; }
        public EvaluacionKpi? Evaluacion { get; set; }
    }

    private sealed class EfectivoRuntime
    {
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public int? KpiSujetoMedicionId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }

    private sealed class EnvioEmpleadoPreparacion
    {
        public bool Ok { get; private init; }
        public string Mensaje { get; private init; } = string.Empty;
        public List<EvaluacionKpi> Candidatas { get; private init; } = new();

        public static EnvioEmpleadoPreparacion Error(string mensaje) =>
            new() { Ok = false, Mensaje = mensaje };

        public static EnvioEmpleadoPreparacion Success(List<EvaluacionKpi> candidatas) =>
            new() { Ok = true, Candidatas = candidatas };
    }
}
