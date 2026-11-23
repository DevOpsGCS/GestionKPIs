using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.MetaAreas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class MetaAreasController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public MetaAreasController(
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
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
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
            .Select(x => new MetaAreaEsquemaOptionViewModel
            {
                EsquemaEvaluacionId = x.EsquemaEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre
            })
            .ToListAsync(cancellationToken);

        if (esquemas.Count == 0)
        {
            return View(new MetaAreaIndexViewModel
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
        var totalPaginas = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Min(page, totalPaginas);

        var areas = await areasQuery
            .OrderBy(x => x.DireccionNombre)
            .ThenBy(x => x.Nombre)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var items = new List<MetaAreaListItemViewModel>();

        foreach (var area in areas)
        {
            var runtime = await ConstruirRuntimeAsync(
                esquemaId.Value,
                area.AreaId,
                cancellationToken);

            var empleadosIncluidos = runtime?.Empleados.Count ?? 0;
            var kpiGroups = runtime?.Asignaciones
                .GroupBy(x => x.KpiId)
                .ToList() ?? new List<IGrouping<int, AsignacionRuntime>>();

            items.Add(new MetaAreaListItemViewModel
            {
                AreaId = area.AreaId,
                Codigo = area.Codigo,
                Nombre = area.Nombre,
                DireccionNombre = area.DireccionNombre,
                TotalEmpleados = area.TotalEmpleados,
                EmpleadosIncluidos = empleadosIncluidos,
                EmpleadosExcluidos = runtime?.EmpleadosExcluidos ?? area.TotalEmpleados,
                KpisAsignados = kpiGroups.Count,
                KpisConCoberturaCompleta = kpiGroups.Count(g =>
                    empleadosIncluidos > 0 &&
                    g.Select(x => x.EmpleadoId).Distinct().Count() == empleadosIncluidos)
            });
        }

        return View(new MetaAreaIndexViewModel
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
    // CONFIGURACIÓN MASIVA DE METAS POR ÁREA
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> Configure(
        int esquemaId,
        int areaId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken)) return Forbid();

        var model = await ConstruirModeloAsync(
            esquemaId,
            areaId,
            cancellationToken);

        return model is null
            ? NotFound()
            : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> Configure(
        MetaAreaConfigViewModel posted,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(posted.AreaId, cancellationToken)) return Forbid();

        var model = await ConstruirModeloAsync(
            posted.EsquemaEvaluacionId,
            posted.AreaId,
            cancellationToken);

        if (model is null)
            return NotFound();

        var postedByKey = (posted.Metas ?? new())
            .GroupBy(x => (x.KpiId, x.PeriodoId))
            .ToDictionary(x => x.Key, x => x.First());

        foreach (var linea in model.Metas)
        {
            if (!linea.PuedeEditar)
                continue;

            if (!postedByKey.TryGetValue(
                (linea.KpiId, linea.PeriodoId),
                out var input))
            {
                continue;
            }

            linea.TipoComparacion =
                (input.TipoComparacion ?? string.Empty).Trim();
            linea.ValorObjetivo = input.ValorObjetivo;
            linea.ValorMinimo = input.ValorMinimo;
            linea.ValorMaximo = input.ValorMaximo;
            linea.Descripcion = string.IsNullOrWhiteSpace(input.Descripcion)
                ? null
                : input.Descripcion.Trim();
        }

        ValidarMetas(model.Metas);

        if (!ModelState.IsValid)
            return View(model);

        var runtime = await ConstruirRuntimeAsync(
            model.EsquemaEvaluacionId,
            model.AreaId,
            cancellationToken);

        if (runtime is null)
            return NotFound();

        if (runtime.Empleados.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El área no tiene empleados elegibles para aplicar metas por área.");
            return View(model);
        }

        var periodoIds = model.Metas
            .Select(x => x.PeriodoId)
            .Distinct()
            .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x => periodoIds.Contains(x.PeriodoId))
            .ToDictionaryAsync(x => x.PeriodoId, cancellationToken);

        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        try
        {
            var lineasProcesadas = 0;
            var empleadosActualizados = new HashSet<int>();

            foreach (var linea in model.Metas.Where(x => x.PuedeEditar))
            {
                if (!periodos.TryGetValue(linea.PeriodoId, out var periodo))
                    continue;

                if (periodo.Estado != EstadoPeriodo.Abierto)
                    continue;

                var configurada = TieneContenido(linea);

                // Si cada empleado tiene actualmente una meta distinta,
                // una línea vacía significa "no reemplazar las excepciones".
                if (!configurada && linea.EstadoArea == "Diferente")
                    continue;

                var targets = runtime.Asignaciones
                    .Where(x => x.KpiId == linea.KpiId)
                    .GroupBy(x => x.EmpleadoId)
                    .Select(x => x
                        .OrderByDescending(a => a.VigenciaDesde)
                        .First())
                    .ToList();

                if (targets.Count != runtime.Empleados.Count)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"{linea.KpiCodigo} - {linea.KpiNombre}: no tiene cobertura completa en el área. Corrija primero la asignación de KPI por área.");
                    continue;
                }

                TipoComparacionMeta comparacion = default;
                if (configurada)
                {
                    comparacion = Enum.Parse<TipoComparacionMeta>(
                        linea.TipoComparacion,
                        ignoreCase: true);
                }

                foreach (var target in targets)
                {
                    var actual = await _context.KPIsMetas
                        .Where(x =>
                            x.Activo &&
                            x.PerfilComponenteId == target.PerfilComponenteId &&
                            x.KpiId == linea.KpiId &&
                            x.PeriodoId == linea.PeriodoId &&
                            x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                            x.EmpleadoId == target.EmpleadoId)
                        .OrderByDescending(x => x.Version)
                        .FirstOrDefaultAsync(cancellationToken);

                    if (!configurada)
                    {
                        if (actual is null)
                            continue;

                        var usada = await _context.EvaluacionesKPIs
                            .AsNoTracking()
                            .AnyAsync(x => x.KpiMetaId == actual.KpiMetaId, cancellationToken);

                        if (usada)
                        {
                            ModelState.AddModelError(
                                string.Empty,
                                $"{linea.KpiCodigo} / {linea.PeriodoNombre}: no se puede quitar la meta porque al menos una evaluación del área ya la utiliza.");
                            continue;
                        }

                        actual.Activo = false;
                        SetAuditModification(actual);
                        empleadosActualizados.Add(target.EmpleadoId);
                        continue;
                    }

                    if (actual is not null)
                    {
                        var usada = await _context.EvaluacionesKPIs
                            .AsNoTracking()
                            .AnyAsync(x => x.KpiMetaId == actual.KpiMetaId, cancellationToken);

                        if (!usada)
                        {
                            AplicarValores(actual, linea, comparacion);
                            SetAuditModification(actual);
                            empleadosActualizados.Add(target.EmpleadoId);
                            continue;
                        }

                        actual.Activo = false;
                        SetAuditModification(actual);
                    }

                    var ultimaVersion = await _context.KPIsMetas
                        .AsNoTracking()
                        .Where(x =>
                            x.PerfilComponenteId == target.PerfilComponenteId &&
                            x.KpiId == linea.KpiId &&
                            x.PeriodoId == linea.PeriodoId &&
                            x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                            x.EmpleadoId == target.EmpleadoId)
                        .Select(x => (int?)x.Version)
                        .MaxAsync(cancellationToken) ?? 0;

                    var nueva = new KpiMeta
                    {
                        KpiId = linea.KpiId,
                        PerfilComponenteId = target.PerfilComponenteId,
                        PeriodoId = linea.PeriodoId,
                        TipoSujeto = TipoSujetoMedicion.Empleado,
                        AreaId = null,
                        EmpleadoId = target.EmpleadoId,
                        Version = ultimaVersion + 1,
                        VigenciaDesde = periodo.FechaInicio,
                        VigenciaHasta = periodo.FechaFin,
                        Activo = true
                    };

                    AplicarValores(nueva, linea, comparacion);
                    SetAuditCreation(nueva);
                    _context.KPIsMetas.Add(nueva);
                    empleadosActualizados.Add(target.EmpleadoId);
                }

                lineasProcesadas++;
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync(cancellationToken);
                return View(model);
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            SetUiMessage(
                "success",
                "Metas por área guardadas",
                $"La configuración de {model.AreaNombre} fue aplicada a {empleadosActualizados.Count} empleado(s) en {lineasProcesadas} combinación(es) KPI/período. Las excepciones individuales pueden modificarse después desde Metas por KPI.");

            return RedirectToAction(nameof(Index), new
            {
                esquemaId = model.EsquemaEvaluacionId
            });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);

            ModelState.AddModelError(
                string.Empty,
                "No fue posible guardar las metas por área. Verifique que el período continúe abierto y actualice la pantalla antes de volver a intentar.");

            return View(model);
        }
    }

    // =========================================================
    // CONSTRUCCIÓN DE MODELO
    // =========================================================

    private async Task<MetaAreaConfigViewModel?> ConstruirModeloAsync(
        int esquemaId,
        int areaId,
        CancellationToken cancellationToken)
    {
        var runtime = await ConstruirRuntimeAsync(
            esquemaId,
            areaId,
            cancellationToken);

        if (runtime is null)
            return null;

        var model = new MetaAreaConfigViewModel
        {
            EsquemaEvaluacionId = runtime.EsquemaEvaluacionId,
            AreaId = runtime.AreaId,
            EsquemaCodigo = runtime.EsquemaCodigo,
            EsquemaNombre = runtime.EsquemaNombre,
            AreaCodigo = runtime.AreaCodigo,
            AreaNombre = runtime.AreaNombre,
            DireccionNombre = runtime.DireccionNombre,
            VigenciaDesde = runtime.VigenciaDesde,
            VigenciaHasta = runtime.VigenciaHasta,
            EmpleadosIncluidos = runtime.Empleados.Count,
            EmpleadosExcluidos = runtime.EmpleadosExcluidos,
            Perfiles = runtime.Perfiles
                .OrderBy(x => x.Codigo)
                .Select(x => new MetaAreaPerfilViewModel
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

        var kpisDb = await _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo && kpiIds.Contains(x.KpiId))
            .OrderBy(x => x.Codigo)
            .Select(x => new KpiLite
            {
                KpiId = x.KpiId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Periodicidad = x.Periodicidad.ToString()
            })
            .ToListAsync(cancellationToken);

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                x.FechaInicio >= runtime.VigenciaDesde &&
                x.FechaFin <= (runtime.VigenciaHasta ?? new DateOnly(9999, 12, 31)))
            .OrderBy(x => x.FechaInicio)
            .ThenBy(x => x.NumeroPeriodo)
            .ToListAsync(cancellationToken);

        var periodoIds = periodos.Select(x => x.PeriodoId).ToArray();
        var empleadoIds = runtime.Empleados.Select(x => x.EmpleadoId).ToArray();

        var metas = periodoIds.Length == 0
            ? new List<KpiMeta>()
            : await _context.KPIsMetas
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    empleadoIds.Contains(x.EmpleadoId.Value) &&
                    kpiIds.Contains(x.KpiId) &&
                    x.PeriodoId.HasValue &&
                    periodoIds.Contains(x.PeriodoId.Value))
                .ToListAsync(cancellationToken);

        foreach (var kpi in kpisDb)
        {
            var targets = runtime.Asignaciones
                .Where(x => x.KpiId == kpi.KpiId)
                .GroupBy(x => x.EmpleadoId)
                .Select(x => x.OrderByDescending(a => a.VigenciaDesde).First())
                .ToList();

            var totalConKpi = targets.Count;
            var coberturaCompleta =
                runtime.Empleados.Count > 0 &&
                totalConKpi == runtime.Empleados.Count;

            var componente = targets
                .GroupBy(x => new { x.ComponenteNombre, x.ComponenteOrden })
                .OrderByDescending(x => x.Count())
                .Select(x => x.Key)
                .FirstOrDefault();

            var componenteNombre = componente?.ComponenteNombre ?? "Sin componente";
            var componenteOrden = componente?.ComponenteOrden ?? int.MaxValue;

            var kpiVm = new MetaAreaKpiViewModel
            {
                KpiId = kpi.KpiId,
                Codigo = kpi.Codigo,
                Nombre = kpi.Nombre,
                Periodicidad = kpi.Periodicidad,
                ComponenteNombre = componenteNombre,
                ComponenteOrden = componenteOrden,
                EmpleadosConKpi = totalConKpi,
                TotalEmpleados = runtime.Empleados.Count
            };

            var periodosKpi = periodos
                .Where(x => string.Equals(
                    x.Periodicidad.ToString(),
                    kpi.Periodicidad,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var periodo in periodosKpi)
            {
                var metasTarget = new List<KpiMeta>();

                foreach (var target in targets)
                {
                    var meta = metas
                        .Where(x =>
                            x.EmpleadoId == target.EmpleadoId &&
                            x.PerfilComponenteId == target.PerfilComponenteId &&
                            x.KpiId == kpi.KpiId &&
                            x.PeriodoId == periodo.PeriodoId)
                        .OrderByDescending(x => x.Version)
                        .FirstOrDefault();

                    if (meta is not null)
                        metasTarget.Add(meta);
                }

                var referencia = metasTarget.FirstOrDefault();
                var todasIguales = referencia is not null &&
                    metasTarget.All(x => MetasEquivalentes(referencia, x));

                var completa =
                    coberturaCompleta &&
                    metasTarget.Count == runtime.Empleados.Count;

                var estado = metasTarget.Count == 0
                    ? "Pendiente"
                    : !todasIguales
                        ? "Diferente"
                        : completa
                            ? "Configurado"
                            : "Parcial";

                var usarReferencia = referencia is not null && todasIguales;
                var index = model.Metas.Count;

                model.Metas.Add(new MetaAreaLineaViewModel
                {
                    KpiId = kpi.KpiId,
                    PeriodoId = periodo.PeriodoId,
                    KpiCodigo = kpi.Codigo,
                    KpiNombre = kpi.Nombre,
                    PeriodoNombre = periodo.Nombre,
                    EstadoPeriodo = periodo.Estado.ToString(),
                    EstadoArea = estado,
                    TotalEmpleados = runtime.Empleados.Count,
                    TotalConMeta = metasTarget.Count,
                    CoberturaCompleta = coberturaCompleta,
                    TipoComparacion = usarReferencia
                        ? referencia!.TipoComparacion.ToString()
                        : string.Empty,
                    ValorObjetivo = usarReferencia
                        ? referencia!.ValorObjetivo
                        : null,
                    ValorMinimo = usarReferencia
                        ? referencia!.ValorMinimo
                        : null,
                    ValorMaximo = usarReferencia
                        ? referencia!.ValorMaximo
                        : null,
                    Descripcion = usarReferencia
                        ? referencia!.Descripcion
                        : null,
                    PuedeEditar =
                        coberturaCompleta &&
                        periodo.Estado == EstadoPeriodo.Abierto
                });

                kpiVm.IndicesMetas.Add(index);
            }

            model.Kpis.Add(kpiVm);
        }

        model.Kpis = model.Kpis
            .OrderBy(x => x.ComponenteOrden)
            .ThenBy(x => x.ComponenteNombre)
            .ThenBy(x => x.Codigo)
            .ToList();

        return model;
    }

    private async Task<AreaRuntime?> ConstruirRuntimeAsync(
        int esquemaId,
        int areaId,
        CancellationToken cancellationToken)
    {
        var esquema = await _context.EsquemasEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.EsquemaEvaluacionId == esquemaId && x.Activo)
            .Select(x => new
            {
                x.EsquemaEvaluacionId,
                x.Codigo,
                x.Nombre,
                x.VigenciaDesde,
                x.VigenciaHasta
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (esquema is null)
            return null;

        var area = await _context.Areas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.AreaId == areaId && x.Activo)
            .Select(x => new
            {
                x.AreaId,
                x.Codigo,
                x.Nombre,
                DireccionNombre = x.Direccion.Nombre
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (area is null)
            return null;

        var empleadosDb = await _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo && x.AreaId == areaId)
            .Select(x => new
            {
                x.EmpleadoId,
                x.Codigo,
                Nombre = x.NombreCompleto
            })
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var empleadoIds = empleadosDb.Select(x => x.EmpleadoId).ToArray();
        var finEsquema = esquema.VigenciaHasta ?? new DateOnly(9999, 12, 31);

        var niveles = empleadoIds.Length == 0
            ? new List<EmpleadoNivelLite>()
            : await _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId) &&
                    x.Activo &&
                    x.VigenciaDesde <= finEsquema &&
                    (!x.VigenciaHasta.HasValue || x.VigenciaHasta.Value >= esquema.VigenciaDesde))
                .OrderByDescending(x => x.VigenciaDesde)
                .Select(x => new EmpleadoNivelLite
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
                x => x.OrderByDescending(n => n.VigenciaDesde).First().NivelOrganizacionalId);

        var perfilesDb = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.EsquemaEvaluacionId == esquemaId &&
                x.Activo &&
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.NivelOrganizacionalId.HasValue)
            .Select(x => new PerfilRuntime
            {
                PerfilEvaluacionId = x.PerfilEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                NivelOrganizacionalId = x.NivelOrganizacionalId!.Value,
                NivelNombre = x.NivelOrganizacional != null
                    ? x.NivelOrganizacional.Nombre
                    : string.Empty
            })
            .ToListAsync(cancellationToken);

        var perfilesPorNivel = perfilesDb
            .GroupBy(x => x.NivelOrganizacionalId)
            .ToDictionary(x => x.Key, x => x.ToList());

        var empleados = new List<EmpleadoRuntime>();
        var excluidos = 0;

        foreach (var empleado in empleadosDb)
        {
            if (!nivelPorEmpleado.TryGetValue(empleado.EmpleadoId, out var nivelId) ||
                !perfilesPorNivel.TryGetValue(nivelId, out var perfilesNivel) ||
                perfilesNivel.Count != 1)
            {
                excluidos++;
                continue;
            }

            var perfil = perfilesNivel[0];
            empleados.Add(new EmpleadoRuntime
            {
                EmpleadoId = empleado.EmpleadoId,
                Codigo = empleado.Codigo,
                Nombre = empleado.Nombre,
                PerfilEvaluacionId = perfil.PerfilEvaluacionId
            });
        }

        var perfilIds = empleados
            .Select(x => x.PerfilEvaluacionId)
            .Distinct()
            .ToArray();

        var pcs = perfilIds.Length == 0
            ? new List<PerfilComponenteRuntime>()
            : await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    perfilIds.Contains(x.PerfilEvaluacionId) &&
                    x.Activo)
                .Select(x => new PerfilComponenteRuntime
                {
                    PerfilComponenteId = x.PerfilComponenteId,
                    PerfilEvaluacionId = x.PerfilEvaluacionId,
                    ComponenteNombre = x.ComponenteEvaluacion.Nombre,
                    ComponenteOrden = x.ComponenteEvaluacion.Orden
                })
                .ToListAsync(cancellationToken);

        var pcById = pcs.ToDictionary(x => x.PerfilComponenteId);
        var pcIds = pcs.Select(x => x.PerfilComponenteId).ToArray();
        var empleadosIncluidosIds = empleados.Select(x => x.EmpleadoId).ToArray();
        var perfilPorEmpleado = empleados.ToDictionary(x => x.EmpleadoId, x => x.PerfilEvaluacionId);

        var asignacionesDb = empleadosIncluidosIds.Length == 0 || pcIds.Length == 0
            ? new List<AsignacionLite>()
            : await _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    empleadosIncluidosIds.Contains(x.EmpleadoId.Value) &&
                    x.PerfilComponenteId.HasValue &&
                    pcIds.Contains(x.PerfilComponenteId.Value) &&
                    x.VigenciaDesde <= finEsquema &&
                    (!x.VigenciaHasta.HasValue || x.VigenciaHasta.Value >= esquema.VigenciaDesde))
                .Select(x => new AsignacionLite
                {
                    EmpleadoId = x.EmpleadoId!.Value,
                    PerfilComponenteId = x.PerfilComponenteId!.Value,
                    KpiId = x.KpiId,
                    VigenciaDesde = x.VigenciaDesde
                })
                .ToListAsync(cancellationToken);

        var asignaciones = asignacionesDb
            .Where(x =>
                pcById.TryGetValue(x.PerfilComponenteId, out var pc) &&
                perfilPorEmpleado.TryGetValue(x.EmpleadoId, out var perfilId) &&
                pc.PerfilEvaluacionId == perfilId)
            .Select(x => new AsignacionRuntime
            {
                EmpleadoId = x.EmpleadoId,
                PerfilComponenteId = x.PerfilComponenteId,
                KpiId = x.KpiId,
                VigenciaDesde = x.VigenciaDesde,
                ComponenteNombre = pcById[x.PerfilComponenteId].ComponenteNombre,
                ComponenteOrden = pcById[x.PerfilComponenteId].ComponenteOrden
            })
            .ToList();

        var perfilesUsados = perfilesDb
            .Where(x => perfilIds.Contains(x.PerfilEvaluacionId))
            .ToList();

        foreach (var perfil in perfilesUsados)
        {
            perfil.TotalEmpleados = empleados.Count(x =>
                x.PerfilEvaluacionId == perfil.PerfilEvaluacionId);
        }

        return new AreaRuntime
        {
            EsquemaEvaluacionId = esquema.EsquemaEvaluacionId,
            EsquemaCodigo = esquema.Codigo,
            EsquemaNombre = esquema.Nombre,
            VigenciaDesde = esquema.VigenciaDesde,
            VigenciaHasta = esquema.VigenciaHasta,
            AreaId = area.AreaId,
            AreaCodigo = area.Codigo,
            AreaNombre = area.Nombre,
            DireccionNombre = area.DireccionNombre,
            Empleados = empleados,
            EmpleadosExcluidos = excluidos,
            Perfiles = perfilesUsados,
            Asignaciones = asignaciones
        };
    }

    // =========================================================
    // VALIDACIÓN Y UTILIDADES
    // =========================================================

    private void ValidarMetas(IEnumerable<MetaAreaLineaViewModel> metas)
    {
        foreach (var linea in metas.Where(x => x.PuedeEditar && TieneContenido(x)))
        {
            if (!Enum.TryParse<TipoComparacionMeta>(
                linea.TipoComparacion,
                ignoreCase: true,
                out var comparacion))
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"{linea.KpiCodigo} / {linea.PeriodoNombre}: seleccione un tipo de comparación.");
                continue;
            }

            switch (comparacion)
            {
                case TipoComparacionMeta.MayorIgual:
                case TipoComparacionMeta.MenorIgual:
                case TipoComparacionMeta.Igual:
                    if (!linea.ValorObjetivo.HasValue)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{linea.KpiCodigo} / {linea.PeriodoNombre}: el valor objetivo es obligatorio.");
                    }

                    linea.ValorMinimo = null;
                    linea.ValorMaximo = null;
                    break;

                case TipoComparacionMeta.Entre:
                    if (!linea.ValorMinimo.HasValue || !linea.ValorMaximo.HasValue)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{linea.KpiCodigo} / {linea.PeriodoNombre}: debe indicar valor mínimo y máximo.");
                    }
                    else if (linea.ValorMaximo < linea.ValorMinimo)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{linea.KpiCodigo} / {linea.PeriodoNombre}: el valor máximo no puede ser menor que el mínimo.");
                    }

                    linea.ValorObjetivo = null;
                    break;
            }
        }
    }

    private static bool TieneContenido(MetaAreaLineaViewModel linea)
    {
        return !string.IsNullOrWhiteSpace(linea.TipoComparacion) ||
               linea.ValorObjetivo.HasValue ||
               linea.ValorMinimo.HasValue ||
               linea.ValorMaximo.HasValue ||
               !string.IsNullOrWhiteSpace(linea.Descripcion);
    }

    private static bool MetasEquivalentes(KpiMeta izquierda, KpiMeta derecha)
    {
        return izquierda.TipoComparacion == derecha.TipoComparacion &&
               izquierda.ValorObjetivo == derecha.ValorObjetivo &&
               izquierda.ValorMinimo == derecha.ValorMinimo &&
               izquierda.ValorMaximo == derecha.ValorMaximo &&
               string.Equals(
                   izquierda.Descripcion?.Trim(),
                   derecha.Descripcion?.Trim(),
                   StringComparison.Ordinal);
    }

    private static void AplicarValores(
        KpiMeta meta,
        MetaAreaLineaViewModel linea,
        TipoComparacionMeta comparacion)
    {
        meta.TipoComparacion = comparacion;
        meta.ValorObjetivo = comparacion == TipoComparacionMeta.Entre
            ? null
            : linea.ValorObjetivo;
        meta.ValorMinimo = comparacion == TipoComparacionMeta.Entre
            ? linea.ValorMinimo
            : null;
        meta.ValorMaximo = comparacion == TipoComparacionMeta.Entre
            ? linea.ValorMaximo
            : null;
        meta.Descripcion = string.IsNullOrWhiteSpace(linea.Descripcion)
            ? null
            : linea.Descripcion.Trim();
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

    private static void SetPropertyIfExists(
        object entity,
        string propertyName,
        object? value)
    {
        var property = entity.GetType().GetProperty(propertyName);
        if (property is null || !property.CanWrite)
            return;

        property.SetValue(entity, value);
    }

    private void SetUiMessage(string type, string title, string message)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = message;
    }

    // =========================================================
    // TIPOS INTERNOS
    // =========================================================

    private sealed class EmpleadoNivelLite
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
        public int PerfilEvaluacionId { get; set; }
    }

    private sealed class PerfilRuntime
    {
        public int PerfilEvaluacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int NivelOrganizacionalId { get; set; }
        public string NivelNombre { get; set; } = string.Empty;
        public int TotalEmpleados { get; set; }
    }

    private sealed class PerfilComponenteRuntime
    {
        public int PerfilComponenteId { get; set; }
        public int PerfilEvaluacionId { get; set; }
        public string ComponenteNombre { get; set; } = string.Empty;
        public int ComponenteOrden { get; set; }
    }

    private sealed class AsignacionLite
    {
        public int EmpleadoId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }

    private sealed class AsignacionRuntime
    {
        public int EmpleadoId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
        public string ComponenteNombre { get; set; } = string.Empty;
        public int ComponenteOrden { get; set; }
    }

    private sealed class KpiLite
    {
        public int KpiId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Periodicidad { get; set; } = string.Empty;
    }

    private sealed class AreaRuntime
    {
        public int EsquemaEvaluacionId { get; set; }
        public string EsquemaCodigo { get; set; } = string.Empty;
        public string EsquemaNombre { get; set; } = string.Empty;
        public DateOnly VigenciaDesde { get; set; }
        public DateOnly? VigenciaHasta { get; set; }

        public int AreaId { get; set; }
        public string AreaCodigo { get; set; } = string.Empty;
        public string AreaNombre { get; set; } = string.Empty;
        public string DireccionNombre { get; set; } = string.Empty;

        public int EmpleadosExcluidos { get; set; }
        public List<EmpleadoRuntime> Empleados { get; set; } = new();
        public List<PerfilRuntime> Perfiles { get; set; } = new();
        public List<AsignacionRuntime> Asignaciones { get; set; } = new();
    }
}
