using System.Data;
using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.ViewModels.Resultados;
using GestionKPIs.Web.Security;
using GestionKPIs.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ResultadosComunesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public ResultadosComunesController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        int perfilId,
        int? periodoId,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            perfilId,
            periodoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        // La actualización de sujetos nuevos es manual mediante el botón
        // "Actualizar resultados comunes". Al abrir la vista no se modifica información.

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> ActualizarResultadosComunes(
        int perfilId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            perfilId,
            periodoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        if (!string.Equals(
                model.EstadoPeriodo,
                "Abierto",
                StringComparison.OrdinalIgnoreCase))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "El período está cerrado. No es posible actualizar resultados comunes hasta reabrirlo.");

            return RedirectToAction(nameof(Configure), new
            {
                perfilId,
                periodoId
            });
        }

        var usuarioId = await ObtenerUsuarioActualIdAsync(
            cancellationToken);

        var sincronizacion = await SincronizarResultadosComunesFaltantesAsync(
            model,
            usuarioId,
            cancellationToken);

        if (sincronizacion.Creados > 0)
        {
            var detalleMeta = sincronizacion.SinMeta > 0
                ? $" {sincronizacion.SinMeta} sujeto(s) no se actualizaron porque aún no tienen meta configurada."
                : string.Empty;

            SetUiMessage(
                sincronizacion.SinMeta > 0 ? "warning" : "success",
                "Resultados comunes actualizados",
                $"Se agregaron {sincronizacion.Creados} resultado(s) común(es) faltante(s).{detalleMeta}");
        }
        else if (sincronizacion.SinMeta > 0)
        {
            SetUiMessage(
                "warning",
                "Actualización incompleta",
                $"No se crearon resultados nuevos. {sincronizacion.SinMeta} sujeto(s) no tienen meta configurada para los KPI comunes.");
        }
        else
        {
            SetUiMessage(
                "info",
                "Sin cambios pendientes",
                "Todos los sujetos actuales del perfil ya tienen los resultados comunes que corresponden.");
        }

        return RedirectToAction(nameof(Configure), new
        {
            perfilId,
            periodoId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        ResultadoComunConfigureViewModel posted,
        CancellationToken cancellationToken = default)
    {
        if (!posted.PeriodoId.HasValue)
        {
            return RedirectToAction(nameof(Configure), new
            {
                perfilId = posted.PerfilReferenciaId
            });
        }

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            posted.PerfilReferenciaId,
            posted.PeriodoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        if (!string.Equals(
                model.EstadoPeriodo,
                "Abierto",
                StringComparison.OrdinalIgnoreCase))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                "El período está cerrado. Los resultados comunes quedan en modo consulta hasta que el período sea reabierto.");

            return RedirectToAction(nameof(Configure), new
            {
                perfilId = posted.PerfilReferenciaId,
                periodoId = posted.PeriodoId
            });
        }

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
            linea.EscalaPorcentajeSeleccionado =
                input.EscalaPorcentajeSeleccionado;

            foreach (var variable in linea.Variables)
            {
                var postedVariable = input.Variables?
                    .FirstOrDefault(x =>
                        x.FormulaVariableId ==
                        variable.FormulaVariableId);

                if (postedVariable is not null)
                    variable.Valor = postedVariable.Valor;
            }

            foreach (var pregunta in linea.Preguntas)
            {
                var postedPregunta = input.Preguntas?
                    .FirstOrDefault(x =>
                        x.EncuestaPreguntaId ==
                        pregunta.EncuestaPreguntaId);

                if (postedPregunta is not null)
                {
                    pregunta.PorcentajeSeleccionado =
                        postedPregunta.PorcentajeSeleccionado;
                }
            }
        }

        var periodoId = model.PeriodoId.GetValueOrDefault();

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstAsync(
                x => x.PeriodoId == periodoId,
                cancellationToken);

        if (!string.Equals(
                periodo.Estado.ToString(),
                "Abierto",
                StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "El período está cerrado y no admite captura de resultados.");
        }

        var calculados = new Dictionary<string, decimal>();
        var hayCapturas = false;

        foreach (var linea in model.Lineas)
        {
            if (!linea.PuedeEditar || !linea.KpiMetodoId.HasValue)
                continue;

            if (!TieneCaptura(linea))
                continue;

            hayCapturas = true;

            try
            {
                var resultado = await CalcularResultadoLineaAsync(
                    linea,
                    cancellationToken);

                resultado = Math.Round(
                    resultado,
                    Math.Clamp(linea.Decimales, 0, 6),
                    MidpointRounding.AwayFromZero);

                calculados[
                    Key(linea.ComponenteEvaluacionId, linea.KpiId)
                ] = resultado;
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
                "Ingrese por lo menos un resultado común antes de guardar.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var usuarioId = await ObtenerUsuarioActualIdAsync(
            cancellationToken);

        var totalEvaluaciones = 0;
        var totalKpis = 0;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            foreach (var linea in model.Lineas)
            {
                var key = Key(
                    linea.ComponenteEvaluacionId,
                    linea.KpiId);

                if (!calculados.TryGetValue(key, out var resultado))
                    continue;

                if (!linea.KpiMetodoId.HasValue)
                    continue;

                var objetivos = await ObtenerObjetivosLineaAsync(
                    model.EsquemaEvaluacionId,
                    linea.ComponenteEvaluacionId,
                    linea.KpiId,
                    linea.PeriodoId,
                    cancellationToken);

                if (objetivos.Count == 0)
                    continue;

                totalKpis++;

                foreach (var objetivo in objetivos)
                {
                    if (objetivo.Meta is null)
                    {
                        throw new InvalidOperationException(
                            $"No existe meta para {linea.KpiCodigo} en " +
                            $"{objetivo.PerfilCodigo} / {objetivo.SujetoNombre}.");
                    }

                    if (objetivo.Evaluacion is not null &&
                        !EsEstadoEditable(
                            objetivo.Evaluacion.Estado.ToString()))
                    {
                        throw new InvalidOperationException(
                            $"La evaluación de {linea.KpiCodigo} para " +
                            $"{objetivo.SujetoNombre} está en estado " +
                            $"{objetivo.Evaluacion.Estado} y no puede modificarse.");
                    }

                    var cumplimiento =
                        KpiResultadoCalculator.CalcularCumplimiento(
                            objetivo.Meta.TipoComparacion.ToString(),
                            resultado,
                            objetivo.Meta.ValorObjetivo,
                            objetivo.Meta.ValorMinimo,
                            objetivo.Meta.ValorMaximo);

                    var evaluacion = objetivo.Evaluacion;

                    if (evaluacion is null)
                    {
                        evaluacion = new EvaluacionKpi
                        {
                            PerfilComponenteId =
                                objetivo.PerfilComponenteId,

                            KpiId = linea.KpiId,

                            TipoSujeto =
                                objetivo.TipoSujeto,

                            AreaId =
                                objetivo.TipoSujeto ==
                                TipoSujetoMedicion.Area
                                    ? objetivo.SujetoId
                                    : null,

                            EmpleadoId =
                                objetivo.TipoSujeto ==
                                TipoSujetoMedicion.Empleado
                                    ? objetivo.SujetoId
                                    : null,

                            // La captura común proviene de
                            // PerfilesComponentesKPIs.
                            KpiSujetoMedicionId = null,

                            PeriodoId = linea.PeriodoId,

                            KpiMetodoId =
                                linea.KpiMetodoId.Value,

                            KpiMetaId =
                                objetivo.Meta.KpiMetaId,

                            ResponsableUsuarioId =
                                usuarioId
                        };

                        SetEnumProperty(
                            evaluacion,
                            "Estado",
                            "Borrador");

                        SetAuditCreation(evaluacion);

                        _context.EvaluacionesKPIs.Add(evaluacion);
                    }
                    else
                    {
                        evaluacion.KpiSujetoMedicionId = null;
                        evaluacion.KpiMetodoId =
                            linea.KpiMetodoId.Value;
                        evaluacion.KpiMetaId =
                            objetivo.Meta.KpiMetaId;
                        evaluacion.ResponsableUsuarioId =
                            usuarioId;

                        SetAuditModification(evaluacion);
                    }

                    evaluacion.ResultadoCalculado =
                        resultado;

                    evaluacion.PorcentajeCumplimiento =
                        cumplimiento;

                    evaluacion.ComentarioResponsable =
                        string.IsNullOrWhiteSpace(
                            linea.ComentarioResponsable)
                            ? null
                            : linea.ComentarioResponsable.Trim();

                    await _context.SaveChangesAsync(
                        cancellationToken);

                    await ReemplazarDetalleMetodoAsync(
                        evaluacion.EvaluacionKpiId,
                        linea,
                        usuarioId,
                        cancellationToken);

                    totalEvaluaciones++;
                }
            }

            await transaction.CommitAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Resultados comunes guardados",
                $"{totalKpis} KPI común(es) fueron aplicados a " +
                $"{totalEvaluaciones} evaluación(es) como borrador.");

            return RedirectToAction(nameof(Configure), new
            {
                perfilId = model.PerfilReferenciaId,
                periodoId = model.PeriodoId
            });
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    private async Task<ResultadoComunConfigureViewModel?>
        ConstruirConfiguracionAsync(
            int perfilReferenciaId,
            int? periodoId,
            CancellationToken cancellationToken)
    {
        var perfilReferencia =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId ==
                        perfilReferenciaId &&
                        x.Activo,
                    cancellationToken);

        if (perfilReferencia is null)
            return null;

        var esquema =
            await _context.EsquemasEvaluacion
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.EsquemaEvaluacionId ==
                        perfilReferencia.EsquemaEvaluacionId,
                    cancellationToken);

        if (esquema is null)
            return null;

        var perfiles =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.EsquemaEvaluacionId ==
                        esquema.EsquemaEvaluacionId)
                .OrderBy(x => x.Codigo)
                .ToListAsync(cancellationToken);

        var perfilIds =
            perfiles
                .Select(x => x.PerfilEvaluacionId)
                .ToArray();

        var componentesOrganizacionalesIds =
            await _context.ComponentesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.Codigo == "ORG")
                .Select(x => x.ComponenteEvaluacionId)
                .ToArrayAsync(cancellationToken);

        var componentesPerfil =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    perfilIds.Contains(
                        x.PerfilEvaluacionId) &&
                    x.Activo &&
                    componentesOrganizacionalesIds.Contains(
                        x.ComponenteEvaluacionId))
                .ToListAsync(cancellationToken);

        var componentePerfilIds =
            componentesPerfil
                .Select(x => x.PerfilComponenteId)
                .ToArray();

        var asignacionesComunes =
            await _context.PerfilesComponentesKPIs
                .AsNoTracking()
                .Where(x =>
                    componentePerfilIds.Contains(
                        x.PerfilComponenteId))
                .ToListAsync(cancellationToken);

        var comunes =
            (
                from pc in componentesPerfil
                join ck in asignacionesComunes
                    on pc.PerfilComponenteId
                    equals ck.PerfilComponenteId
                select new CommonAssignment
                {
                    PerfilEvaluacionId =
                        pc.PerfilEvaluacionId,

                    PerfilComponenteId =
                        pc.PerfilComponenteId,

                    ComponenteEvaluacionId =
                        pc.ComponenteEvaluacionId,

                    KpiId = ck.KpiId
                }
            )
            .ToList();

        var model =
            new ResultadoComunConfigureViewModel
            {
                PerfilReferenciaId =
                    perfilReferenciaId,

                EsquemaEvaluacionId =
                    esquema.EsquemaEvaluacionId,

                EsquemaCodigo =
                    esquema.Codigo,

                EsquemaNombre =
                    esquema.Nombre,

                VigenciaDesde =
                    esquema.VigenciaDesde,

                VigenciaHasta =
                    esquema.VigenciaHasta,

                TotalPerfiles =
                    perfiles.Count
            };

        if (comunes.Count == 0)
            return model;

        var kpiIds =
            comunes
                .Select(x => x.KpiId)
                .Distinct()
                .ToArray();

        var kpis =
            await _context.KPIs
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    kpiIds.Contains(x.KpiId))
                .ToDictionaryAsync(
                    x => x.KpiId,
                    cancellationToken);

        var periodicidades =
            kpis.Values
                .Select(x => x.Periodicidad)
                .Distinct()
                .ToArray();

        var finVigencia =
            esquema.VigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var periodos =
            await _context.Periodos
                .AsNoTracking()
                .Where(x =>
                    periodicidades.Contains(
                        x.Periodicidad) &&
                    x.FechaInicio >=
                        esquema.VigenciaDesde &&
                    x.FechaFin <=
                        finVigencia)
                .OrderBy(x => x.FechaInicio)
                .ThenBy(x => x.Periodicidad)
                .ThenBy(x => x.NumeroPeriodo)
                .ToListAsync(cancellationToken);

        model.Periodos =
            periodos
                .Select(x =>
                    new ResultadoPeriodoOpcionViewModel
                    {
                        PeriodoId =
                            x.PeriodoId,

                        Nombre =
                            x.Nombre,

                        Periodicidad =
                            x.Periodicidad.ToString(),

                        Estado =
                            x.Estado.ToString(),

                        FechaInicio =
                            x.FechaInicio,

                        FechaFin =
                            x.FechaFin
                    })
                .ToList();

        if (model.Periodos.Count == 0)
            return model;

        var selectedId =
            periodoId.HasValue &&
            model.Periodos.Any(
                x => x.PeriodoId ==
                     periodoId.Value)
                ? periodoId.Value
                : model.Periodos
                    .OrderByDescending(
                        x => x.Estado == "Abierto")
                    .ThenBy(x => x.FechaInicio)
                    .First()
                    .PeriodoId;

        model.PeriodoId =
            selectedId;

        var selectedPeriodo =
            periodos.First(
                x => x.PeriodoId ==
                     selectedId);

        model.PeriodoNombre =
            selectedPeriodo.Nombre;

        model.EstadoPeriodo =
            selectedPeriodo.Estado.ToString();

        var catalogoComponentes =
            await _context.ComponentesEvaluacion
                .AsNoTracking()
                .ToDictionaryAsync(
                    x => x.ComponenteEvaluacionId,
                    x => x.Nombre,
                    cancellationToken);

        var grupos =
            comunes
                .GroupBy(x => new
                {
                    x.ComponenteEvaluacionId,
                    x.KpiId
                })
                .OrderBy(x => x.Key.ComponenteEvaluacionId)
                .ThenBy(x => x.Key.KpiId)
                .ToList();

        foreach (var grupo in grupos)
        {
            if (!kpis.TryGetValue(
                    grupo.Key.KpiId,
                    out var kpi))
            {
                continue;
            }

            if (!kpi.Periodicidad.Equals(
                    selectedPeriodo.Periodicidad))
            {
                continue;
            }

            var metodo =
                await _context.KPIsMetodos
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiId ==
                            kpi.KpiId &&
                        x.Activo &&
                        x.VigenciaDesde <=
                            selectedPeriodo.FechaFin &&
                        (
                            x.VigenciaHasta == null ||
                            x.VigenciaHasta >=
                                selectedPeriodo.FechaInicio
                        ))
                    .OrderByDescending(
                        x => x.Version)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            var objetivos =
                await ObtenerObjetivosLineaAsync(
                    esquema.EsquemaEvaluacionId,
                    grupo.Key.ComponenteEvaluacionId,
                    grupo.Key.KpiId,
                    selectedId,
                    cancellationToken);

            var perfilesImpactados =
                objetivos
                    .Select(x => x.PerfilEvaluacionId)
                    .Distinct()
                    .Count();

            var conMeta =
                objetivos.Count(
                    x => x.Meta is not null);

            var bloqueadas =
                objetivos.Count(
                    x =>
                        x.Evaluacion is not null &&
                        !EsEstadoEditable(
                            x.Evaluacion.Estado.ToString()));

            var metas =
                objetivos
                    .Where(x => x.Meta is not null)
                    .Select(x => x.Meta!)
                    .ToList();

            var linea =
                new ResultadoComunLineaViewModel
                {
                    ComponenteEvaluacionId =
                        grupo.Key.ComponenteEvaluacionId,

                    KpiId =
                        kpi.KpiId,

                    PeriodoId =
                        selectedId,

                    KpiMetodoId =
                        metodo?.KpiMetodoId,

                    KpiCodigo =
                        kpi.Codigo,

                    KpiNombre =
                        kpi.Nombre,

                    InstruccionesCaptura =
                        kpi.InstruccionesCaptura ??
                        string.Empty,

                    MetodoNombre =
                        metodo?.Nombre ??
                        "Sin método",

                    TipoMetodo =
                        metodo?.TipoMetodo.ToString() ??
                        string.Empty,

                    UnidadResultado =
                        metodo?.UnidadResultado ??
                        string.Empty,

                    Decimales =
                        metodo?.Decimales ??
                        2,

                    MetaTexto =
                        FormatearMetasComunes(metas),

                    PerfilesImpactados =
                        perfilesImpactados,

                    SujetosObjetivo =
                        objetivos.Count,

                    SujetosConMeta =
                        conMeta,

                    EvaluacionesBloqueadas =
                        bloqueadas,
                };

            var periodoAbierto =
                string.Equals(
                    selectedPeriodo.Estado.ToString(),
                    "Abierto",
                    StringComparison.OrdinalIgnoreCase);

            linea.PuedeEditar =
                periodoAbierto &&
                metodo is not null &&
                objetivos.Count > 0 &&
                conMeta == objetivos.Count &&
                bloqueadas == 0;

            if (!periodoAbierto)
            {
                linea.MensajeBloqueo =
                    "El período está cerrado.";
            }
            else if (metodo is null)
            {
                linea.MensajeBloqueo =
                    "El KPI no tiene un método de medición activo para este período.";
            }
            else if (objetivos.Count == 0)
            {
                linea.MensajeBloqueo =
                    "No hay sujetos objetivo para este KPI común.";
            }
            else if (conMeta != objetivos.Count)
            {
                linea.MensajeBloqueo =
                    $"Faltan metas para {objetivos.Count - conMeta} de " +
                    $"{objetivos.Count} sujeto(s).";
            }
            else if (bloqueadas > 0)
            {
                linea.MensajeBloqueo =
                    $"{bloqueadas} evaluación(es) ya no están en estado editable.";
            }

            if (metodo is not null)
            {
                await CargarDetalleMetodoAsync(
                    linea,
                    metodo,
                    cancellationToken);
            }

            var componente =
                model.Componentes.FirstOrDefault(
                    x =>
                        x.ComponenteEvaluacionId ==
                        grupo.Key.ComponenteEvaluacionId);

            if (componente is null)
            {
                componente =
                    new ResultadoComunComponenteViewModel
                    {
                        ComponenteEvaluacionId =
                            grupo.Key.ComponenteEvaluacionId,

                        Nombre =
                            catalogoComponentes.TryGetValue(
                                grupo.Key.ComponenteEvaluacionId,
                                out var nombre)
                                ? nombre
                                : $"Componente {grupo.Key.ComponenteEvaluacionId}"
                    };

                model.Componentes.Add(
                    componente);
            }

            var index =
                model.Lineas.Count;

            model.Lineas.Add(
                linea);

            componente.IndicesLineas.Add(
                index);
        }

        return model;
    }

    private async Task<List<CommonTarget>>
        ObtenerObjetivosLineaAsync(
            int esquemaEvaluacionId,
            int componenteEvaluacionId,
            int kpiId,
            int periodoId,
            CancellationToken cancellationToken)
    {
        var perfiles =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.EsquemaEvaluacionId ==
                        esquemaEvaluacionId)
                .ToListAsync(cancellationToken);

        if (perfiles.Count == 0)
            return new();

        var perfilIds =
            perfiles
                .Select(x => x.PerfilEvaluacionId)
                .ToArray();

        var componentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    perfilIds.Contains(
                        x.PerfilEvaluacionId) &&
                    x.ComponenteEvaluacionId ==
                        componenteEvaluacionId)
                .ToListAsync(cancellationToken);

        if (componentes.Count == 0)
            return new();

        var componenteIds =
            componentes
                .Select(x => x.PerfilComponenteId)
                .ToArray();

        var componentesConKpi =
            await _context.PerfilesComponentesKPIs
                .AsNoTracking()
                .Where(x =>
                    componenteIds.Contains(
                        x.PerfilComponenteId) &&
                    x.KpiId == kpiId)
                .Select(x => x.PerfilComponenteId)
                .Distinct()
                .ToListAsync(cancellationToken);

        if (componentesConKpi.Count == 0)
            return new();

        var periodo =
            await _context.Periodos
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PeriodoId ==
                        periodoId,
                    cancellationToken);

        if (periodo is null)
            return new();

        var perfilesById =
            perfiles.ToDictionary(
                x => x.PerfilEvaluacionId);

        var result =
            new List<CommonTarget>();

        foreach (var componente in componentes
            .Where(x =>
                componentesConKpi.Contains(
                    x.PerfilComponenteId)))
        {
            if (!perfilesById.TryGetValue(
                    componente.PerfilEvaluacionId,
                    out var perfil))
            {
                continue;
            }

            var sujetos =
                await ObtenerSujetosBaseAsync(
                    perfil.TipoSujeto,
                    perfil.NivelOrganizacionalId,
                    periodo.FechaInicio,
                    periodo.FechaFin,
                    cancellationToken);

            if (sujetos.Count == 0)
                continue;

            var sujetoIds =
                sujetos
                    .Select(x => x.SujetoId)
                    .ToArray();

            var metasQuery =
                _context.KPIsMetas
                    .AsNoTracking()
                    .Where(x =>
                        x.Activo &&
                        x.PerfilComponenteId ==
                            componente.PerfilComponenteId &&
                        x.KpiId ==
                            kpiId &&
                        x.PeriodoId ==
                            periodoId &&
                        x.TipoSujeto ==
                            perfil.TipoSujeto);

            metasQuery =
                perfil.TipoSujeto ==
                TipoSujetoMedicion.Area
                    ? metasQuery.Where(
                        x =>
                            x.AreaId.HasValue &&
                            sujetoIds.Contains(
                                x.AreaId.Value))
                    : metasQuery.Where(
                        x =>
                            x.EmpleadoId.HasValue &&
                            sujetoIds.Contains(
                                x.EmpleadoId.Value));

            var metas =
                await metasQuery
                    .ToListAsync(
                        cancellationToken);

            var evaluacionesQuery =
                _context.EvaluacionesKPIs
                    .Where(x =>
                        x.PerfilComponenteId ==
                            componente.PerfilComponenteId &&
                        x.KpiId ==
                            kpiId &&
                        x.PeriodoId ==
                            periodoId &&
                        x.TipoSujeto ==
                            perfil.TipoSujeto);

            evaluacionesQuery =
                perfil.TipoSujeto ==
                TipoSujetoMedicion.Area
                    ? evaluacionesQuery.Where(
                        x =>
                            x.AreaId.HasValue &&
                            sujetoIds.Contains(
                                x.AreaId.Value))
                    : evaluacionesQuery.Where(
                        x =>
                            x.EmpleadoId.HasValue &&
                            sujetoIds.Contains(
                                x.EmpleadoId.Value));

            var evaluaciones =
                await evaluacionesQuery
                    .ToListAsync(
                        cancellationToken);

            foreach (var sujeto in sujetos)
            {
                var meta =
                    perfil.TipoSujeto ==
                    TipoSujetoMedicion.Area
                        ? metas
                            .Where(x =>
                                x.AreaId ==
                                sujeto.SujetoId)
                            .OrderByDescending(
                                x => x.Version)
                            .FirstOrDefault()
                        : metas
                            .Where(x =>
                                x.EmpleadoId ==
                                sujeto.SujetoId)
                            .OrderByDescending(
                                x => x.Version)
                            .FirstOrDefault();

                var evaluacion =
                    perfil.TipoSujeto ==
                    TipoSujetoMedicion.Area
                        ? evaluaciones
                            .FirstOrDefault(
                                x =>
                                    x.AreaId ==
                                    sujeto.SujetoId)
                        : evaluaciones
                            .FirstOrDefault(
                                x =>
                                    x.EmpleadoId ==
                                    sujeto.SujetoId);

                result.Add(
                    new CommonTarget
                    {
                        PerfilEvaluacionId =
                            perfil.PerfilEvaluacionId,

                        PerfilCodigo =
                            perfil.Codigo,

                        PerfilComponenteId =
                            componente.PerfilComponenteId,

                        TipoSujeto =
                            perfil.TipoSujeto,

                        SujetoId =
                            sujeto.SujetoId,

                        SujetoNombre =
                            sujeto.Nombre,

                        Meta =
                            meta,

                        Evaluacion =
                            evaluacion
                    });
            }
        }

        return result;
    }

    private async Task<ResultadoSincronizacionComun>
        SincronizarResultadosComunesFaltantesAsync(
            ResultadoComunConfigureViewModel model,
            int usuarioId,
            CancellationToken cancellationToken)
    {
        var creados = 0;
        var sinMeta = 0;

        foreach (var linea in model.Lineas)
        {
            if (!linea.KpiMetodoId.HasValue)
                continue;

            var objetivos = await ObtenerObjetivosLineaAsync(
                model.EsquemaEvaluacionId,
                linea.ComponenteEvaluacionId,
                linea.KpiId,
                linea.PeriodoId,
                cancellationToken);

            if (objetivos.Count == 0)
                continue;

            var existentes = objetivos
                .Where(x =>
                    x.Evaluacion is not null &&
                    x.Evaluacion.ResultadoCalculado.HasValue)
                .Select(x => x.Evaluacion!)
                .ToList();

            // Si nunca se ha guardado este KPI como resultado común,
            // no existe un valor base que deba propagarse automáticamente.
            if (existentes.Count == 0)
                continue;

            // Toma como plantilla el resultado más repetido. Esto protege
            // la sincronización si algún sujeto fue corregido individualmente
            // después de la captura común original.
            var plantilla = existentes
                .GroupBy(x => new
                {
                    x.ResultadoCalculado,
                    x.KpiMetodoId,
                    x.ComentarioResponsable
                })
                .OrderByDescending(x => x.Count())
                .ThenByDescending(x => x.Max(y => y.EvaluacionKpiId))
                .Select(x => x
                    .OrderByDescending(y => y.EvaluacionKpiId)
                    .First())
                .First();

            var variablesPlantilla = await _context.FormulaValores
                .AsNoTracking()
                .Where(x =>
                    x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                .ToListAsync(cancellationToken);

            var respuestasPlantilla = await _context.EncuestaRespuestas
                .AsNoTracking()
                .Where(x =>
                    x.EvaluacionKpiId == plantilla.EvaluacionKpiId)
                .ToListAsync(cancellationToken);

            foreach (var objetivo in objetivos.Where(x => x.Evaluacion is null))
            {
                if (objetivo.Meta is null)
                {
                    sinMeta++;
                    continue;
                }

                var resultado = plantilla.ResultadoCalculado!.Value;

                var cumplimiento =
                    KpiResultadoCalculator.CalcularCumplimiento(
                        objetivo.Meta.TipoComparacion.ToString(),
                        resultado,
                        objetivo.Meta.ValorObjetivo,
                        objetivo.Meta.ValorMinimo,
                        objetivo.Meta.ValorMaximo);

                var evaluacion = new EvaluacionKpi
                {
                    PerfilComponenteId = objetivo.PerfilComponenteId,
                    KpiId = linea.KpiId,
                    TipoSujeto = objetivo.TipoSujeto,
                    AreaId =
                        objetivo.TipoSujeto == TipoSujetoMedicion.Area
                            ? objetivo.SujetoId
                            : null,
                    EmpleadoId =
                        objetivo.TipoSujeto == TipoSujetoMedicion.Empleado
                            ? objetivo.SujetoId
                            : null,
                    KpiSujetoMedicionId = null,
                    PeriodoId = linea.PeriodoId,
                    KpiMetodoId = plantilla.KpiMetodoId,
                    KpiMetaId = objetivo.Meta.KpiMetaId,
                    ResponsableUsuarioId = usuarioId,
                    ResultadoCalculado = resultado,
                    PorcentajeCumplimiento = cumplimiento,
                    ComentarioResponsable = plantilla.ComentarioResponsable
                };

                SetEnumProperty(
                    evaluacion,
                    "Estado",
                    "Borrador");

                SetAuditCreation(evaluacion);

                _context.EvaluacionesKPIs.Add(evaluacion);
                await _context.SaveChangesAsync(cancellationToken);

                foreach (var variable in variablesPlantilla)
                {
                    var nuevoValor = new FormulaValor
                    {
                        EvaluacionKpiId = evaluacion.EvaluacionKpiId,
                        FormulaVariableId = variable.FormulaVariableId,
                        ValorNumero = variable.ValorNumero
                    };

                    SetPropertyIfExists(
                        nuevoValor,
                        "UsuarioRegistroId",
                        usuarioId);

                    SetPropertyIfExists(
                        nuevoValor,
                        "FechaRegistro",
                        DateTimeOffset.UtcNow);

                    SetAuditCreation(nuevoValor);
                    _context.FormulaValores.Add(nuevoValor);
                }

                foreach (var respuesta in respuestasPlantilla)
                {
                    var nuevaRespuesta = new EncuestaRespuesta
                    {
                        EvaluacionKpiId = evaluacion.EvaluacionKpiId,
                        EncuestaPreguntaId = respuesta.EncuestaPreguntaId,
                        ValorRespuesta = respuesta.ValorRespuesta,
                        PorcentajePregunta = respuesta.PorcentajePregunta,
                        PesoPctAplicado = respuesta.PesoPctAplicado,
                        AportePonderado = respuesta.AportePonderado
                    };

                    SetPropertyIfExists(
                        nuevaRespuesta,
                        "UsuarioRegistroId",
                        usuarioId);

                    SetPropertyIfExists(
                        nuevaRespuesta,
                        "FechaRegistro",
                        DateTimeOffset.UtcNow);

                    SetAuditCreation(nuevaRespuesta);
                    _context.EncuestaRespuestas.Add(nuevaRespuesta);
                }

                await _context.SaveChangesAsync(cancellationToken);
                creados++;
            }
        }

        return new ResultadoSincronizacionComun
        {
            Creados = creados,
            SinMeta = sinMeta
        };
    }

    private async Task CargarDetalleMetodoAsync(
        ResultadoComunLineaViewModel linea,
        KpiMetodo metodo,
        CancellationToken cancellationToken)
    {
        if (linea.EsEncuestaOChecklist ||
            linea.EsEscala)
        {
            linea.EscalaOpciones =
                await CargarOpcionesEscalaAsync(
                    metodo.KpiMetodoId,
                    cancellationToken);
        }

        if (linea.EsFormula)
        {
            var variables =
                await _context.FormulaVariables
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiMetodoId ==
                        metodo.KpiMetodoId)
                    .OrderBy(x => x.Orden)
                    .ToListAsync(
                        cancellationToken);

            linea.Variables =
                variables
                    .Select(x =>
                        new ResultadoFormulaVariableViewModel
                        {
                            FormulaVariableId =
                                x.FormulaVariableId,

                            Codigo =
                                x.Codigo,

                            Nombre =
                                x.Nombre,

                            Descripcion =
                                x.Descripcion ??
                                string.Empty,

                            TipoDato =
                                x.TipoDato.ToString(),

                            ValorMinimo =
                                x.ValorMinimo,

                            ValorMaximo =
                                x.ValorMaximo
                        })
                    .ToList();
        }
        else if (linea.EsEncuestaOChecklist)
        {
            var preguntas =
                await _context.EncuestaPreguntas
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiMetodoId ==
                        metodo.KpiMetodoId)
                    .OrderBy(x => x.Orden)
                    .ToListAsync(
                        cancellationToken);

            linea.Preguntas =
                preguntas
                    .Select(x =>
                        new ResultadoPreguntaViewModel
                        {
                            EncuestaPreguntaId =
                                x.EncuestaPreguntaId,

                            Pregunta =
                                x.Pregunta,

                            PesoPct =
                                x.PesoPct
                        })
                    .ToList();
        }
    }

    private async Task<decimal> CalcularResultadoLineaAsync(
        ResultadoComunLineaViewModel linea,
        CancellationToken cancellationToken)
    {
        if (linea.EsFormula)
        {
            if (!linea.Variables.Any())
            {
                throw new InvalidOperationException(
                    "El método no tiene variables configuradas.");
            }

            foreach (var variable in linea.Variables)
            {
                if (!variable.Valor.HasValue)
                {
                    throw new InvalidOperationException(
                        $"Debe ingresar un valor para {variable.Nombre}.");
                }

                if (variable.ValorMinimo.HasValue &&
                    variable.Valor.Value <
                    variable.ValorMinimo.Value)
                {
                    throw new InvalidOperationException(
                        $"{variable.Nombre} no puede ser menor que " +
                        $"{variable.ValorMinimo.Value:N2}.");
                }

                if (variable.ValorMaximo.HasValue &&
                    variable.Valor.Value >
                    variable.ValorMaximo.Value)
                {
                    throw new InvalidOperationException(
                        $"{variable.Nombre} no puede ser mayor que " +
                        $"{variable.ValorMaximo.Value:N2}.");
                }
            }

            var metodo =
                await _context.KPIsMetodos
                    .AsNoTracking()
                    .FirstAsync(
                        x =>
                            x.KpiMetodoId ==
                            linea.KpiMetodoId!.Value,
                        cancellationToken);

            var values =
                linea.Variables.ToDictionary(
                    x => x.Codigo,
                    x => x.Valor!.Value,
                    StringComparer.OrdinalIgnoreCase);

            return KpiResultadoCalculator.EvaluarFormula(
                metodo.FormulaExpresion ??
                string.Empty,
                values);
        }

        if (linea.EsEncuestaOChecklist)
        {
            if (!linea.Preguntas.Any())
            {
                throw new InvalidOperationException(
                    "El método no tiene preguntas configuradas.");
            }

            if (linea.Preguntas.Any(
                x =>
                    !x.PorcentajeSeleccionado.HasValue))
            {
                throw new InvalidOperationException(
                    "Debe responder todas las preguntas.");
            }

            var sumaPesosDefinidos =
                linea.Preguntas
                    .Where(x => x.PesoPct.HasValue)
                    .Sum(x => x.PesoPct!.Value);

            if (sumaPesosDefinidos > 100.0001m)
            {
                throw new InvalidOperationException(
                    "La suma de pesos de las preguntas supera 100%.");
            }

            decimal total = 0m;

            foreach (var pregunta in linea.Preguntas)
            {
                var peso =
                    CalcularPesoPregunta(
                        linea.Preguntas,
                        pregunta);

                total +=
                    pregunta.PorcentajeSeleccionado!.Value *
                    peso /
                    100m;
            }

            return total;
        }

        if (linea.EsEscala)
        {
            if (!linea.EscalaPorcentajeSeleccionado.HasValue)
            {
                throw new InvalidOperationException(
                    "Debe seleccionar una opción de la escala.");
            }

            return linea.EscalaPorcentajeSeleccionado.Value;
        }

        if (!linea.ResultadoIngresado.HasValue)
        {
            throw new InvalidOperationException(
                "Debe ingresar el resultado obtenido.");
        }

        return linea.ResultadoIngresado.Value;
    }

    private async Task ReemplazarDetalleMetodoAsync(
        int evaluacionKpiId,
        ResultadoComunLineaViewModel linea,
        int usuarioId,
        CancellationToken cancellationToken)
    {
        var formulaAnteriores =
            await _context.FormulaValores
                .Where(x =>
                    x.EvaluacionKpiId ==
                    evaluacionKpiId)
                .ToListAsync(
                    cancellationToken);

        if (formulaAnteriores.Count > 0)
        {
            _context.FormulaValores.RemoveRange(
                formulaAnteriores);
        }

        var respuestasAnteriores =
            await _context.EncuestaRespuestas
                .Where(x =>
                    x.EvaluacionKpiId ==
                    evaluacionKpiId)
                .ToListAsync(
                    cancellationToken);

        if (respuestasAnteriores.Count > 0)
        {
            _context.EncuestaRespuestas.RemoveRange(
                respuestasAnteriores);
        }

        if (formulaAnteriores.Count > 0 ||
            respuestasAnteriores.Count > 0)
        {
            await _context.SaveChangesAsync(
                cancellationToken);
        }

        if (linea.EsFormula)
        {
            foreach (var variable in linea.Variables
                .Where(x => x.Valor.HasValue))
            {
                var valor =
                    new FormulaValor
                    {
                        EvaluacionKpiId =
                            evaluacionKpiId,

                        FormulaVariableId =
                            variable.FormulaVariableId,

                        ValorNumero =
                            variable.Valor!.Value
                    };

                SetPropertyIfExists(
                    valor,
                    "UsuarioRegistroId",
                    usuarioId);

                SetPropertyIfExists(
                    valor,
                    "FechaRegistro",
                    DateTimeOffset.UtcNow);

                SetAuditCreation(
                    valor);

                _context.FormulaValores.Add(
                    valor);
            }
        }
        else if (linea.EsEncuestaOChecklist)
        {
            foreach (var pregunta in linea.Preguntas
                .Where(
                    x =>
                        x.PorcentajeSeleccionado.HasValue))
            {
                var peso =
                    CalcularPesoPregunta(
                        linea.Preguntas,
                        pregunta);

                var porcentaje =
                    pregunta.PorcentajeSeleccionado!.Value;

                var respuesta =
                    new EncuestaRespuesta
                    {
                        EvaluacionKpiId =
                            evaluacionKpiId,

                        EncuestaPreguntaId =
                            pregunta.EncuestaPreguntaId,

                        ValorRespuesta =
                            porcentaje,

                        PorcentajePregunta =
                            porcentaje,

                        PesoPctAplicado =
                            peso,

                        AportePonderado =
                            porcentaje *
                            peso /
                            100m
                    };

                SetPropertyIfExists(
                    respuesta,
                    "UsuarioRegistroId",
                    usuarioId);

                SetPropertyIfExists(
                    respuesta,
                    "FechaRegistro",
                    DateTimeOffset.UtcNow);

                SetAuditCreation(
                    respuesta);

                _context.EncuestaRespuestas.Add(
                    respuesta);
            }
        }

        await _context.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<List<ResultadoEscalaOpcionViewModel>>
        CargarOpcionesEscalaAsync(
            int kpiMetodoId,
            CancellationToken cancellationToken)
    {
        var result =
            new List<ResultadoEscalaOpcionViewModel>();

        var connection =
            _context.Database.GetDbConnection();

        var closeAfter =
            connection.State !=
            ConnectionState.Open;

        if (closeAfter)
        {
            await connection.OpenAsync(
                cancellationToken);
        }

        try
        {
            await using var command =
                connection.CreateCommand();

            command.CommandText =
                """
                SELECT
                    KpiMetodoEscalaOpcionId,
                    Codigo,
                    Etiqueta,
                    PorcentajeCumplimiento,
                    Orden
                FROM kpi.KPIsMetodosEscalaOpciones
                WHERE KpiMetodoId = @KpiMetodoId
                  AND Activo = 1
                ORDER BY Orden;
                """;

            var parameter =
                command.CreateParameter();

            parameter.ParameterName =
                "@KpiMetodoId";

            parameter.Value =
                kpiMetodoId;

            command.Parameters.Add(
                parameter);

            await using var reader =
                await command.ExecuteReaderAsync(
                    cancellationToken);

            while (await reader.ReadAsync(
                cancellationToken))
            {
                result.Add(
                    new ResultadoEscalaOpcionViewModel
                    {
                        KpiMetodoEscalaOpcionId =
                            reader.GetInt32(0),

                        Codigo =
                            reader.GetString(1),

                        Etiqueta =
                            reader.GetString(2),

                        PorcentajeCumplimiento =
                            reader.GetDecimal(3),

                        Orden =
                            reader.GetInt32(4)
                    });
            }
        }
        finally
        {
            if (closeAfter)
            {
                await connection.CloseAsync();
            }
        }

        return result;
    }

    private async Task<List<SujetoBase>>
        ObtenerSujetosBaseAsync(
            TipoSujetoMedicion tipoSujeto,
            int? nivelOrganizacionalId,
            DateOnly vigenciaDesde,
            DateOnly? vigenciaHasta,
            CancellationToken cancellationToken)
    {
        if (tipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            return await _context.Areas
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Codigo)
                .ThenBy(x => x.Nombre)
                .Select(x =>
                    new SujetoBase
                    {
                        SujetoId =
                            x.AreaId,

                        Codigo =
                            x.Codigo,

                        Nombre =
                            x.Nombre
                    })
                .ToListAsync(
                    cancellationToken);
        }

        if (!nivelOrganizacionalId.HasValue)
            return new();

        var fin =
            vigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var nivelId =
            nivelOrganizacionalId.Value;

        var empleadosValidos =
            _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    x.NivelOrganizacionalId ==
                        nivelId &&
                    x.Activo &&
                    x.VigenciaDesde <=
                        fin &&
                    (
                        x.VigenciaHasta == null ||
                        x.VigenciaHasta >=
                            vigenciaDesde
                    ))
                .Select(x => x.EmpleadoId)
                .Distinct();

        return await _context.Empleados
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                empleadosValidos.Contains(
                    x.EmpleadoId))
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.NombreCompleto)
            .Select(x =>
                new SujetoBase
                {
                    SujetoId =
                        x.EmpleadoId,

                    Codigo =
                        x.Codigo,

                    Nombre =
                        x.NombreCompleto
                })
            .ToListAsync(
                cancellationToken);
    }

    private static bool TieneCaptura(
        ResultadoComunLineaViewModel linea)
    {
        if (!string.IsNullOrWhiteSpace(
                linea.ComentarioResponsable))
        {
            return true;
        }

        if (linea.EsFormula)
        {
            return linea.Variables.Any(
                x => x.Valor.HasValue);
        }

        if (linea.EsEncuestaOChecklist)
        {
            return linea.Preguntas.Any(
                x =>
                    x.PorcentajeSeleccionado.HasValue);
        }

        if (linea.EsEscala)
        {
            return linea
                .EscalaPorcentajeSeleccionado
                .HasValue;
        }

        return linea.ResultadoIngresado.HasValue;
    }

    private static decimal CalcularPesoPregunta(
        IReadOnlyCollection<ResultadoPreguntaViewModel> preguntas,
        ResultadoPreguntaViewModel pregunta)
    {
        if (pregunta.PesoPct.HasValue)
            return pregunta.PesoPct.Value;

        var conPeso =
            preguntas
                .Where(x => x.PesoPct.HasValue)
                .Sum(x => x.PesoPct!.Value);

        var sinPeso =
            preguntas.Count(
                x => !x.PesoPct.HasValue);

        if (sinPeso == 0)
            return 0m;

        var restante =
            Math.Max(
                0m,
                100m - conPeso);

        return restante / sinPeso;
    }

    private static string FormatearMetasComunes(
        IReadOnlyCollection<KpiMeta> metas)
    {
        if (metas.Count == 0)
            return "Sin metas configuradas";

        var textos =
            metas
                .Select(FormatearMeta)
                .Distinct(
                    StringComparer.OrdinalIgnoreCase)
                .ToList();

        return textos.Count == 1
            ? textos[0]
            : "Según perfil / sujeto";
    }

    private static string FormatearMeta(
        KpiMeta meta)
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

    private static bool EsEstadoEditable(
        string estado)
    {
        return string.Equals(
                   estado,
                   "Borrador",
                   StringComparison.OrdinalIgnoreCase)
               ||
               string.Equals(
                   estado,
                   "DevueltoCorreccion",
                   StringComparison.OrdinalIgnoreCase)
               ||
               string.Equals(
                   estado,
                   "Devuelto",
                   StringComparison.OrdinalIgnoreCase);
    }

    private async Task<int> ObtenerUsuarioActualIdAsync(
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
                "El usuario autenticado no está registrado o activo " +
                "en el catálogo de usuarios del sistema.");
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
                "No existe el rol activo ADMINISTRADOR. " +
                "Ejecute primero los seeds de seguridad.");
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

        SetPropertyIfExists(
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
                    .Where(x => x.Activo)
                    .Where(x =>
                        x.EntraObjectId ==
                            usuarioDesarrollo.EntraObjectId
                        ||
                        x.Correo ==
                            usuarioDesarrollo.Correo)
                    .Select(x =>
                        (int?)x.UsuarioId)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (existente.HasValue)
                return existente.Value;

            throw;
        }
    }

    private void SetAuditCreation(
        object entity)
    {
        SetPropertyIfExists(
            entity,
            "FechaCreacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            entity,
            "UsuarioCreacion",
            _currentUser.AuditUser);
    }

    private void SetAuditModification(
        object entity)
    {
        SetPropertyIfExists(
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

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (!targetType.IsEnum)
            return;

        var parsed =
            Enum.Parse(
                targetType,
                enumValue,
                ignoreCase: true);

        property.SetValue(
            entity,
            parsed);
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

        if (value is null)
        {
            property.SetValue(
                entity,
                null);

            return;
        }

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (targetType.IsAssignableFrom(
                value.GetType()))
        {
            property.SetValue(
                entity,
                value);

            return;
        }

        property.SetValue(
            entity,
            Convert.ChangeType(
                value,
                targetType));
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

    private static string Key(
        int componenteEvaluacionId,
        int kpiId) =>
        $"{componenteEvaluacionId}|{kpiId}";

    private sealed class ResultadoSincronizacionComun
    {
        public int Creados { get; set; }
        public int SinMeta { get; set; }
    }

    private sealed class CommonAssignment
    {
        public int PerfilEvaluacionId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int ComponenteEvaluacionId { get; set; }
        public int KpiId { get; set; }
    }

    private sealed class CommonTarget
    {
        public int PerfilEvaluacionId { get; set; }
        public string PerfilCodigo { get; set; } = string.Empty;
        public int PerfilComponenteId { get; set; }
        public TipoSujetoMedicion TipoSujeto { get; set; }
        public int SujetoId { get; set; }
        public string SujetoNombre { get; set; } = string.Empty;
        public KpiMeta? Meta { get; set; }
        public EvaluacionKpi? Evaluacion { get; set; }
    }

    private sealed class SujetoBase
    {
        public int SujetoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }
}
