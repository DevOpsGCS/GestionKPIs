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

public sealed class ResultadosController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public ResultadosController(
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
        CancellationToken cancellationToken = default)
    {
        var perfiles = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var esquemaIds = perfiles
            .Select(x => x.EsquemaEvaluacionId)
            .Distinct()
            .ToArray();

        var esquemas = await _context.EsquemasEvaluacion
            .AsNoTracking()
            .Where(x => esquemaIds.Contains(x.EsquemaEvaluacionId))
            .ToDictionaryAsync(
                x => x.EsquemaEvaluacionId,
                cancellationToken);

        var items = new List<ResultadoPerfilItemViewModel>();

        foreach (var perfil in perfiles)
        {
            if (!esquemas.TryGetValue(perfil.EsquemaEvaluacionId, out var esquema))
                continue;

            var sujetos = await ObtenerSujetosBaseAsync(
                perfil.TipoSujeto,
                perfil.NivelOrganizacionalId,
                esquema.VigenciaDesde,
                esquema.VigenciaHasta,
                cancellationToken);

            var estados = new List<ResultadoSujetoItemViewModel>();

            foreach (var sujeto in sujetos)
            {
                var estado = await CalcularAvanceSujetoAsync(
                    perfil.PerfilEvaluacionId,
                    perfil.TipoSujeto,
                    sujeto,
                    esquema.VigenciaDesde,
                    esquema.VigenciaHasta,
                    cancellationToken);

                estados.Add(estado);
            }

            items.Add(new ResultadoPerfilItemViewModel
            {
                PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                Codigo = perfil.Codigo,
                Nombre = perfil.Nombre,
                TipoSujeto = perfil.TipoSujeto.ToString(),
                EsquemaCodigo = esquema.Codigo,
                VigenciaDesde = esquema.VigenciaDesde,
                VigenciaHasta = esquema.VigenciaHasta,
                TotalSujetos = estados.Count,
                SujetosCapturados = estados.Count(x => x.EstadoResultados == "Capturado"),
                SujetosParciales = estados.Count(x =>
                    x.EstadoResultados == "Parcial" ||
                    x.EstadoResultados == "Correccion")
            });
        }

        return View(new ResultadoPerfilesViewModel
        {
            Items = items
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Listar)]
    public async Task<IActionResult> Sujetos(
        int perfilId,
        string? q,
        string? estado,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == perfilId,
                cancellationToken);

        if (perfil is null)
            return NotFound();

        var esquema = await _context.EsquemasEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EsquemaEvaluacionId == perfil.EsquemaEvaluacionId,
                cancellationToken);

        if (esquema is null)
            return NotFound();

        var sujetos = await ObtenerSujetosBaseAsync(
            perfil.TipoSujeto,
            perfil.NivelOrganizacionalId,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal)
        {
            if (!scope.AreaId.HasValue) sujetos.Clear();
            else if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
                sujetos = sujetos.Where(x => x.SujetoId == scope.AreaId.Value).ToList();
            else
            {
                var areaPermitidaId = scope.AreaId.Value;
                var permitidos = await _context.Empleados.AsNoTracking()
                    .Where(x => x.Activo && x.AreaId == areaPermitidaId)
                    .Select(x => x.EmpleadoId).ToArrayAsync(cancellationToken);
                sujetos = sujetos.Where(x => permitidos.Contains(x.SujetoId)).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            sujetos = sujetos
                .Where(x =>
                    x.Codigo.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    x.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var items = new List<ResultadoSujetoItemViewModel>();

        foreach (var sujeto in sujetos)
        {
            items.Add(await CalcularAvanceSujetoAsync(
                perfil.PerfilEvaluacionId,
                perfil.TipoSujeto,
                sujeto,
                esquema.VigenciaDesde,
                esquema.VigenciaHasta,
                cancellationToken));
        }

        var estadosFlujoPermitidos = new[]
        {
            "PorHacer",
            "Borrador",
            "EnRevision",
            "Correccion",
            "Aprobado"
        };

        var estadoFiltro = estadosFlujoPermitidos.Any(x =>
                x.Equals(estado, StringComparison.OrdinalIgnoreCase))
            ? estadosFlujoPermitidos.First(x =>
                x.Equals(estado, StringComparison.OrdinalIgnoreCase))
            : "Todos";

        if (estadoFiltro != "Todos")
        {
            items = items
                .Where(x => x.EstadoFlujo.Equals(
                    estadoFiltro,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var total = items.Count;
        var totalPaginas = total == 0
            ? 0
            : (int)Math.Ceiling(total / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var pageItems = items
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return View(new ResultadoSujetosViewModel
        {
            PerfilEvaluacionId = perfil.PerfilEvaluacionId,
            PerfilCodigo = perfil.Codigo,
            PerfilNombre = perfil.Nombre,
            TipoSujeto = perfil.TipoSujeto.ToString(),
            EsquemaCodigo = esquema.Codigo,
            VigenciaDesde = esquema.VigenciaDesde,
            VigenciaHasta = esquema.VigenciaHasta,
            Busqueda = q ?? string.Empty,
            EstadoFiltro = estadoFiltro,
            Items = pageItems,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = total,
            TotalCapturados = items.Count(x => x.EstadoResultados == "Capturado"),
            TotalParciales = items.Count(x =>
                x.EstadoResultados == "Parcial" ||
                x.EstadoResultados == "Correccion"),
            TotalPendientes = items.Count(x => x.EstadoResultados == "Pendiente")
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        int perfilId,
        int sujetoId,
        int? periodoId,
        CancellationToken cancellationToken = default)
    {
        var model = await ConstruirConfiguracionAsync(
            perfilId,
            sujetoId,
            periodoId,
            cancellationToken);

        if (model is null) return NotFound();
        var perfilAcceso = await _context.PerfilesEvaluacion.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PerfilEvaluacionId == perfilId, cancellationToken);
        if (perfilAcceso is null) return NotFound();
        var acceso = perfilAcceso.TipoSujeto == TipoSujetoMedicion.Area
            ? await _userScope.CanAccessAreaAsync(sujetoId, cancellationToken)
            : model.PeriodoId.HasValue
                ? await _userScope.CanEvaluateEmployeeAsync(sujetoId, model.PeriodoId.Value, cancellationToken)
                : await _userScope.CanAccessEmployeeAsync(sujetoId, cancellationToken);
        return acceso ? View(model) : Forbid();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Capturar)]
    public async Task<IActionResult> Configure(
        ResultadoConfigureViewModel posted,
        string operacion = "guardar",
        CancellationToken cancellationToken = default)
    {
        if (!posted.PeriodoId.HasValue)
            return RedirectToAction(nameof(Configure), new
            {
                perfilId = posted.PerfilEvaluacionId,
                sujetoId = posted.SujetoId
            });

        var perfilAcceso = await _context.PerfilesEvaluacion.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PerfilEvaluacionId == posted.PerfilEvaluacionId, cancellationToken);
        if (perfilAcceso is null) return NotFound();
        var acceso = perfilAcceso.TipoSujeto == TipoSujetoMedicion.Area
            ? await _userScope.CanAccessAreaAsync(posted.SujetoId, cancellationToken)
            : await _userScope.CanEvaluateEmployeeAsync(posted.SujetoId, posted.PeriodoId!.Value, cancellationToken);
        if (!acceso) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            posted.PerfilEvaluacionId,
            posted.SujetoId,
            posted.PeriodoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        var postedByKey = (posted.Lineas ?? new())
            .GroupBy(x => Key(x.PerfilComponenteId, x.KpiId))
            .ToDictionary(g => g.Key, g => g.First());

        foreach (var linea in model.Lineas)
        {
            if (!postedByKey.TryGetValue(
                    Key(linea.PerfilComponenteId, linea.KpiId),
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

        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstAsync(
                x => x.PerfilEvaluacionId == model.PerfilEvaluacionId,
                cancellationToken);

        var periodoId = model.PeriodoId.GetValueOrDefault();

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstAsync(
                x => x.PeriodoId == periodoId,
                cancellationToken);

        if (!string.Equals(periodo.Estado.ToString(), "Abierto", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                string.Empty,
                "El período está cerrado y no admite captura de resultados.");
        }

        var calculados = new Dictionary<string, decimal>();
        var cumplimientos = new Dictionary<string, decimal>();
        var hayCapturasIntentadas = false;

        foreach (var linea in model.Lineas.Where(x => x.PuedeEditar))
        {
            if (!linea.KpiMetaId.HasValue || !linea.KpiMetodoId.HasValue)
                continue;

            if (!TieneCaptura(linea))
                continue;

            hayCapturasIntentadas = true;

            try
            {
                var resultado = await CalcularResultadoLineaAsync(
                    linea,
                    cancellationToken);

                resultado = Math.Round(
                    resultado,
                    Math.Clamp(linea.Decimales, 0, 6),
                    MidpointRounding.AwayFromZero);

                var meta = await _context.KPIsMetas
                    .AsNoTracking()
                    .FirstAsync(
                        x => x.KpiMetaId == linea.KpiMetaId.Value,
                        cancellationToken);

                var cumplimiento = KpiResultadoCalculator.CalcularCumplimiento(
                    meta.TipoComparacion.ToString(),
                    resultado,
                    meta.ValorObjetivo,
                    meta.ValorMinimo,
                    meta.ValorMaximo);

                var key = Key(linea.PerfilComponenteId, linea.KpiId);
                calculados[key] = resultado;
                cumplimientos[key] = cumplimiento;

                linea.ResultadoCalculado = resultado;
                linea.PorcentajeCumplimiento = cumplimiento;
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"{linea.KpiCodigo} - {linea.KpiNombre}: {ex.Message}");
            }
        }

        if (!hayCapturasIntentadas)
        {
            ModelState.AddModelError(
                string.Empty,
                "Ingrese por lo menos un resultado antes de guardar el borrador.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var usuarioId = await ObtenerUsuarioActualIdAsync(
            cancellationToken);

        await using (var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken))
        {
            try
            {
            foreach (var linea in model.Lineas.Where(x => x.PuedeEditar))
            {
                if (!linea.KpiMetaId.HasValue || !linea.KpiMetodoId.HasValue)
                    continue;

                var key = Key(linea.PerfilComponenteId, linea.KpiId);
                if (!calculados.TryGetValue(key, out var resultado) ||
                    !cumplimientos.TryGetValue(key, out var cumplimiento))
                {
                    continue;
                }

                var evaluacion = await BuscarEvaluacionAsync(
                    perfil.TipoSujeto,
                    model.SujetoId,
                    linea.PerfilComponenteId,
                    linea.KpiId,
                    linea.PeriodoId,
                    cancellationToken);

                if (evaluacion is null)
                {
                    evaluacion = new EvaluacionKpi
                    {
                        PerfilComponenteId = linea.PerfilComponenteId,
                        KpiId = linea.KpiId,
                        TipoSujeto = perfil.TipoSujeto,
                        AreaId = perfil.TipoSujeto == TipoSujetoMedicion.Area
                            ? model.SujetoId
                            : null,
                        EmpleadoId = perfil.TipoSujeto == TipoSujetoMedicion.Empleado
                            ? model.SujetoId
                            : null,
                        KpiSujetoMedicionId = linea.KpiSujetoMedicionId,
                        PeriodoId = linea.PeriodoId,
                        KpiMetodoId = linea.KpiMetodoId.Value,
                        KpiMetaId = linea.KpiMetaId.Value,
                        ResponsableUsuarioId = usuarioId
                    };

                    SetEnumProperty(evaluacion, "Estado", "Borrador");
                    SetAuditCreation(evaluacion);
                    _context.EvaluacionesKPIs.Add(evaluacion);
                }
                else
                {
                    var estadoActual = evaluacion.Estado.ToString();
                    if (!EsEstadoEditable(estadoActual))
                        continue;

                    evaluacion.KpiSujetoMedicionId = linea.KpiSujetoMedicionId;
                    evaluacion.KpiMetodoId = linea.KpiMetodoId.Value;
                    evaluacion.KpiMetaId = linea.KpiMetaId.Value;
                    evaluacion.ResponsableUsuarioId = usuarioId;

                    // Al guardar una corrección como borrador deja de estar
                    // operativamente "pendiente de corrección". Conservamos
                    // el historial de revisión para poder identificarla como
                    // Reenviada cuando posteriormente vuelva a revisión.
                    if (EsEstadoDevuelto(estadoActual))
                    {
                        SetEnumProperty(evaluacion, "Estado", "Borrador");
                        evaluacion.EnviadoPorUsuarioId = null;
                        evaluacion.AprobadoPorUsuarioId = null;
                        SetPropertyIfExists(evaluacion, "FechaEnvio", null);
                        SetPropertyIfExists(evaluacion, "FechaAprobacion", null);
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

                // Una captura en Borrador puede reconstruirse completamente.
                var formulaAnteriores = await _context.FormulaValores
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .ToListAsync(cancellationToken);

                if (formulaAnteriores.Count > 0)
                    _context.FormulaValores.RemoveRange(formulaAnteriores);

                var respuestasAnteriores = await _context.EncuestaRespuestas
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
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
                            EvaluacionKpiId = evaluacion.EvaluacionKpiId,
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
                    foreach (var pregunta in linea.Preguntas
                        .Where(x => x.PorcentajeSeleccionado.HasValue))
                    {
                        var peso = CalcularPesoPregunta(linea.Preguntas, pregunta);
                        var porcentaje = pregunta.PorcentajeSeleccionado!.Value;

                        var respuesta = new EncuestaRespuesta
                        {
                            EvaluacionKpiId = evaluacion.EvaluacionKpiId,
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

                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // El guardado ya está confirmado y la transacción liberada antes
        // de intentar el cambio de estado hacia revisión.
        var guardarYEnviar = string.Equals(
            operacion,
            "guardar-enviar",
            StringComparison.OrdinalIgnoreCase);

        if (guardarYEnviar)
        {
            var envio = await EnviarResultadosIndividualesGuardadosAsync(
                model.PerfilEvaluacionId,
                model.SujetoId,
                periodoId,
                usuarioId,
                cancellationToken);

            if (!envio.Ok)
            {
                SetUiMessage(
                    "warning",
                    envio.Titulo,
                    envio.Mensaje);

                // Los datos sí quedaron guardados. Se mantiene al usuario
                // en captura únicamente cuando el envío no pudo completarse.
                return RedirectToAction(nameof(Configure), new
                {
                    perfilId = model.PerfilEvaluacionId,
                    sujetoId = model.SujetoId,
                    periodoId = model.PeriodoId
                });
            }

            SetUiMessage(
                "success",
                "Guardado y enviado a revisión",
                $"La captura de {model.SujetoNombre} para {model.PeriodoNombre} fue guardada y {envio.Cantidad} resultado(s) fueron enviados a revisión.");
        }
        else
        {
            SetUiMessage(
                "success",
                "Resultados guardados",
                $"La captura de {model.SujetoNombre} para {model.PeriodoNombre} fue guardada como borrador.");
        }

        // Tanto Guardar borrador como Guardar y enviar regresan a Sujetos.
        return RedirectToAction(nameof(Sujetos), new
        {
            perfilId = model.PerfilEvaluacionId
        });
    }

    private async Task<ResultadoConfigureViewModel?> ConstruirConfiguracionAsync(
        int perfilId,
        int sujetoId,
        int? periodoId,
        CancellationToken cancellationToken)
    {
        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == perfilId,
                cancellationToken);

        if (perfil is null)
            return null;

        var esquema = await _context.EsquemasEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.EsquemaEvaluacionId == perfil.EsquemaEvaluacionId,
                cancellationToken);

        if (esquema is null)
            return null;

        var sujetos = await ObtenerSujetosBaseAsync(
            perfil.TipoSujeto,
            perfil.NivelOrganizacionalId,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var sujeto = sujetos.FirstOrDefault(x => x.SujetoId == sujetoId);
        if (sujeto is null)
            return null;

        var efectivos = await ObtenerKpisEfectivosAsync(
            perfilId,
            perfil.TipoSujeto,
            sujetoId,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var model = new ResultadoConfigureViewModel
        {
            PerfilEvaluacionId = perfil.PerfilEvaluacionId,
            PerfilCodigo = perfil.Codigo,
            PerfilNombre = perfil.Nombre,
            TipoSujeto = perfil.TipoSujeto.ToString(),
            SujetoId = sujeto.SujetoId,
            SujetoCodigo = sujeto.Codigo,
            SujetoNombre = sujeto.Nombre,
            EsquemaCodigo = esquema.Codigo,
            VigenciaDesde = esquema.VigenciaDesde,
            VigenciaHasta = esquema.VigenciaHasta
        };

        if (efectivos.Count == 0)
            return model;

        var kpiIds = efectivos.Select(x => x.KpiId).Distinct().ToArray();
        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x => x.Activo && kpiIds.Contains(x.KpiId))
            .ToDictionaryAsync(x => x.KpiId, cancellationToken);

        var periodicidades = kpis.Values
            .Select(x => x.Periodicidad)
            .Distinct()
            .ToArray();

        var finVigencia = esquema.VigenciaHasta ?? new DateOnly(9999, 12, 31);

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(x.Periodicidad) &&
                x.FechaInicio >= esquema.VigenciaDesde &&
                x.FechaFin <= finVigencia)
            .OrderBy(x => x.FechaInicio)
            .ThenBy(x => x.Periodicidad)
            .ThenBy(x => x.NumeroPeriodo)
            .ToListAsync(cancellationToken);

        if (periodos.Count == 0)
            return model;

        // Solo mostramos períodos para los que existe por lo menos una meta
        // de un KPI efectivo del sujeto.
        var periodoIds = periodos.Select(x => x.PeriodoId).ToArray();
        var componenteIds = efectivos.Select(x => x.PerfilComponenteId).Distinct().ToArray();

        var metasQuery = _context.KPIsMetas
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.PerfilComponenteId.HasValue &&
                componenteIds.Contains(x.PerfilComponenteId.Value) &&
                x.PeriodoId.HasValue &&
                periodoIds.Contains(x.PeriodoId.Value) &&
                kpiIds.Contains(x.KpiId) &&
                x.TipoSujeto == perfil.TipoSujeto);

        metasQuery = perfil.TipoSujeto == TipoSujetoMedicion.Area
            ? metasQuery.Where(x => x.AreaId == sujetoId)
            : metasQuery.Where(x => x.EmpleadoId == sujetoId);

        var metas = await metasQuery.ToListAsync(cancellationToken);

        var effectiveSet = efectivos
            .Select(x => (x.PerfilComponenteId, x.KpiId))
            .ToHashSet();

        var periodosConMeta = metas
            .Where(x =>
                x.PerfilComponenteId.HasValue &&
                x.PeriodoId.HasValue &&
                effectiveSet.Contains((x.PerfilComponenteId.Value, x.KpiId)))
            .Select(x => x.PeriodoId!.Value)
            .Distinct()
            .ToHashSet();

        model.Periodos = periodos
            .Where(x => periodosConMeta.Contains(x.PeriodoId))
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

        var catalogoComponentes = await _context.ComponentesEvaluacion
            .AsNoTracking()
            .ToDictionaryAsync(
                x => x.ComponenteEvaluacionId,
                x => x.Nombre,
                cancellationToken);

        var componentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x => x.PerfilEvaluacionId == perfilId)
            .OrderBy(x => x.Orden)
            .ToListAsync(cancellationToken);

        var evaluaciones = await ObtenerEvaluacionesPeriodoAsync(
            perfil.TipoSujeto,
            sujetoId,
            componenteIds,
            kpiIds,
            selectedId,
            cancellationToken);

        var evaluacionByKey = evaluaciones.ToDictionary(
            x => Key(x.PerfilComponenteId, x.KpiId),
            x => x);

        foreach (var componente in componentes)
        {
            var compVm = new ResultadoComponenteViewModel
            {
                PerfilComponenteId = componente.PerfilComponenteId,
                Nombre = catalogoComponentes.TryGetValue(
                    componente.ComponenteEvaluacionId,
                    out var nombreComp)
                    ? nombreComp
                    : $"Componente {componente.ComponenteEvaluacionId}",
                PesoPct = componente.PesoPct
            };

            var efectivosComp = efectivos
                .Where(x => x.PerfilComponenteId == componente.PerfilComponenteId)
                .ToList();

            foreach (var efectivo in efectivosComp)
            {
                if (!kpis.TryGetValue(efectivo.KpiId, out var kpi))
                    continue;

                if (!kpi.Periodicidad.Equals(selectedPeriodo.Periodicidad))
                    continue;

                var meta = metas
                    .Where(x =>
                        x.PerfilComponenteId == componente.PerfilComponenteId &&
                        x.KpiId == kpi.KpiId &&
                        x.PeriodoId == selectedId)
                    .OrderByDescending(x => x.Version)
                    .FirstOrDefault();

                var metodo = await _context.KPIsMetodos
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiId == kpi.KpiId &&
                        x.Activo &&
                        x.VigenciaDesde <= selectedPeriodo.FechaFin &&
                        (x.VigenciaHasta == null ||
                         x.VigenciaHasta >= selectedPeriodo.FechaInicio))
                    .OrderByDescending(x => x.Version)
                    .FirstOrDefaultAsync(cancellationToken);

                evaluacionByKey.TryGetValue(
                    Key(componente.PerfilComponenteId, kpi.KpiId),
                    out var evaluacion);

                var linea = new ResultadoLineaViewModel
                {
                    EvaluacionKpiId = evaluacion?.EvaluacionKpiId,
                    PerfilComponenteId = componente.PerfilComponenteId,
                    KpiId = kpi.KpiId,
                    KpiSujetoMedicionId = efectivo.KpiSujetoMedicionId,
                    PeriodoId = selectedId,
                    KpiMetodoId = metodo?.KpiMetodoId,
                    KpiMetaId = meta?.KpiMetaId,
                    KpiCodigo = kpi.Codigo,
                    KpiNombre = kpi.Nombre,
                    InstruccionesCaptura = kpi.InstruccionesCaptura ?? string.Empty,
                    MetodoNombre = metodo?.Nombre ?? "Sin método",
                    TipoMetodo = metodo?.TipoMetodo.ToString() ?? string.Empty,
                    UnidadResultado = metodo?.UnidadResultado ?? string.Empty,
                    Decimales = metodo?.Decimales ?? 2,
                    MetaTexto = meta is null ? "Sin meta configurada" : FormatearMeta(meta),
                    EstadoEvaluacion = evaluacion?.Estado.ToString() ?? "Pendiente",
                    ResultadoCalculado = evaluacion?.ResultadoCalculado,
                    PorcentajeCumplimiento = evaluacion?.PorcentajeCumplimiento,
                    ComentarioResponsable = evaluacion?.ComentarioResponsable
                };

                var periodoAbierto = string.Equals(
                    selectedPeriodo.Estado.ToString(),
                    "Abierto",
                    StringComparison.OrdinalIgnoreCase);

                var estadoEditable = evaluacion is null ||
                    EsEstadoEditable(evaluacion.Estado.ToString());

                linea.PuedeEditar =
                    periodoAbierto &&
                    estadoEditable &&
                    meta is not null &&
                    metodo is not null;

                if (!periodoAbierto)
                    linea.MensajeBloqueo = "El período está cerrado.";
                else if (meta is null)
                    linea.MensajeBloqueo = "No existe meta configurada para este KPI y período.";
                else if (metodo is null)
                    linea.MensajeBloqueo = "El KPI no tiene un método de medición activo para este período.";
                else if (!estadoEditable)
                    linea.MensajeBloqueo = $"La evaluación está en estado {linea.EstadoEvaluacion} y no puede modificarse.";

                if (metodo is not null)
                {
                    await CargarDetalleMetodoAsync(
                        linea,
                        metodo,
                        evaluacion,
                        cancellationToken);
                }

                if (linea.EsManual && evaluacion is not null)
                    linea.ResultadoIngresado = evaluacion.ResultadoCalculado;

                var index = model.Lineas.Count;
                model.Lineas.Add(linea);
                compVm.IndicesLineas.Add(index);
            }

            if (compVm.IndicesLineas.Count > 0)
                model.Componentes.Add(compVm);
        }

        return model;
    }

    private async Task CargarDetalleMetodoAsync(
        ResultadoLineaViewModel linea,
        KpiMetodo metodo,
        EvaluacionKpi? evaluacion,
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

            if (evaluacion is not null)
            {
                var valoresLista = await _context.FormulaValores
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .Select(x => new
                    {
                        x.FormulaVariableId,
                        Valor = (decimal?)x.ValorNumero
                    })
                    .ToListAsync(cancellationToken);

                valores = valoresLista
                    .Where(x => x.Valor.HasValue)
                    .ToDictionary(
                        x => x.FormulaVariableId,
                        x => x.Valor!.Value);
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
                    Valor = valores.TryGetValue(x.FormulaVariableId, out var valor)
                        ? valor
                        : null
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

            var respuestas = new Dictionary<int, decimal?>();

            if (evaluacion is not null)
            {
                var respuestasLista = await _context.EncuestaRespuestas
                    .AsNoTracking()
                    .Where(x => x.EvaluacionKpiId == evaluacion.EvaluacionKpiId)
                    .Select(x => new
                    {
                        x.EncuestaPreguntaId,
                        ValorRespuesta = (decimal?)x.ValorRespuesta,
                        PorcentajePregunta = (decimal?)x.PorcentajePregunta
                    })
                    .ToListAsync(cancellationToken);

                respuestas = respuestasLista
                    .GroupBy(x => x.EncuestaPreguntaId)
                    .ToDictionary(
                        g => g.Key,
                        g => g
                            .Select(x => x.ValorRespuesta ?? x.PorcentajePregunta)
                            .FirstOrDefault(x => x.HasValue));
            }

            linea.Preguntas = preguntas
                .Select(x => new ResultadoPreguntaViewModel
                {
                    EncuestaPreguntaId = x.EncuestaPreguntaId,
                    Pregunta = x.Pregunta,
                    PesoPct = x.PesoPct,
                    PorcentajeSeleccionado = respuestas.TryGetValue(
                        x.EncuestaPreguntaId,
                        out var porcentaje)
                        ? porcentaje
                        : null
                })
                .ToList();
        }
        else if (linea.EsEscala && evaluacion?.ResultadoCalculado is decimal resultado)
        {
            linea.EscalaPorcentajeSeleccionado = resultado;
        }
    }

    private async Task<decimal> CalcularResultadoLineaAsync(
        ResultadoLineaViewModel linea,
        CancellationToken cancellationToken)
    {
        if (linea.EsFormula)
        {
            if (!linea.Variables.Any())
                throw new InvalidOperationException("El método no tiene variables configuradas.");

            foreach (var variable in linea.Variables)
            {
                if (!variable.Valor.HasValue)
                    throw new InvalidOperationException(
                        $"Debe ingresar un valor para {variable.Nombre}.");

                if (variable.ValorMinimo.HasValue &&
                    variable.Valor.Value < variable.ValorMinimo.Value)
                {
                    throw new InvalidOperationException(
                        $"{variable.Nombre} no puede ser menor que {variable.ValorMinimo.Value:N2}.");
                }

                if (variable.ValorMaximo.HasValue &&
                    variable.Valor.Value > variable.ValorMaximo.Value)
                {
                    throw new InvalidOperationException(
                        $"{variable.Nombre} no puede ser mayor que {variable.ValorMaximo.Value:N2}.");
                }
            }

            var metodo = await _context.KPIsMetodos
                .AsNoTracking()
                .FirstAsync(
                    x => x.KpiMetodoId == linea.KpiMetodoId!.Value,
                    cancellationToken);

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

            var sumaPesosDefinidos = linea.Preguntas
                .Where(x => x.PesoPct.HasValue)
                .Sum(x => x.PesoPct!.Value);

            if (sumaPesosDefinidos > 100.0001m)
                throw new InvalidOperationException("La suma de pesos de las preguntas supera 100%.");

            decimal total = 0m;

            foreach (var pregunta in linea.Preguntas)
            {
                var peso = CalcularPesoPregunta(linea.Preguntas, pregunta);
                total += pregunta.PorcentajeSeleccionado!.Value * peso / 100m;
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
            command.CommandText = """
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

    private async Task<List<EvaluacionKpi>> ObtenerEvaluacionesPeriodoAsync(
        TipoSujetoMedicion tipoSujeto,
        int sujetoId,
        int[] componenteIds,
        int[] kpiIds,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var query = _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x =>
                componenteIds.Contains(x.PerfilComponenteId) &&
                kpiIds.Contains(x.KpiId) &&
                x.PeriodoId == periodoId &&
                x.TipoSujeto == tipoSujeto);

        query = tipoSujeto == TipoSujetoMedicion.Area
            ? query.Where(x => x.AreaId == sujetoId)
            : query.Where(x => x.EmpleadoId == sujetoId);

        return await query.ToListAsync(cancellationToken);
    }

    private async Task<EvaluacionKpi?> BuscarEvaluacionAsync(
        TipoSujetoMedicion tipoSujeto,
        int sujetoId,
        int perfilComponenteId,
        int kpiId,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var query = _context.EvaluacionesKPIs
            .Where(x =>
                x.PerfilComponenteId == perfilComponenteId &&
                x.KpiId == kpiId &&
                x.PeriodoId == periodoId &&
                x.TipoSujeto == tipoSujeto);

        query = tipoSujeto == TipoSujetoMedicion.Area
            ? query.Where(x => x.AreaId == sujetoId)
            : query.Where(x => x.EmpleadoId == sujetoId);

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<ResultadoSujetoItemViewModel> CalcularAvanceSujetoAsync(
        int perfilId,
        TipoSujetoMedicion tipoSujeto,
        SujetoBase sujeto,
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        CancellationToken cancellationToken)
    {
        var efectivos = await ObtenerKpisEfectivosAsync(
            perfilId,
            tipoSujeto,
            sujeto.SujetoId,
            vigenciaDesde,
            vigenciaHasta,
            cancellationToken);

        if (efectivos.Count == 0)
        {
            return new ResultadoSujetoItemViewModel
            {
                SujetoId = sujeto.SujetoId,
                Codigo = sujeto.Codigo,
                Nombre = sujeto.Nombre,
                EstadoResultados = "Pendiente",
                EstadoFlujo = "PorHacer"
            };
        }

        var kpiIds = efectivos.Select(x => x.KpiId).Distinct().ToArray();
        var compIds = efectivos.Select(x => x.PerfilComponenteId).Distinct().ToArray();

        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x => x.Activo && kpiIds.Contains(x.KpiId))
            .ToDictionaryAsync(x => x.KpiId, cancellationToken);

        var periodicidades = kpis.Values.Select(x => x.Periodicidad).Distinct().ToArray();
        var fin = vigenciaHasta ?? new DateOnly(9999, 12, 31);

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(x.Periodicidad) &&
                x.FechaInicio >= vigenciaDesde &&
                x.FechaFin <= fin)
            .ToListAsync(cancellationToken);

        var periodoIds = periodos.Select(x => x.PeriodoId).ToArray();
        var periodosById = periodos.ToDictionary(x => x.PeriodoId);
        var effectiveSet = efectivos
            .Select(x => (x.PerfilComponenteId, x.KpiId))
            .ToHashSet();

        var metasQuery = _context.KPIsMetas
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.PerfilComponenteId.HasValue &&
                compIds.Contains(x.PerfilComponenteId.Value) &&
                x.PeriodoId.HasValue &&
                periodoIds.Contains(x.PeriodoId.Value) &&
                kpiIds.Contains(x.KpiId) &&
                x.TipoSujeto == tipoSujeto);

        metasQuery = tipoSujeto == TipoSujetoMedicion.Area
            ? metasQuery.Where(x => x.AreaId == sujeto.SujetoId)
            : metasQuery.Where(x => x.EmpleadoId == sujeto.SujetoId);

        var metas = await metasQuery.ToListAsync(cancellationToken);

        var esperadas = metas
            .Where(x =>
                x.PerfilComponenteId.HasValue &&
                x.PeriodoId.HasValue &&
                effectiveSet.Contains((x.PerfilComponenteId.Value, x.KpiId)) &&
                periodosById.TryGetValue(x.PeriodoId.Value, out var periodo) &&
                kpis.TryGetValue(x.KpiId, out var kpi) &&
                periodo.Periodicidad.Equals(kpi.Periodicidad))
            .Select(x => (
                x.PerfilComponenteId!.Value,
                x.KpiId,
                x.PeriodoId!.Value))
            .Distinct()
            .ToHashSet();

        var evalQuery = _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x =>
                compIds.Contains(x.PerfilComponenteId) &&
                kpiIds.Contains(x.KpiId) &&
                periodoIds.Contains(x.PeriodoId) &&
                x.TipoSujeto == tipoSujeto);

        evalQuery = tipoSujeto == TipoSujetoMedicion.Area
            ? evalQuery.Where(x => x.AreaId == sujeto.SujetoId)
            : evalQuery.Where(x => x.EmpleadoId == sujeto.SujetoId);

        var evaluaciones = await evalQuery
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.Estado
            })
            .ToListAsync(cancellationToken);

        var evaluacionesEsperadas = evaluaciones
            .Where(x => esperadas.Contains((
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId)))
            .ToList();

        var devueltas = evaluacionesEsperadas.Count(x =>
            EsEstadoDevuelto(x.Estado.ToString()));

        var realizadasRegistradas = evaluacionesEsperadas.Count;

        // Un KPI devuelto conserva sus datos para poder corregirse, pero
        // operativamente deja de contar como captura completa hasta reenviarse.
        var realizadasVigentes = Math.Max(
            0,
            realizadasRegistradas - devueltas);

        var esperadasCount = esperadas.Count;
        var estado = devueltas > 0
            ? "Correccion"
            : esperadasCount > 0 && realizadasVigentes >= esperadasCount
                ? "Capturado"
                : realizadasVigentes > 0
                    ? "Parcial"
                    : "Pendiente";

        var estadosEvaluacion = evaluacionesEsperadas
            .Select(x => x.Estado.ToString())
            .ToList();

        string estadoFlujo;

        if (devueltas > 0)
        {
            estadoFlujo = "Correccion";
        }
        else if (estadosEvaluacion.Count == 0)
        {
            estadoFlujo = "PorHacer";
        }
        else if (esperadasCount > 0
                 && evaluacionesEsperadas.Count >= esperadasCount
                 && estadosEvaluacion.All(x =>
                     x.Equals("Aprobado", StringComparison.OrdinalIgnoreCase)))
        {
            estadoFlujo = "Aprobado";
        }
        else if (estadosEvaluacion.Any(x =>
                     x.Equals("EnRevision", StringComparison.OrdinalIgnoreCase)
                     || x.Equals("Reenviado", StringComparison.OrdinalIgnoreCase)
                     || x.Equals("Aprobado", StringComparison.OrdinalIgnoreCase)))
        {
            // Si existe al menos un KPI que ya entró al flujo de revisión,
            // el sujeto se identifica como En revisión. Esto también cubre
            // registros históricos que se hayan enviado parcialmente.
            estadoFlujo = "EnRevision";
        }
        else if (estadosEvaluacion.Any(x =>
                     x.Equals("Borrador", StringComparison.OrdinalIgnoreCase)))
        {
            estadoFlujo = "Borrador";
        }
        else
        {
            estadoFlujo = "Borrador";
        }

        return new ResultadoSujetoItemViewModel
        {
            SujetoId = sujeto.SujetoId,
            Codigo = sujeto.Codigo,
            Nombre = sujeto.Nombre,
            EstadoResultados = estado,
            EstadoFlujo = estadoFlujo,
            CapturasRealizadas = realizadasVigentes,
            CapturasEsperadas = esperadasCount,
            KpisDevueltos = devueltas
        };
    }

    private async Task<List<KpiEfectivo>> ObtenerKpisEfectivosAsync(
        int perfilId,
        TipoSujetoMedicion tipoSujeto,
        int sujetoId,
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        CancellationToken cancellationToken)
    {
        var componentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x => x.PerfilEvaluacionId == perfilId)
            .Select(x => x.PerfilComponenteId)
            .ToListAsync(cancellationToken);

        if (componentes.Count == 0)
            return new();

        var comunes = await _context.PerfilesComponentesKPIs
            .AsNoTracking()
            .Where(x => componentes.Contains(x.PerfilComponenteId))
            .Select(x => new KpiEfectivo
            {
                PerfilComponenteId = x.PerfilComponenteId,
                KpiId = x.KpiId,
                KpiSujetoMedicionId = null
            })
            .ToListAsync(cancellationToken);

        var fin = vigenciaHasta ?? new DateOnly(9999, 12, 31);

        var especificosQuery = _context.KPIsSujetosMedicion
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.PerfilComponenteId.HasValue &&
                componentes.Contains(x.PerfilComponenteId.Value) &&
                x.VigenciaDesde <= fin &&
                (x.VigenciaHasta == null || x.VigenciaHasta >= vigenciaDesde) &&
                x.TipoSujeto == tipoSujeto);

        especificosQuery = tipoSujeto == TipoSujetoMedicion.Area
            ? especificosQuery.Where(x => x.AreaId == sujetoId)
            : especificosQuery.Where(x => x.EmpleadoId == sujetoId);

        var especificos = await especificosQuery
            .Select(x => new KpiEfectivo
            {
                PerfilComponenteId = x.PerfilComponenteId!.Value,
                KpiId = x.KpiId,
                KpiSujetoMedicionId = x.KpiSujetoMedicionId,
                VigenciaDesde = x.VigenciaDesde
            })
            .ToListAsync(cancellationToken);

        var result = new List<KpiEfectivo>();

        foreach (var componenteId in componentes)
        {
            var commonComp = comunes
                .Where(x => x.PerfilComponenteId == componenteId)
                .GroupBy(x => x.KpiId)
                .Select(g => g.First())
                .ToList();

            if (commonComp.Count > 0)
            {
                result.AddRange(commonComp);
                continue;
            }

            var specificComp = especificos
                .Where(x => x.PerfilComponenteId == componenteId)
                .GroupBy(x => x.KpiId)
                .Select(g => g
                    .OrderByDescending(x => x.VigenciaDesde)
                    .First())
                .ToList();

            result.AddRange(specificComp);
        }

        return result;
    }

    private async Task<List<SujetoBase>> ObtenerSujetosBaseAsync(
        TipoSujetoMedicion tipoSujeto,
        int? nivelOrganizacionalId,
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        CancellationToken cancellationToken)
    {
        if (tipoSujeto == TipoSujetoMedicion.Area)
        {
            return await _context.Areas
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Codigo)
                .ThenBy(x => x.Nombre)
                .Select(x => new SujetoBase
                {
                    SujetoId = x.AreaId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre
                })
                .ToListAsync(cancellationToken);
        }

        if (!nivelOrganizacionalId.HasValue)
            return new();

        var fin = vigenciaHasta ?? new DateOnly(9999, 12, 31);
        var nivelId = nivelOrganizacionalId.Value;

        var empleadosValidos = _context.EmpleadosNiveles
            .AsNoTracking()
            .Where(x =>
                x.NivelOrganizacionalId == nivelId &&
                x.Activo &&
                x.VigenciaDesde <= fin &&
                (x.VigenciaHasta == null || x.VigenciaHasta >= vigenciaDesde))
            .Select(x => x.EmpleadoId)
            .Distinct();

        return await _context.Empleados
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                empleadosValidos.Contains(x.EmpleadoId))
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.NombreCompleto)
            .Select(x => new SujetoBase
            {
                SujetoId = x.EmpleadoId,
                Codigo = x.Codigo,
                Nombre = x.NombreCompleto
            })
            .ToListAsync(cancellationToken);
    }

    private static bool TieneCaptura(ResultadoLineaViewModel linea)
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

        var conPeso = preguntas
            .Where(x => x.PesoPct.HasValue)
            .Sum(x => x.PesoPct!.Value);

        var sinPeso = preguntas.Count(x => !x.PesoPct.HasValue);
        if (sinPeso == 0)
            return 0m;

        var restante = Math.Max(0m, 100m - conPeso);
        return restante / sinPeso;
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

    private async Task<(bool Ok, string Titulo, string Mensaje, int Cantidad)>
        EnviarResultadosIndividualesGuardadosAsync(
            int perfilId,
            int sujetoId,
            int periodoId,
            int usuarioId,
            CancellationToken cancellationToken)
    {
        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == perfilId,
                cancellationToken);

        if (perfil is null)
        {
            return (
                false,
                "Perfil no encontrado",
                "No fue posible identificar el perfil de evaluación.",
                0);
        }

        var componenteIds = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == perfilId &&
                x.Activo)
            .Select(x => x.PerfilComponenteId)
            .ToArrayAsync(cancellationToken);

        var query = _context.EvaluacionesKPIs
            .Where(x =>
                componenteIds.Contains(x.PerfilComponenteId) &&
                x.PeriodoId == periodoId &&
                x.TipoSujeto == perfil.TipoSujeto);

        query = perfil.TipoSujeto == TipoSujetoMedicion.Area
            ? query.Where(x => x.AreaId == sujetoId)
            : query.Where(x => x.EmpleadoId == sujetoId);

        var evaluaciones = await query
            .ToListAsync(cancellationToken);

        var configuracion = await ConstruirConfiguracionAsync(
            perfilId,
            sujetoId,
            periodoId,
            cancellationToken);

        if (configuracion is null)
        {
            return (
                false,
                "Configuración no disponible",
                "No fue posible validar la captura del sujeto antes del envío.",
                0);
        }

        var esperadas = configuracion.Lineas
            .Where(x => x.KpiMetaId.HasValue && x.KpiMetodoId.HasValue)
            .Select(x => Key(x.PerfilComponenteId, x.KpiId))
            .Distinct()
            .ToHashSet();

        if (esperadas.Count == 0)
        {
            return (
                false,
                "Sin resultados esperados",
                "No existen KPI configurados para enviar a revisión en el período seleccionado.",
                0);
        }

        var capturadas = evaluaciones
            .Where(x => esperadas.Contains(Key(x.PerfilComponenteId, x.KpiId)))
            .Select(x => Key(x.PerfilComponenteId, x.KpiId))
            .Distinct()
            .ToHashSet();

        if (capturadas.Count < esperadas.Count)
        {
            return (
                false,
                "Captura incompleta",
                $"Los datos fueron guardados como borrador. Solo se puede enviar a revisión cuando el sujeto tenga la captura completa ({capturadas.Count}/{esperadas.Count}).",
                0);
        }

        var candidatas = evaluaciones
            .Where(x => esperadas.Contains(Key(x.PerfilComponenteId, x.KpiId))
                        && EsEstadoEnviable(x.Estado.ToString()))
            .ToList();

        if (candidatas.Count == 0)
        {
            return (
                false,
                "Sin resultados para enviar",
                "Los datos fueron guardados, pero no hay resultados en Borrador o Devuelto para enviar a revisión.",
                0);
        }

        var validacionEvidencia = await ValidarEvidenciasRequeridasAsync(
            candidatas,
            cancellationToken);

        if (!validacionEvidencia.Ok)
        {
            return (
                false,
                "Evidencia requerida",
                $"Los datos fueron guardados como borrador. {validacionEvidencia.Mensaje}",
                0);
        }

        // Una corrección puede haberse guardado previamente como Borrador.
        // Para que al enviarla conserve la semántica de "Reenviado",
        // revisamos el último ciclo de revisión de cada KPI.
        var candidataIds = candidatas
            .Select(x => x.EvaluacionKpiId)
            .ToArray();

        var historialRevision = await _context.Revisiones
            .AsNoTracking()
            .Where(x => candidataIds.Contains(x.EvaluacionKpiId))
            .OrderBy(x => x.EvaluacionKpiId)
            .ThenBy(x => x.CicloRevision)
            .ToListAsync(cancellationToken);

        var ultimaRevisionFueDevolucion = historialRevision
            .GroupBy(x => x.EvaluacionKpiId)
            .ToDictionary(
                g => g.Key,
                g => EsEstadoDevuelto(
                    g.OrderByDescending(x => x.CicloRevision)
                     .First()
                     .EstadoNuevo
                     .ToString()));

        foreach (var evaluacion in candidatas)
        {
            var estadoAnterior = evaluacion.Estado.ToString();
            var vieneDeCorreccion = EsEstadoDevuelto(estadoAnterior)
                || (ultimaRevisionFueDevolucion.TryGetValue(
                        evaluacion.EvaluacionKpiId,
                        out var fueDevolucion)
                    && fueDevolucion);

            var nuevoEstado = vieneDeCorreccion
                ? "Reenviado"
                : "EnRevision";

            SetEnumProperty(
                evaluacion,
                "Estado",
                nuevoEstado);

            evaluacion.EnviadoPorUsuarioId = usuarioId;

            SetDatePropertyIfExists(
                evaluacion,
                "FechaEnvio",
                DateTimeOffset.UtcNow);

            SetAuditModification(evaluacion);
        }

        await _context.SaveChangesAsync(cancellationToken);

        return (
            true,
            "Enviado a revisión",
            $"{candidatas.Count} resultado(s) fueron enviados correctamente.",
            candidatas.Count);
    }

    private Task<(bool Ok, string Mensaje)>
        ValidarEvidenciasRequeridasAsync(
            IReadOnlyCollection<EvaluacionKpi> evaluaciones,
            CancellationToken cancellationToken)
    {
        // Desde la Fase C la evidencia pertenece a la evaluación por Área o Empleado,
        // no a un KPI individual. Se conservan los registros históricos de Evidencias,
        // pero los flags antiguos Permite/RequiereEvidencia ya no bloquean el envío.
        return Task.FromResult((true, string.Empty));
    }

    private static bool EvidenciaActiva(object evidencia)
    {
        var property = evidencia.GetType().GetProperty(
            "Activo",
            BindingFlags.Public | BindingFlags.Instance);

        if (property is null)
            return true;

        return property.GetValue(evidencia) is not bool activo || activo;
    }

    private static bool EsEstadoEnviable(string estado)
    {
        return estado.Equals(
                   "Borrador",
                   StringComparison.OrdinalIgnoreCase)
               || EsEstadoDevuelto(estado);
    }

    private static bool EsEstadoDevuelto(string estado)
    {
        return estado.Equals(
                   "DevueltoCorreccion",
                   StringComparison.OrdinalIgnoreCase)
               || estado.Equals(
                   "Devuelto",
                   StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsEstadoEditable(string estado)
    {
        return string.Equals(estado, "Borrador", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(estado, "DevueltoCorreccion", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(estado, "Devuelto", StringComparison.OrdinalIgnoreCase);
    }

    private async Task<int> ObtenerUsuarioActualIdAsync(
        CancellationToken cancellationToken)
    {
        var entraObjectId =
            _currentUser.EntraObjectId?.Trim();

        var email =
            _currentUser.Email?.Trim();

        // -------------------------------------------------
        // 1. Usuario persistido normal (producción o dev)
        // -------------------------------------------------
        var usuarioId = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo)
            .Where(x =>
                (!string.IsNullOrWhiteSpace(entraObjectId) &&
                 x.EntraObjectId == entraObjectId)
                ||
                (!string.IsNullOrWhiteSpace(email) &&
                 x.Correo == email))
            .Select(x => (int?)x.UsuarioId)
            .FirstOrDefaultAsync(cancellationToken);

        if (usuarioId.HasValue)
            return usuarioId.Value;

        // -------------------------------------------------
        // 2. En producción NO creamos usuarios automáticamente
        // -------------------------------------------------
        if (!_currentUser.IsDevelopmentUser)
        {
            throw new InvalidOperationException(
                "El usuario autenticado no está registrado o activo " +
                "en el catálogo de usuarios del sistema.");
        }

        // -------------------------------------------------
        // 3. Desarrollo:
        //    DevelopmentCurrentUserService es una identidad
        //    temporal y puede no existir en kpi.Usuarios.
        //    Creamos una representación técnica únicamente
        //    para satisfacer las FK de operación/auditoría.
        // -------------------------------------------------
        var rolAdministrador = await _context.Roles
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.Codigo == "ADMINISTRADOR")
            .Select(x => new
            {
                x.RolId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (rolAdministrador is null)
        {
            throw new InvalidOperationException(
                "No existe el rol activo ADMINISTRADOR. " +
                "Ejecute primero los seeds de seguridad.");
        }

        var usuarioDesarrollo = new Usuario
        {
            EntraObjectId =
                string.IsNullOrWhiteSpace(entraObjectId)
                    ? "DEV-ADMIN"
                    : entraObjectId,

            Correo =
                string.IsNullOrWhiteSpace(email)
                    ? "dev.admin@localhost"
                    : email,

            Nombre =
                string.IsNullOrWhiteSpace(_currentUser.DisplayName)
                    ? "Administrador Desarrollo"
                    : _currentUser.DisplayName,

            RolId = rolAdministrador.RolId,
            Activo = true
        };

        SetPropertyIfExists(
            usuarioDesarrollo,
            "FechaCreacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            usuarioDesarrollo,
            "UsuarioCreacion",
            "DEV-BOOTSTRAP");

        _context.Usuarios.Add(usuarioDesarrollo);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            return usuarioDesarrollo.UsuarioId;
        }
        catch (DbUpdateException)
        {
            // Por seguridad ante dos solicitudes concurrentes:
            // si otra solicitud ya creó DEV-ADMIN, reutilizarla.
            _context.Entry(usuarioDesarrollo).State =
                EntityState.Detached;

            var existente = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.Activo)
                .Where(x =>
                    x.EntraObjectId ==
                        usuarioDesarrollo.EntraObjectId
                    ||
                    x.Correo ==
                        usuarioDesarrollo.Correo)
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

    private static void SetEnumProperty(
        object entity,
        string propertyName,
        string enumValue)
    {
        var property = entity.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);

        if (property is null || !property.CanWrite)
            return;

        var targetType = Nullable.GetUnderlyingType(property.PropertyType)
            ?? property.PropertyType;

        if (!targetType.IsEnum)
            return;

        var parsed = Enum.Parse(targetType, enumValue, ignoreCase: true);
        property.SetValue(entity, parsed);
    }

    private static void SetDatePropertyIfExists(
        object entity,
        string propertyName,
        DateTimeOffset value)
    {
        var property = entity.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);

        if (property is null || !property.CanWrite)
            return;

        var targetType = Nullable.GetUnderlyingType(property.PropertyType)
            ?? property.PropertyType;

        if (targetType == typeof(DateTimeOffset))
        {
            property.SetValue(entity, value);
        }
        else if (targetType == typeof(DateTime))
        {
            property.SetValue(entity, value.UtcDateTime);
        }
    }

    private static void SetPropertyIfExists(
        object entity,
        string propertyName,
        object? value)
    {
        var property = entity.GetType().GetProperty(
            propertyName,
            BindingFlags.Public | BindingFlags.Instance);

        if (property is null || !property.CanWrite)
            return;

        if (value is null)
        {
            property.SetValue(entity, null);
            return;
        }

        var targetType = Nullable.GetUnderlyingType(property.PropertyType)
            ?? property.PropertyType;

        if (targetType.IsAssignableFrom(value.GetType()))
        {
            property.SetValue(entity, value);
            return;
        }

        property.SetValue(entity, Convert.ChangeType(value, targetType));
    }

    private void SetUiMessage(
        string type,
        string title,
        string text)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = text;
    }

    private static string Key(int perfilComponenteId, int kpiId) =>
        $"{perfilComponenteId}|{kpiId}";

    private sealed class SujetoBase
    {
        public int SujetoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }

    private sealed class KpiEfectivo
    {
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public int? KpiSujetoMedicionId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }
}
