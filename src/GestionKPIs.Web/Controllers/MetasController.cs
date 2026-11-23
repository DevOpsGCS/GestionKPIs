using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.Metas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class MetasController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public MetasController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }


    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Meta.Listar)]
    public async Task<IActionResult> Index(
        CancellationToken cancellationToken = default)
    {
        var perfiles = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .Select(x => new
            {
                x.PerfilEvaluacionId,
                x.EsquemaEvaluacionId,
                x.Codigo,
                x.Nombre,
                x.TipoSujeto,
                x.NivelOrganizacionalId
            })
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

        var items = new List<MetaPerfilItemViewModel>();

        foreach (var perfil in perfiles)
        {
            if (!esquemas.TryGetValue(
                perfil.EsquemaEvaluacionId,
                out var esquema))
            {
                continue;
            }

            var sujetos = await ObtenerSujetosBaseAsync(
                perfil.TipoSujeto,
                perfil.NivelOrganizacionalId,
                esquema.VigenciaDesde,
                esquema.VigenciaHasta,
                cancellationToken);

            await AplicarEstadoMetasAsync(
                perfil.PerfilEvaluacionId,
                perfil.TipoSujeto,
                sujetos,
                esquema.VigenciaDesde,
                esquema.VigenciaHasta,
                cancellationToken);

            var tieneKpisComunes = await (
                from pc in _context.PerfilesComponentes.AsNoTracking()
                join pck in _context.PerfilesComponentesKPIs.AsNoTracking()
                    on pc.PerfilComponenteId equals pck.PerfilComponenteId
                where pc.PerfilEvaluacionId == perfil.PerfilEvaluacionId
                select pck.PerfilComponenteKpiId
            ).AnyAsync(cancellationToken);

            items.Add(new MetaPerfilItemViewModel
            {
                PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                Codigo = perfil.Codigo,
                Nombre = perfil.Nombre,
                TipoSujeto = perfil.TipoSujeto.ToString(),
                EsquemaCodigo = esquema.Codigo,
                VigenciaDesde = esquema.VigenciaDesde,
                VigenciaHasta = esquema.VigenciaHasta,
                TotalSujetos = sujetos.Count,
                SujetosConfigurados = sujetos.Count(x =>
                    x.EstadoMetas == "Configurado"),
                SujetosParciales = sujetos.Count(x =>
                    x.EstadoMetas == "Parcial"),
                TieneKpisComunes = tieneKpisComunes
            });
        }

        return View(new MetaPerfilesViewModel
        {
            Items = items
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Meta.Listar)]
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
                x => x.EsquemaEvaluacionId ==
                     perfil.EsquemaEvaluacionId,
                cancellationToken);

        if (esquema is null)
            return NotFound();

        var items = await ObtenerSujetosBaseAsync(
            perfil.TipoSujeto,
            perfil.NivelOrganizacionalId,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal)
        {
            if (!scope.AreaId.HasValue) items.Clear();
            else if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
                items = items.Where(x => x.SujetoId == scope.AreaId.Value).ToList();
            else
            {
                var areaPermitidaId = scope.AreaId.Value;
                var permitidos = await _context.Empleados.AsNoTracking()
                    .Where(x => x.Activo && x.AreaId == areaPermitidaId)
                    .Select(x => x.EmpleadoId).ToArrayAsync(cancellationToken);
                items = items.Where(x => permitidos.Contains(x.SujetoId)).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();

            items = items
                .Where(x =>
                    x.Codigo.Contains(
                        term,
                        StringComparison.OrdinalIgnoreCase) ||
                    x.Nombre.Contains(
                        term,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        await AplicarEstadoMetasAsync(
            perfil.PerfilEvaluacionId,
            perfil.TipoSujeto,
            items,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var estadoFiltro =
            string.Equals(
                estado,
                "Configurados",
                StringComparison.OrdinalIgnoreCase)
                ? "Configurados"
                : string.Equals(
                    estado,
                    "Pendientes",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Pendientes"
                    : "Todos";

        if (estadoFiltro == "Configurados")
        {
            items = items
                .Where(x =>
                    x.EstadoMetas == "Configurado")
                .ToList();
        }
        else if (estadoFiltro == "Pendientes")
        {
            // "Pendientes" incluye tanto los sujetos sin ninguna
            // meta como los parcialmente configurados.
            items = items
                .Where(x =>
                    x.EstadoMetas != "Configurado")
                .ToList();
        }

        var total = items.Count;

        // El resumen refleja el resultado visible después de
        // aplicar búsqueda + filtro de estado.
        var totalConfigurados =
            items.Count(x => x.EstadoMetas == "Configurado");
        var totalParciales =
            items.Count(x => x.EstadoMetas == "Parcial");
        var totalPendientes =
            items.Count(x => x.EstadoMetas == "Pendiente");

        var totalPaginas =
            total == 0
                ? 0
                : (int)Math.Ceiling(total / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var pageItems = items
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return View(new MetaSujetosViewModel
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
            TotalConfigurados = totalConfigurados,
            TotalParciales = totalParciales,
            TotalPendientes = totalPendientes
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> ConfigureCommon(
        int perfilId,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model = await ConstruirConfiguracionComunAsync(
            perfilId,
            cancellationToken);

        return model is null
            ? NotFound()
            : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> ConfigureCommon(
        MetaCommonConfigureViewModel posted,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model = await ConstruirConfiguracionComunAsync(
            posted.PerfilEvaluacionId,
            cancellationToken);

        if (model is null)
            return NotFound();

        var postedByKey = (posted.Metas ?? new())
            .GroupBy(x => Key(
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId))
            .ToDictionary(
                g => g.Key,
                g => g.First());

        foreach (var linea in model.Metas)
        {
            if (!linea.PuedeEditar)
                continue;

            if (!postedByKey.TryGetValue(
                Key(
                    linea.PerfilComponenteId,
                    linea.KpiId,
                    linea.PeriodoId),
                out var input))
            {
                continue;
            }

            linea.TipoComparacion =
                (input.TipoComparacion ?? string.Empty).Trim();

            linea.ValorObjetivo =
                input.ValorObjetivo;

            linea.ValorMinimo =
                input.ValorMinimo;

            linea.ValorMaximo =
                input.ValorMaximo;

            linea.Descripcion =
                string.IsNullOrWhiteSpace(input.Descripcion)
                    ? null
                    : input.Descripcion.Trim();
        }

        ValidarMetas(model);

        if (!ModelState.IsValid)
            return View(model);

        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId ==
                     model.PerfilEvaluacionId,
                cancellationToken);

        if (perfil is null)
            return NotFound();

        var sujetos = await ObtenerSujetosBaseAsync(
            perfil.TipoSujeto,
            perfil.NivelOrganizacionalId,
            model.VigenciaDesde,
            model.VigenciaHasta,
            cancellationToken);

        if (sujetos.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El perfil no tiene sujetos vigentes a los que aplicar las metas comunes.");

            return View(model);
        }

        var periodoIds = model.Metas
            .Select(x => x.PeriodoId)
            .Distinct()
            .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x => periodoIds.Contains(x.PeriodoId))
            .ToDictionaryAsync(
                x => x.PeriodoId,
                cancellationToken);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            foreach (var linea in model.Metas
                .Where(x => x.PuedeEditar))
            {
                var configurada =
                    TieneContenido(linea);

                // Cuando las metas actuales son diferentes entre sujetos,
                // los campos se muestran vacíos. Si el usuario no escribe
                // una nueva meta, no interpretamos ese vacío como eliminación.
                if (!configurada &&
                    linea.EstadoComun == "Diferente")
                {
                    continue;
                }

                foreach (var sujeto in sujetos)
                {
                    var actual =
                        await ObtenerMetaActivaSujetoAsync(
                            linea,
                            perfil.TipoSujeto,
                            sujeto.SujetoId,
                            cancellationToken);

                    if (!configurada)
                    {
                        if (actual is null)
                            continue;

                        var usada = await _context.EvaluacionesKPIs
                            .AsNoTracking()
                            .AnyAsync(
                                x => x.KpiMetaId ==
                                     actual.KpiMetaId,
                                cancellationToken);

                        if (usada)
                        {
                            ModelState.AddModelError(
                                string.Empty,
                                $"{linea.PeriodoNombre}: no se puede quitar la meta común porque al menos una meta de un sujeto ya está asociada a una evaluación.");
                            continue;
                        }

                        actual.Activo = false;
                        SetAuditModification(actual);
                        continue;
                    }

                    var comparacion =
                        Enum.Parse<TipoComparacionMeta>(
                            linea.TipoComparacion,
                            ignoreCase: true);

                    if (actual is not null)
                    {
                        var usada = await _context.EvaluacionesKPIs
                            .AsNoTracking()
                            .AnyAsync(
                                x => x.KpiMetaId ==
                                     actual.KpiMetaId,
                                cancellationToken);

                        if (!usada)
                        {
                            AplicarValores(
                                actual,
                                linea,
                                comparacion);

                            SetAuditModification(actual);
                            continue;
                        }

                        actual.Activo = false;
                        SetAuditModification(actual);
                    }

                    if (!periodos.TryGetValue(
                        linea.PeriodoId,
                        out var periodo))
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"No se encontró el período {linea.PeriodoNombre}.");
                        continue;
                    }

                    var ultimaVersion =
                        await VersionMaximaSujetoAsync(
                            linea,
                            perfil.TipoSujeto,
                            sujeto.SujetoId,
                            cancellationToken);

                    var nueva = new KpiMeta
                    {
                        KpiId = linea.KpiId,
                        PerfilComponenteId =
                            linea.PerfilComponenteId,
                        PeriodoId =
                            linea.PeriodoId,
                        TipoSujeto =
                            perfil.TipoSujeto,
                        AreaId =
                            perfil.TipoSujeto ==
                            TipoSujetoMedicion.Area
                                ? sujeto.SujetoId
                                : null,
                        EmpleadoId =
                            perfil.TipoSujeto ==
                            TipoSujetoMedicion.Empleado
                                ? sujeto.SujetoId
                                : null,
                        Version =
                            ultimaVersion + 1,
                        VigenciaDesde =
                            periodo.FechaInicio,
                        VigenciaHasta =
                            periodo.FechaFin,
                        Activo = true
                    };

                    AplicarValores(
                        nueva,
                        linea,
                        comparacion);

                    SetAuditCreation(nueva);
                    _context.KPIsMetas.Add(nueva);
                }
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return View(model);
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Metas comunes guardadas",
                $"Las metas comunes fueron aplicadas a {sujetos.Count} sujeto(s) del perfil {model.PerfilCodigo}.");

            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);
            throw;
        }
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> Configure(
        int perfilId,
        int sujetoId,
        CancellationToken cancellationToken = default)
    {
        var perfilAcceso = await _context.PerfilesEvaluacion.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PerfilEvaluacionId == perfilId, cancellationToken);
        if (perfilAcceso is null) return NotFound();
        var acceso = perfilAcceso.TipoSujeto == TipoSujetoMedicion.Area
            ? await _userScope.CanAccessAreaAsync(sujetoId, cancellationToken)
            : await _userScope.CanAccessEmployeeAsync(sujetoId, cancellationToken);
        if (!acceso) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            perfilId,
            sujetoId,
            cancellationToken);

        return model is null
            ? NotFound()
            : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Meta.Configurar)]
    public async Task<IActionResult> Configure(
        MetaConfigureViewModel posted,
        CancellationToken cancellationToken = default)
    {
        var perfilAcceso = await _context.PerfilesEvaluacion.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PerfilEvaluacionId == posted.PerfilEvaluacionId, cancellationToken);
        if (perfilAcceso is null) return NotFound();
        var acceso = perfilAcceso.TipoSujeto == TipoSujetoMedicion.Area
            ? await _userScope.CanAccessAreaAsync(posted.SujetoId, cancellationToken)
            : await _userScope.CanAccessEmployeeAsync(posted.SujetoId, cancellationToken);
        if (!acceso) return Forbid();

        var model = await ConstruirConfiguracionAsync(
            posted.PerfilEvaluacionId,
            posted.SujetoId,
            cancellationToken);

        if (model is null)
            return NotFound();

        var postedByKey = (posted.Metas ?? new())
            .GroupBy(x => Key(
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId))
            .ToDictionary(
                g => g.Key,
                g => g.First());

        foreach (var linea in model.Metas)
        {
            if (!linea.PuedeEditar)
                continue;

            if (!postedByKey.TryGetValue(
                Key(
                    linea.PerfilComponenteId,
                    linea.KpiId,
                    linea.PeriodoId),
                out var input))
            {
                continue;
            }

            linea.TipoComparacion =
                (input.TipoComparacion ?? string.Empty).Trim();

            linea.ValorObjetivo =
                input.ValorObjetivo;

            linea.ValorMinimo =
                input.ValorMinimo;

            linea.ValorMaximo =
                input.ValorMaximo;

            linea.Descripcion =
                string.IsNullOrWhiteSpace(input.Descripcion)
                    ? null
                    : input.Descripcion.Trim();
        }

        ValidarMetas(model);

        if (!ModelState.IsValid)
            return View(model);

        var perfil = await _context.PerfilesEvaluacion
            .AsNoTracking()
            .FirstAsync(
                x => x.PerfilEvaluacionId ==
                     model.PerfilEvaluacionId,
                cancellationToken);

        var tipoSujeto = perfil.TipoSujeto;

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        try
        {
            foreach (var linea in model.Metas
                .Where(x => x.PuedeEditar))
            {
                var configurada =
                    TieneContenido(linea);

                var actual = await ObtenerMetaActivaAsync(
                    model,
                    linea,
                    tipoSujeto,
                    cancellationToken);

                if (!configurada)
                {
                    if (actual is null)
                        continue;

                    var usada = await _context.EvaluacionesKPIs
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.KpiMetaId ==
                                 actual.KpiMetaId,
                            cancellationToken);

                    if (usada)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"La meta de {linea.PeriodoNombre} ya está asociada a una evaluación y no puede eliminarse.");
                        continue;
                    }

                    actual.Activo = false;
                    SetAuditModification(actual);

                    continue;
                }

                var comparacion =
                    Enum.Parse<TipoComparacionMeta>(
                        linea.TipoComparacion,
                        ignoreCase: true);

                if (actual is not null)
                {
                    var usada = await _context.EvaluacionesKPIs
                        .AsNoTracking()
                        .AnyAsync(
                            x => x.KpiMetaId ==
                                 actual.KpiMetaId,
                            cancellationToken);

                    if (!usada)
                    {
                        AplicarValores(
                            actual,
                            linea,
                            comparacion);

                        SetAuditModification(actual);
                        continue;
                    }

                    actual.Activo = false;
                    SetAuditModification(actual);
                }

                var periodo = await _context.Periodos
                    .AsNoTracking()
                    .FirstAsync(
                        x => x.PeriodoId ==
                             linea.PeriodoId,
                        cancellationToken);

                var ultimaVersion = await VersionMaximaAsync(
                    model,
                    linea,
                    tipoSujeto,
                    cancellationToken);

                var nueva = new KpiMeta
                {
                    KpiId = linea.KpiId,
                    PerfilComponenteId =
                        linea.PerfilComponenteId,
                    PeriodoId =
                        linea.PeriodoId,
                    TipoSujeto =
                        tipoSujeto,
                    AreaId =
                        tipoSujeto == TipoSujetoMedicion.Area
                            ? model.SujetoId
                            : null,
                    EmpleadoId =
                        tipoSujeto == TipoSujetoMedicion.Empleado
                            ? model.SujetoId
                            : null,
                    Version =
                        ultimaVersion + 1,
                    VigenciaDesde =
                        periodo.FechaInicio,
                    VigenciaHasta =
                        periodo.FechaFin,
                    Activo =
                        true
                };

                AplicarValores(
                    nueva,
                    linea,
                    comparacion);

                SetAuditCreation(nueva);

                _context.KPIsMetas.Add(nueva);
            }

            if (!ModelState.IsValid)
            {
                await transaction.RollbackAsync(
                    cancellationToken);

                return View(model);
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Metas guardadas",
                $"Las metas de {model.SujetoNombre} para la vigencia {model.VigenciaTexto} fueron guardadas correctamente.");

            return RedirectToAction(
                nameof(Sujetos),
                new
                {
                    perfilId = model.PerfilEvaluacionId
                });
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    private async Task<MetaCommonConfigureViewModel?>
        ConstruirConfiguracionComunAsync(
            int perfilId,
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
                x => x.EsquemaEvaluacionId ==
                     perfil.EsquemaEvaluacionId,
                cancellationToken);

        if (esquema is null)
            return null;

        var sujetos = await ObtenerSujetosBaseAsync(
            perfil.TipoSujeto,
            perfil.NivelOrganizacionalId,
            esquema.VigenciaDesde,
            esquema.VigenciaHasta,
            cancellationToken);

        var model = new MetaCommonConfigureViewModel
        {
            PerfilEvaluacionId =
                perfil.PerfilEvaluacionId,
            PerfilCodigo =
                perfil.Codigo,
            PerfilNombre =
                perfil.Nombre,
            TipoSujeto =
                perfil.TipoSujeto.ToString(),
            EsquemaCodigo =
                esquema.Codigo,
            EsquemaNombre =
                esquema.Nombre,
            VigenciaDesde =
                esquema.VigenciaDesde,
            VigenciaHasta =
                esquema.VigenciaHasta,
            TotalSujetos =
                sujetos.Count
        };

        var componentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == perfilId)
            .OrderBy(x => x.ComponenteEvaluacionId)
            .ToListAsync(cancellationToken);

        if (componentes.Count == 0)
            return model;

        var componenteIds = componentes
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var comunes = await _context.PerfilesComponentesKPIs
            .AsNoTracking()
            .Where(x =>
                componenteIds.Contains(
                    x.PerfilComponenteId))
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.KpiId
            })
            .ToListAsync(cancellationToken);

        if (comunes.Count == 0)
            return model;

        var catalogoComponentes = await _context.ComponentesEvaluacion
            .AsNoTracking()
            .ToDictionaryAsync(
                x => x.ComponenteEvaluacionId,
                x => x.Nombre,
                cancellationToken);

        var kpiIds = comunes
            .Select(x => x.KpiId)
            .Distinct()
            .ToArray();

        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                kpiIds.Contains(x.KpiId))
            .ToDictionaryAsync(
                x => x.KpiId,
                cancellationToken);

        var metodos = await _context.KPIsMetodos
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                kpiIds.Contains(x.KpiId))
            .OrderByDescending(x => x.Version)
            .ToListAsync(cancellationToken);

        var metodoByKpi = metodos
            .GroupBy(x => x.KpiId)
            .ToDictionary(
                g => g.Key,
                g => g.First());

        var inicioVigencia =
            esquema.VigenciaDesde;

        var finVigencia =
            esquema.VigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var periodicidades = kpis.Values
            .Select(x => x.Periodicidad)
            .Distinct()
            .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(x.Periodicidad) &&
                x.FechaInicio >= inicioVigencia &&
                x.FechaFin <= finVigencia)
            .OrderBy(x => x.FechaInicio)
            .ThenBy(x => x.Periodicidad)
            .ThenBy(x => x.NumeroPeriodo)
            .ToListAsync(cancellationToken);

        var periodoIds = periodos
            .Select(x => x.PeriodoId)
            .ToArray();

        var sujetoIds = sujetos
            .Select(x => x.SujetoId)
            .ToArray();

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

        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            metasQuery = metasQuery.Where(x =>
                x.AreaId.HasValue &&
                sujetoIds.Contains(x.AreaId.Value));
        }
        else
        {
            metasQuery = metasQuery.Where(x =>
                x.EmpleadoId.HasValue &&
                sujetoIds.Contains(x.EmpleadoId.Value));
        }

        var metasActuales = await metasQuery
            .ToListAsync(cancellationToken);

        foreach (var componente in componentes)
        {
            var kpisComunesComponente = comunes
                .Where(x =>
                    x.PerfilComponenteId ==
                    componente.PerfilComponenteId)
                .Select(x => x.KpiId)
                .Distinct()
                .ToList();

            if (kpisComunesComponente.Count == 0)
                continue;

            var componenteVm = new MetaComponenteViewModel
            {
                PerfilComponenteId =
                    componente.PerfilComponenteId,
                ComponenteNombre =
                    catalogoComponentes.TryGetValue(
                        componente.ComponenteEvaluacionId,
                        out var nombreComponente)
                            ? nombreComponente
                            : $"Componente {componente.ComponenteEvaluacionId}",
                PesoComponentePct =
                    componente.PesoPct
            };

            foreach (var kpiId in kpisComunesComponente)
            {
                if (!kpis.TryGetValue(kpiId, out var kpi))
                    continue;

                metodoByKpi.TryGetValue(kpiId, out var metodo);

                var kpiVm = new MetaKpiViewModel
                {
                    PerfilComponenteId =
                        componente.PerfilComponenteId,
                    KpiId =
                        kpi.KpiId,
                    KpiCodigo =
                        kpi.Codigo,
                    KpiNombre =
                        kpi.Nombre,
                    Periodicidad =
                        kpi.Periodicidad.ToString(),
                    Metodo =
                        metodo?.TipoMetodo.ToString() ??
                        "Sin método",
                    Habilitado =
                        metodo is not null
                };

                var periodosKpi = periodos
                    .Where(x =>
                        x.Periodicidad == kpi.Periodicidad)
                    .OrderBy(x => x.NumeroPeriodo)
                    .ToList();

                foreach (var periodo in periodosKpi)
                {
                    var metasFila = metasActuales
                        .Where(x =>
                            x.PerfilComponenteId ==
                                componente.PerfilComponenteId &&
                            x.KpiId == kpi.KpiId &&
                            x.PeriodoId == periodo.PeriodoId)
                        .OrderByDescending(x => x.Version)
                        .ToList();

                    var referencia =
                        metasFila.FirstOrDefault();

                    var todasIguales =
                        referencia is not null &&
                        metasFila.All(x =>
                            MetasEquivalentes(
                                referencia,
                                x));

                    var completa =
                        sujetos.Count > 0 &&
                        metasFila.Count == sujetos.Count &&
                        todasIguales;

                    var estadoComun =
                        metasFila.Count == 0
                            ? "Pendiente"
                            : !todasIguales
                                ? "Diferente"
                                : completa
                                    ? "Configurado"
                                    : "Parcial";

                    // Si las existentes coinciden, precargamos ese valor.
                    // Si difieren, dejamos los campos vacíos para evitar
                    // tomar arbitrariamente la meta de un sujeto.
                    var usarReferencia =
                        referencia is not null &&
                        todasIguales;

                    var index = model.Metas.Count;

                    model.Metas.Add(new MetaLineaViewModel
                    {
                        PerfilComponenteId =
                            componente.PerfilComponenteId,
                        KpiId =
                            kpi.KpiId,
                        PeriodoId =
                            periodo.PeriodoId,
                        PeriodoNombre =
                            periodo.Nombre,
                        EstadoPeriodo =
                            periodo.Estado.ToString(),
                        TipoComparacion =
                            usarReferencia
                                ? referencia!.TipoComparacion.ToString()
                                : string.Empty,
                        ValorObjetivo =
                            usarReferencia
                                ? referencia!.ValorObjetivo
                                : null,
                        ValorMinimo =
                            usarReferencia
                                ? referencia!.ValorMinimo
                                : null,
                        ValorMaximo =
                            usarReferencia
                                ? referencia!.ValorMaximo
                                : null,
                        Descripcion =
                            usarReferencia
                                ? referencia!.Descripcion
                                : null,
                        TieneMeta =
                            completa,
                        EstadoComun =
                            estadoComun,
                        Version =
                            usarReferencia
                                ? metasFila.Max(x => x.Version)
                                : 0,
                        PuedeEditar =
                            metodo is not null &&
                            periodo.Estado == EstadoPeriodo.Abierto
                    });

                    kpiVm.IndicesMetas.Add(index);
                }

                componenteVm.Kpis.Add(kpiVm);
            }

            if (componenteVm.Kpis.Count > 0)
                model.Componentes.Add(componenteVm);
        }

        return model;
    }

    private async Task<MetaConfigureViewModel?>
        ConstruirConfiguracionAsync(
            int perfilId,
            int sujetoId,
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
                x => x.EsquemaEvaluacionId ==
                     perfil.EsquemaEvaluacionId,
                cancellationToken);

        if (esquema is null)
            return null;

        var model = new MetaConfigureViewModel
        {
            PerfilEvaluacionId =
                perfil.PerfilEvaluacionId,
            PerfilCodigo =
                perfil.Codigo,
            PerfilNombre =
                perfil.Nombre,
            TipoSujeto =
                perfil.TipoSujeto.ToString(),
            SujetoId =
                sujetoId,
            EsquemaCodigo =
                esquema.Codigo,
            EsquemaNombre =
                esquema.Nombre,
            VigenciaDesde =
                esquema.VigenciaDesde,
            VigenciaHasta =
                esquema.VigenciaHasta
        };

        if (perfil.TipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            var area = await _context.Areas
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.AreaId == sujetoId &&
                        x.Activo,
                    cancellationToken);

            if (area is null)
                return null;

            model.SujetoCodigo =
                area.Codigo;
            model.SujetoNombre =
                area.Nombre;
        }
        else
        {
            var empleado = await _context.Empleados
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.EmpleadoId == sujetoId &&
                        x.Activo,
                    cancellationToken);

            if (empleado is null)
                return null;

            model.SujetoCodigo =
                empleado.Codigo;
            model.SujetoNombre =
                empleado.NombreCompleto;
        }

        var componentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == perfilId)
            .OrderBy(x => x.ComponenteEvaluacionId)
            .ToListAsync(cancellationToken);

        if (componentes.Count == 0)
            return model;

        var componenteIds = componentes
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var catalogoComponentes = await _context.ComponentesEvaluacion
            .AsNoTracking()
            .ToDictionaryAsync(
                x => x.ComponenteEvaluacionId,
                x => x.Nombre,
                cancellationToken);

        var comunes = await _context.PerfilesComponentesKPIs
            .AsNoTracking()
            .Where(x =>
                componenteIds.Contains(
                    x.PerfilComponenteId))
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.KpiId
            })
            .ToListAsync(cancellationToken);

        var inicioVigencia =
            esquema.VigenciaDesde;

        var finVigencia =
            esquema.VigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var especificosQuery =
            _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId.HasValue &&
                    componenteIds.Contains(
                        x.PerfilComponenteId.Value) &&
                    x.VigenciaDesde <= finVigencia &&
                    (x.VigenciaHasta == null ||
                     x.VigenciaHasta >= inicioVigencia));

        if (perfil.TipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            especificosQuery =
                especificosQuery.Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Area &&
                    x.AreaId == sujetoId);
        }
        else
        {
            especificosQuery =
                especificosQuery.Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId == sujetoId);
        }

        var especificos =
            await especificosQuery
                .Select(x => new
                {
                    PerfilComponenteId =
                        x.PerfilComponenteId!.Value,
                    x.KpiId,
                    x.VigenciaDesde
                })
                .ToListAsync(
                    cancellationToken);

        var efectivos =
            new List<(int PerfilComponenteId, int KpiId)>();

        foreach (var componente in componentes)
        {
            var commonForComponent =
                comunes
                    .Where(x =>
                        x.PerfilComponenteId ==
                        componente.PerfilComponenteId)
                    .Select(x =>
                        x.KpiId)
                    .Distinct()
                    .ToList();

            if (commonForComponent.Count > 0)
            {
                efectivos.AddRange(
                    commonForComponent.Select(kpiId =>
                        (
                            componente.PerfilComponenteId,
                            kpiId
                        )));

                continue;
            }

            var specificForComponent =
                especificos
                    .Where(x =>
                        x.PerfilComponenteId ==
                        componente.PerfilComponenteId)
                    .GroupBy(x => x.KpiId)
                    .Select(g =>
                        g.OrderByDescending(x =>
                            x.VigenciaDesde)
                         .First()
                         .KpiId)
                    .ToList();

            efectivos.AddRange(
                specificForComponent.Select(kpiId =>
                    (
                        componente.PerfilComponenteId,
                        kpiId
                    )));
        }

        efectivos = efectivos
            .Distinct()
            .ToList();

        var kpiIds =
            efectivos
                .Select(x => x.KpiId)
                .Distinct()
                .ToArray();

        if (kpiIds.Length == 0)
            return model;

        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x =>
                kpiIds.Contains(x.KpiId) &&
                x.Activo)
            .ToDictionaryAsync(
                x => x.KpiId,
                cancellationToken);

        var metodos = await _context.KPIsMetodos
            .AsNoTracking()
            .Where(x =>
                kpiIds.Contains(x.KpiId) &&
                x.Activo)
            .OrderByDescending(x => x.Version)
            .ToListAsync(cancellationToken);

        var metodoByKpi = metodos
            .GroupBy(x => x.KpiId)
            .ToDictionary(
                g => g.Key,
                g => g.First());

        var periodicidades =
            kpis.Values
                .Select(x => x.Periodicidad)
                .Distinct()
                .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(
                    x.Periodicidad) &&
                x.FechaInicio >= inicioVigencia &&
                x.FechaFin <= finVigencia)
            .OrderBy(x => x.FechaInicio)
            .ThenBy(x => x.Periodicidad)
            .ThenBy(x => x.NumeroPeriodo)
            .ToListAsync(cancellationToken);

        var periodoIds =
            periodos
                .Select(x => x.PeriodoId)
                .ToArray();

        var metasQuery =
            _context.KPIsMetas
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId.HasValue &&
                    componenteIds.Contains(
                        x.PerfilComponenteId.Value) &&
                    x.PeriodoId.HasValue &&
                    periodoIds.Contains(
                        x.PeriodoId.Value) &&
                    kpiIds.Contains(
                        x.KpiId));

        if (perfil.TipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            metasQuery =
                metasQuery.Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Area &&
                    x.AreaId == sujetoId);
        }
        else
        {
            metasQuery =
                metasQuery.Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId == sujetoId);
        }

        var metasActuales =
            await metasQuery
                .ToListAsync(
                    cancellationToken);

        foreach (var componente in componentes)
        {
            var componenteVm =
                new MetaComponenteViewModel
                {
                    PerfilComponenteId =
                        componente.PerfilComponenteId,

                    ComponenteNombre =
                        catalogoComponentes.TryGetValue(
                            componente.ComponenteEvaluacionId,
                            out var nombreComponente)
                                ? nombreComponente
                                : $"Componente {componente.ComponenteEvaluacionId}",

                    PesoComponentePct =
                        componente.PesoPct
                };

            var efectivosComponente =
                efectivos
                    .Where(x =>
                        x.PerfilComponenteId ==
                        componente.PerfilComponenteId)
                    .Select(x =>
                        x.KpiId)
                    .Distinct()
                    .ToList();

            foreach (var kpiId in efectivosComponente)
            {
                if (!kpis.TryGetValue(
                    kpiId,
                    out var kpi))
                {
                    continue;
                }

                metodoByKpi.TryGetValue(
                    kpiId,
                    out var metodo);

                var kpiVm =
                    new MetaKpiViewModel
                    {
                        PerfilComponenteId =
                            componente.PerfilComponenteId,

                        KpiId =
                            kpi.KpiId,

                        KpiCodigo =
                            kpi.Codigo,

                        KpiNombre =
                            kpi.Nombre,

                        Periodicidad =
                            kpi.Periodicidad.ToString(),

                        Metodo =
                            metodo?.TipoMetodo.ToString()
                            ?? "Sin método",

                        Habilitado =
                            metodo is not null
                    };

                var periodosKpi =
                    periodos
                        .Where(x =>
                            x.Periodicidad ==
                            kpi.Periodicidad)
                        .OrderBy(x =>
                            x.NumeroPeriodo)
                        .ToList();

                foreach (var periodo in periodosKpi)
                {
                    var meta = metasActuales
                        .Where(x =>
                            x.PerfilComponenteId ==
                                componente.PerfilComponenteId &&
                            x.KpiId ==
                                kpi.KpiId &&
                            x.PeriodoId ==
                                periodo.PeriodoId)
                        .OrderByDescending(x =>
                            x.Version)
                        .FirstOrDefault();

                    var index =
                        model.Metas.Count;

                    model.Metas.Add(
                        new MetaLineaViewModel
                        {
                            KpiMetaId =
                                meta?.KpiMetaId,

                            PerfilComponenteId =
                                componente.PerfilComponenteId,

                            KpiId =
                                kpi.KpiId,

                            PeriodoId =
                                periodo.PeriodoId,

                            PeriodoNombre =
                                periodo.Nombre,

                            EstadoPeriodo =
                                periodo.Estado.ToString(),

                            TipoComparacion =
                                meta?.TipoComparacion.ToString()
                                ?? string.Empty,

                            ValorObjetivo =
                                meta?.ValorObjetivo,

                            ValorMinimo =
                                meta?.ValorMinimo,

                            ValorMaximo =
                                meta?.ValorMaximo,

                            Descripcion =
                                meta?.Descripcion,

                            TieneMeta =
                                meta is not null,

                            Version =
                                meta?.Version ?? 0,

                            PuedeEditar =
                                metodo is not null &&
                                periodo.Estado ==
                                    EstadoPeriodo.Abierto
                        });

                    kpiVm.IndicesMetas.Add(
                        index);
                }

                componenteVm.Kpis.Add(
                    kpiVm);
            }

            if (componenteVm.Kpis.Count > 0)
            {
                model.Componentes.Add(
                    componenteVm);
            }
        }

        return model;
    }


    private async Task<List<MetaSujetoItemViewModel>>
        ObtenerSujetosBaseAsync(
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
                .Select(x => new MetaSujetoItemViewModel
                {
                    SujetoId = x.AreaId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre
                })
                .ToListAsync(cancellationToken);
        }

        if (!nivelOrganizacionalId.HasValue)
            return new List<MetaSujetoItemViewModel>();

        var finVigencia =
            vigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var nivelId = nivelOrganizacionalId.Value;

        var empleadosValidos = _context.EmpleadosNiveles
            .AsNoTracking()
            .Where(x =>
                x.NivelOrganizacionalId == nivelId &&
                x.Activo &&
                x.VigenciaDesde <= finVigencia &&
                (x.VigenciaHasta == null ||
                 x.VigenciaHasta >= vigenciaDesde))
            .Select(x => x.EmpleadoId)
            .Distinct();

        return await _context.Empleados
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                empleadosValidos.Contains(x.EmpleadoId))
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.NombreCompleto)
            .Select(x => new MetaSujetoItemViewModel
            {
                SujetoId = x.EmpleadoId,
                Codigo = x.Codigo,
                Nombre = x.NombreCompleto
            })
            .ToListAsync(cancellationToken);
    }

    private async Task AplicarEstadoMetasAsync(
        int perfilId,
        TipoSujetoMedicion tipoSujeto,
        List<MetaSujetoItemViewModel> sujetos,
        DateOnly vigenciaDesde,
        DateOnly? vigenciaHasta,
        CancellationToken cancellationToken)
    {
        if (sujetos.Count == 0)
            return;

        var componentes = await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(x =>
                x.PerfilEvaluacionId == perfilId)
            .Select(x => new
            {
                x.PerfilComponenteId
            })
            .ToListAsync(cancellationToken);

        if (componentes.Count == 0)
            return;

        var componenteIds = componentes
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var comunes = await _context.PerfilesComponentesKPIs
            .AsNoTracking()
            .Where(x =>
                componenteIds.Contains(
                    x.PerfilComponenteId))
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.KpiId
            })
            .ToListAsync(cancellationToken);

        var sujetoIds = sujetos
            .Select(x => x.SujetoId)
            .ToArray();

        var finVigencia =
            vigenciaHasta ??
            new DateOnly(9999, 12, 31);

        var especificos = new List<KpiEspecificoResumen>();

        var especificosQuery =
            _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId.HasValue &&
                    componenteIds.Contains(
                        x.PerfilComponenteId.Value) &&
                    x.VigenciaDesde <= finVigencia &&
                    (x.VigenciaHasta == null ||
                     x.VigenciaHasta >= vigenciaDesde));

        if (tipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            especificos = await especificosQuery
                .Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Area &&
                    x.AreaId.HasValue &&
                    sujetoIds.Contains(
                        x.AreaId.Value))
                .Select(x =>
                    new KpiEspecificoResumen
                    {
                        SujetoId =
                            x.AreaId!.Value,

                        PerfilComponenteId =
                            x.PerfilComponenteId!.Value,

                        KpiId =
                            x.KpiId,

                        VigenciaDesde =
                            x.VigenciaDesde
                    })
                .ToListAsync(
                    cancellationToken);
        }
        else
        {
            especificos = await especificosQuery
                .Where(x =>
                    x.TipoSujeto ==
                        TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    sujetoIds.Contains(
                        x.EmpleadoId.Value))
                .Select(x =>
                    new KpiEspecificoResumen
                    {
                        SujetoId =
                            x.EmpleadoId!.Value,

                        PerfilComponenteId =
                            x.PerfilComponenteId!.Value,

                        KpiId =
                            x.KpiId,

                        VigenciaDesde =
                            x.VigenciaDesde
                    })
                .ToListAsync(
                    cancellationToken);
        }

        var efectivosPorSujeto =
            new Dictionary<int, HashSet<(int PerfilComponenteId, int KpiId)>>();

        foreach (var sujeto in sujetos)
        {
            var efectivos =
                new HashSet<(int PerfilComponenteId, int KpiId)>();

            foreach (var componenteId in componenteIds)
            {
                var kpisComunes =
                    comunes
                        .Where(x =>
                            x.PerfilComponenteId ==
                            componenteId)
                        .Select(x =>
                            x.KpiId)
                        .Distinct()
                        .ToList();

                if (kpisComunes.Count > 0)
                {
                    foreach (var kpiId in kpisComunes)
                    {
                        efectivos.Add(
                            (componenteId, kpiId));
                    }

                    continue;
                }

                var kpisEspecificos =
                    especificos
                        .Where(x =>
                            x.SujetoId ==
                                sujeto.SujetoId &&
                            x.PerfilComponenteId ==
                                componenteId)
                        .GroupBy(x =>
                            x.KpiId)
                        .Select(g =>
                            g.OrderByDescending(x =>
                                x.VigenciaDesde)
                             .First()
                             .KpiId);

                foreach (var kpiId in kpisEspecificos)
                {
                    efectivos.Add(
                        (componenteId, kpiId));
                }
            }

            efectivosPorSujeto[
                sujeto.SujetoId] =
                    efectivos;
        }

        var todosKpiIds =
            efectivosPorSujeto.Values
                .SelectMany(x => x)
                .Select(x => x.KpiId)
                .Distinct()
                .ToArray();

        if (todosKpiIds.Length == 0)
            return;

        var kpis = await _context.KPIs
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                todosKpiIds.Contains(
                    x.KpiId))
            .Select(x => new
            {
                x.KpiId,
                x.Periodicidad
            })
            .ToDictionaryAsync(
                x => x.KpiId,
                cancellationToken);

        var periodicidades =
            kpis.Values
                .Select(x => x.Periodicidad)
                .Distinct()
                .ToArray();

        var periodos = await _context.Periodos
            .AsNoTracking()
            .Where(x =>
                periodicidades.Contains(
                    x.Periodicidad) &&
                x.FechaInicio >= vigenciaDesde &&
                x.FechaFin <= finVigencia)
            .Select(x => new
            {
                x.PeriodoId,
                x.Periodicidad
            })
            .ToListAsync(
                cancellationToken);

        var periodosPorPeriodicidad =
            periodos
                .GroupBy(x => x.Periodicidad)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x =>
                        x.PeriodoId).ToArray());

        var periodoIds =
            periodos
                .Select(x => x.PeriodoId)
                .ToArray();

        if (periodoIds.Length == 0)
            return;

        var metas = new List<MetaExistenteResumen>();

        var metasQuery =
            _context.KPIsMetas
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId.HasValue &&
                    componenteIds.Contains(
                        x.PerfilComponenteId.Value) &&
                    x.PeriodoId.HasValue &&
                    periodoIds.Contains(
                        x.PeriodoId.Value) &&
                    todosKpiIds.Contains(
                        x.KpiId) &&
                    x.TipoSujeto ==
                        tipoSujeto);

        if (tipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            metas = await metasQuery
                .Where(x =>
                    x.AreaId.HasValue &&
                    sujetoIds.Contains(
                        x.AreaId.Value))
                .Select(x =>
                    new MetaExistenteResumen
                    {
                        SujetoId =
                            x.AreaId!.Value,

                        PerfilComponenteId =
                            x.PerfilComponenteId!.Value,

                        KpiId =
                            x.KpiId,

                        PeriodoId =
                            x.PeriodoId!.Value
                    })
                .ToListAsync(
                    cancellationToken);
        }
        else
        {
            metas = await metasQuery
                .Where(x =>
                    x.EmpleadoId.HasValue &&
                    sujetoIds.Contains(
                        x.EmpleadoId.Value))
                .Select(x =>
                    new MetaExistenteResumen
                    {
                        SujetoId =
                            x.EmpleadoId!.Value,

                        PerfilComponenteId =
                            x.PerfilComponenteId!.Value,

                        KpiId =
                            x.KpiId,

                        PeriodoId =
                            x.PeriodoId!.Value
                    })
                .ToListAsync(
                    cancellationToken);
        }

        var metasPorSujeto =
            metas
                .GroupBy(x => x.SujetoId)
                .ToDictionary(
                    g => g.Key,
                    g => g
                        .Select(x =>
                            (
                                x.PerfilComponenteId,
                                x.KpiId,
                                x.PeriodoId
                            ))
                        .ToHashSet());

        foreach (var sujeto in sujetos)
        {
            var efectivos =
                efectivosPorSujeto[
                    sujeto.SujetoId];

            var esperadas =
                new HashSet<(int PerfilComponenteId, int KpiId, int PeriodoId)>();

            foreach (var efectivo in efectivos)
            {
                if (!kpis.TryGetValue(
                    efectivo.KpiId,
                    out var kpi))
                {
                    continue;
                }

                if (!periodosPorPeriodicidad.TryGetValue(
                    kpi.Periodicidad,
                    out var periodosKpi))
                {
                    continue;
                }

                foreach (var periodoId in periodosKpi)
                {
                    esperadas.Add(
                        (
                            efectivo.PerfilComponenteId,
                            efectivo.KpiId,
                            periodoId
                        ));
                }
            }

            metasPorSujeto.TryGetValue(
                sujeto.SujetoId,
                out var configuradas);

            configuradas ??=
                new HashSet<(int PerfilComponenteId, int KpiId, int PeriodoId)>();

            var configuradasValidas =
                configuradas.Count(x =>
                    esperadas.Contains(x));

            sujeto.MetasEsperadas =
                esperadas.Count;

            sujeto.MetasConfiguradas =
                configuradasValidas;

            sujeto.EstadoMetas =
                esperadas.Count > 0 &&
                configuradasValidas >=
                    esperadas.Count
                    ? "Configurado"
                    : configuradasValidas > 0
                        ? "Parcial"
                        : "Pendiente";
        }
    }

    private sealed class KpiEspecificoResumen
    {
        public int SujetoId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public DateOnly VigenciaDesde { get; set; }
    }

    private sealed class MetaExistenteResumen
    {
        public int SujetoId { get; set; }
        public int PerfilComponenteId { get; set; }
        public int KpiId { get; set; }
        public int PeriodoId { get; set; }
    }

    private async Task<KpiMeta?> ObtenerMetaActivaSujetoAsync(
        MetaLineaViewModel linea,
        TipoSujetoMedicion tipoSujeto,
        int sujetoId,
        CancellationToken cancellationToken)
    {
        var query = _context.KPIsMetas
            .Where(x =>
                x.Activo &&
                x.PerfilComponenteId == linea.PerfilComponenteId &&
                x.KpiId == linea.KpiId &&
                x.PeriodoId == linea.PeriodoId &&
                x.TipoSujeto == tipoSujeto);

        query = tipoSujeto == TipoSujetoMedicion.Area
            ? query.Where(x => x.AreaId == sujetoId)
            : query.Where(x => x.EmpleadoId == sujetoId);

        return await query
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<int> VersionMaximaSujetoAsync(
        MetaLineaViewModel linea,
        TipoSujetoMedicion tipoSujeto,
        int sujetoId,
        CancellationToken cancellationToken)
    {
        var query = _context.KPIsMetas
            .AsNoTracking()
            .Where(x =>
                x.PerfilComponenteId == linea.PerfilComponenteId &&
                x.KpiId == linea.KpiId &&
                x.PeriodoId == linea.PeriodoId &&
                x.TipoSujeto == tipoSujeto);

        query = tipoSujeto == TipoSujetoMedicion.Area
            ? query.Where(x => x.AreaId == sujetoId)
            : query.Where(x => x.EmpleadoId == sujetoId);

        return await query
            .Select(x => (int?)x.Version)
            .MaxAsync(cancellationToken)
            ?? 0;
    }

    private static bool MetasEquivalentes(
        KpiMeta izquierda,
        KpiMeta derecha)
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

    private void ValidarMetas(
        MetaCommonConfigureViewModel model)
    {
        ValidarMetas(model.Metas);
    }

    private void ValidarMetas(
        MetaConfigureViewModel model)
    {
        ValidarMetas(model.Metas);
    }

    private void ValidarMetas(
        IEnumerable<MetaLineaViewModel> metas)
    {
        foreach (var linea in metas
            .Where(x =>
                x.PuedeEditar &&
                TieneContenido(x)))
        {
            if (!Enum.TryParse<TipoComparacionMeta>(
                linea.TipoComparacion,
                ignoreCase: true,
                out var comparacion))
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"{linea.PeriodoNombre}: seleccione un tipo de comparación.");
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
                            $"{linea.PeriodoNombre}: el valor objetivo es obligatorio.");
                    }

                    linea.ValorMinimo = null;
                    linea.ValorMaximo = null;
                    break;

                case TipoComparacionMeta.Entre:
                    if (!linea.ValorMinimo.HasValue ||
                        !linea.ValorMaximo.HasValue)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{linea.PeriodoNombre}: debe indicar valor mínimo y máximo.");
                    }
                    else if (linea.ValorMaximo <
                             linea.ValorMinimo)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{linea.PeriodoNombre}: el valor máximo no puede ser menor que el mínimo.");
                    }

                    linea.ValorObjetivo = null;
                    break;
            }
        }
    }

    private static bool TieneContenido(
        MetaLineaViewModel linea)
    {
        return !string.IsNullOrWhiteSpace(
                   linea.TipoComparacion) ||
               linea.ValorObjetivo.HasValue ||
               linea.ValorMinimo.HasValue ||
               linea.ValorMaximo.HasValue ||
               !string.IsNullOrWhiteSpace(
                   linea.Descripcion);
    }

    private async Task<KpiMeta?> ObtenerMetaActivaAsync(
        MetaConfigureViewModel model,
        MetaLineaViewModel linea,
        TipoSujetoMedicion tipoSujeto,
        CancellationToken cancellationToken)
    {
        var query =
            _context.KPIsMetas
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId ==
                        linea.PerfilComponenteId &&
                    x.KpiId ==
                        linea.KpiId &&
                    x.PeriodoId ==
                        linea.PeriodoId &&
                    x.TipoSujeto ==
                        tipoSujeto);

        if (tipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            query = query.Where(x =>
                x.AreaId ==
                    model.SujetoId);
        }
        else
        {
            query = query.Where(x =>
                x.EmpleadoId ==
                    model.SujetoId);
        }

        return await query
            .OrderByDescending(x =>
                x.Version)
            .FirstOrDefaultAsync(
                cancellationToken);
    }

    private async Task<int> VersionMaximaAsync(
        MetaConfigureViewModel model,
        MetaLineaViewModel linea,
        TipoSujetoMedicion tipoSujeto,
        CancellationToken cancellationToken)
    {
        var query =
            _context.KPIsMetas
                .AsNoTracking()
                .Where(x =>
                    x.PerfilComponenteId ==
                        linea.PerfilComponenteId &&
                    x.KpiId ==
                        linea.KpiId &&
                    x.PeriodoId ==
                        linea.PeriodoId &&
                    x.TipoSujeto ==
                        tipoSujeto);

        if (tipoSujeto ==
            TipoSujetoMedicion.Area)
        {
            query = query.Where(x =>
                x.AreaId ==
                    model.SujetoId);
        }
        else
        {
            query = query.Where(x =>
                x.EmpleadoId ==
                    model.SujetoId);
        }

        return await query
            .Select(x => (int?)x.Version)
            .MaxAsync(cancellationToken)
            ?? 0;
    }

    private static void AplicarValores(
        KpiMeta meta,
        MetaLineaViewModel linea,
        TipoComparacionMeta comparacion)
    {
        meta.TipoComparacion =
            comparacion;

        meta.ValorObjetivo =
            comparacion == TipoComparacionMeta.Entre
                ? null
                : linea.ValorObjetivo;

        meta.ValorMinimo =
            comparacion == TipoComparacionMeta.Entre
                ? linea.ValorMinimo
                : null;

        meta.ValorMaximo =
            comparacion == TipoComparacionMeta.Entre
                ? linea.ValorMaximo
                : null;

        meta.Descripcion =
            string.IsNullOrWhiteSpace(
                linea.Descripcion)
                ? null
                : linea.Descripcion.Trim();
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

    private static string Key(
        int perfilComponenteId,
        int kpiId,
        int periodoId)
    {
        return $"{perfilComponenteId}|{kpiId}|{periodoId}";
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
}
