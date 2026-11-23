using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.KpiSujetos;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class KpiSujetosController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public KpiSujetosController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    // =========================================================
    // PERFILES DISPONIBLES PARA KPI POR SUJETO
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Perfiles(
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var query =
            _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    _context.PerfilesComponentes.Any(pc =>
                        pc.PerfilEvaluacionId ==
                            x.PerfilEvaluacionId &&
                        pc.Activo &&
                        !_context.PerfilesComponentesKPIs.Any(pk =>
                            pk.PerfilComponenteId ==
                                pc.PerfilComponenteId)));

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                x.EsquemaEvaluacion.Nombre.Contains(q) ||
                (x.NivelOrganizacional != null &&
                 x.NivelOrganizacional.Nombre.Contains(q)));
        }

        var totalRegistros =
            await query.CountAsync(
                cancellationToken);

        var totalPaginas =
            totalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRegistros /
                    (double)PageSize);

        if (totalPaginas > 0 &&
            page > totalPaginas)
        {
            page = totalPaginas;
        }

        var items =
            await query
                .OrderBy(x =>
                    x.Codigo)
                .ThenBy(x =>
                    x.Nombre)
                .Skip(
                    (page - 1) *
                    PageSize)
                .Take(PageSize)
                .Select(x =>
                    new KpiSujetoPerfilListItemViewModel
                    {
                        PerfilEvaluacionId =
                            x.PerfilEvaluacionId,

                        Codigo =
                            x.Codigo,

                        Nombre =
                            x.Nombre,

                        EsquemaNombre =
                            x.EsquemaEvaluacion.Nombre,

                        TipoSujeto =
                            x.TipoSujeto ==
                                TipoSujetoMedicion.Area
                                ? "Área"
                                : "Empleado",

                        NivelNombre =
                            x.NivelOrganizacional != null
                                ? x.NivelOrganizacional.Nombre
                                : null,

                        TotalComponentesEspecificos =
                            _context.PerfilesComponentes
                                .Count(pc =>
                                    pc.PerfilEvaluacionId ==
                                        x.PerfilEvaluacionId &&
                                    pc.Activo &&
                                    !_context.PerfilesComponentesKPIs
                                        .Any(pk =>
                                            pk.PerfilComponenteId ==
                                                pc.PerfilComponenteId))
                    })
                .ToListAsync(
                    cancellationToken);

        return View(
            new KpiSujetoPerfilesIndexViewModel
            {
                Items =
                    items,

                Busqueda =
                    q ?? string.Empty,

                PaginaActual =
                    page,

                TamanoPagina =
                    PageSize,

                TotalPaginas =
                    totalPaginas,

                TotalRegistros =
                    totalRegistros
            });
    }


    // =========================================================
    // SUJETOS ELEGIBLES DEL PERFIL
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Index(
        int perfilId,
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var perfil = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.EsquemaEvaluacion)
            .Include(x => x.NivelOrganizacional)
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == perfilId,
                cancellationToken);

        if (perfil is null)
            return NotFound();

        var componentesEspecificos = await ObtenerComponentesEspecificosAsync(
            perfilId,
            cancellationToken);

        var sujetos = new List<SujetoCandidate>();

        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            sujetos = await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderBy(x => x.Nombre)
                .Select(x => new SujetoCandidate
                {
                    Id = x.AreaId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre,
                    Detalle = null
                })
                .ToListAsync(cancellationToken);
        }
        else
        {
            if (!perfil.NivelOrganizacionalId.HasValue)
            {
                SetUiMessage(
                    "error",
                    "Perfil incompleto",
                    "El perfil de empleado no tiene un nivel organizacional asociado.");

                return RedirectToAction(
                    "Details",
                    "PerfilesEvaluacion",
                    new { id = perfilId });
            }

            var nivelId = perfil.NivelOrganizacionalId.Value;

            sujetos = await _context.Empleados
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(e =>
                    e.Activo &&
                    _context.EmpleadosNiveles.Any(en =>
                        en.EmpleadoId == e.EmpleadoId &&
                        en.NivelOrganizacionalId == nivelId &&
                        en.Activo &&
                        en.VigenciaHasta == null))
                .OrderBy(e => e.NombreCompleto)
                .Select(e => new SujetoCandidate
                {
                    Id = e.EmpleadoId,
                    Codigo = e.Codigo,
                    Nombre = e.NombreCompleto,
                    Detalle = e.Cargo
                })
                .ToListAsync(cancellationToken);
        }

        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal)
        {
            if (!scope.AreaId.HasValue) sujetos.Clear();
            else if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
                sujetos = sujetos.Where(x => x.Id == scope.AreaId.Value).ToList();
            else
            {
                var areaPermitidaId = scope.AreaId.Value;
                var permitidos = await _context.Empleados.AsNoTracking()
                    .Where(x => x.Activo && x.AreaId == areaPermitidaId)
                    .Select(x => x.EmpleadoId).ToArrayAsync(cancellationToken);
                sujetos = sujetos.Where(x => permitidos.Contains(x.Id)).ToList();
            }
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            sujetos = sujetos
                .Where(x =>
                    x.Codigo.Contains(
                        q,
                        StringComparison.OrdinalIgnoreCase) ||
                    x.Nombre.Contains(
                        q,
                        StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(x.Detalle) &&
                     x.Detalle.Contains(
                         q,
                         StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        var totalRegistros = sujetos.Count;
        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(
                totalRegistros / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var paginaSujetos = sujetos
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var sujetoIds = paginaSujetos
            .Select(x => x.Id)
            .ToArray();

        var componenteIds = componentesEspecificos
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var asignacionesActivas = new List<KpiSujetoMedicion>();

        if (componenteIds.Length > 0 && sujetoIds.Length > 0)
        {
            var query = _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.PerfilComponenteId.HasValue &&
                    componenteIds.Contains(x.PerfilComponenteId.Value));

            if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
            {
                query = query.Where(x =>
                    x.TipoSujeto == TipoSujetoMedicion.Area &&
                    x.AreaId.HasValue &&
                    sujetoIds.Contains(x.AreaId.Value));
            }
            else
            {
                query = query.Where(x =>
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    sujetoIds.Contains(x.EmpleadoId.Value));
            }

            asignacionesActivas = await query
                .ToListAsync(cancellationToken);
        }

        var items = new List<KpiSujetoListItemViewModel>();

        foreach (var sujeto in paginaSujetos)
        {
            var asignacionesSujeto = perfil.TipoSujeto == TipoSujetoMedicion.Area
                ? asignacionesActivas
                    .Where(x => x.AreaId == sujeto.Id)
                    .ToList()
                : asignacionesActivas
                    .Where(x => x.EmpleadoId == sujeto.Id)
                    .ToList();

            var componentesConfigurados = 0;

            foreach (var componente in componentesEspecificos)
            {
                var filas = asignacionesSujeto
                    .Where(x =>
                        x.PerfilComponenteId ==
                            componente.PerfilComponenteId)
                    .ToList();

                var total = filas.Sum(x =>
                    x.PesoPct ?? 0m);

                if (filas.Count > 0 &&
                    Math.Abs(total - 100m) <= 0.0001m)
                {
                    componentesConfigurados++;
                }
            }

            items.Add(
                new KpiSujetoListItemViewModel
                {
                    SujetoId = sujeto.Id,
                    Codigo = sujeto.Codigo,
                    Nombre = sujeto.Nombre,
                    Detalle = sujeto.Detalle,
                    ConfiguracionCompleta =
                        componentesEspecificos.Count > 0 &&
                        componentesConfigurados ==
                            componentesEspecificos.Count,
                    VigenciaDesde = asignacionesSujeto.Count == 0
                        ? null
                        : asignacionesSujeto.Max(x => x.VigenciaDesde),
                    ComponentesConfigurados =
                        componentesConfigurados
                });
        }

        return View(
            new KpiSujetoIndexViewModel
            {
                PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                PerfilCodigo = perfil.Codigo,
                PerfilNombre = perfil.Nombre,
                EsquemaNombre = perfil.EsquemaEvaluacion.Nombre,
                TipoSujeto = perfil.TipoSujeto == TipoSujetoMedicion.Area
                    ? "Área"
                    : "Empleado",
                NivelNombre = perfil.NivelOrganizacional?.Nombre,
                PerfilActivo = perfil.Activo,
                TotalComponentesEspecificos =
                    componentesEspecificos.Count,
                Busqueda = q ?? string.Empty,
                Items = items,
                PaginaActual = page,
                TamanoPagina = PageSize,
                TotalPaginas = totalPaginas,
                TotalRegistros = totalRegistros
            });
    }

    // =========================================================
    // CONFIGURAR KPI DEL SUJETO
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Configure(
        int perfilId,
        int sujetoId,
        CancellationToken cancellationToken = default)
    {
        var perfilActivo = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                x => x.PerfilEvaluacionId == perfilId && x.Activo,
                cancellationToken);

        if (!perfilActivo)
        {
            SetUiMessage(
                "error",
                "Configuración no permitida",
                "El perfil de evaluación está inactivo o ya no existe.");

            return RedirectToAction(
                "Details",
                "PerfilesEvaluacion",
                new { id = perfilId });
        }

        var model = await ConstruirModeloAsync(
            perfilId,
            sujetoId,
            null,
            cancellationToken);

        if (model is null)
            return NotFound();

        var acceso = model.TipoSujeto == "Área"
            ? await _userScope.CanAccessAreaAsync(model.SujetoId, cancellationToken)
            : await _userScope.CanAccessEmployeeAsync(model.SujetoId, cancellationToken);
        if (!acceso) return Forbid();

        if (model.Componentes.Count == 0)
        {
            SetUiMessage(
                "error",
                "Sin componentes específicos",
                "Todos los componentes del perfil tienen KPI comunes. No hay componentes disponibles para configurar por sujeto.");

            return RedirectToAction(
                nameof(Index),
                new { perfilId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Configure(
        KpiSujetoConfigViewModel model,
        CancellationToken cancellationToken = default)
    {
        var perfil = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .Include(x => x.EsquemaEvaluacion)
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == model.PerfilEvaluacionId,
                cancellationToken);

        if (perfil is null)
            return NotFound();

        var acceso = perfil.TipoSujeto == TipoSujetoMedicion.Area
            ? await _userScope.CanAccessAreaAsync(model.SujetoId, cancellationToken)
            : await _userScope.CanAccessEmployeeAsync(model.SujetoId, cancellationToken);
        if (!acceso) return Forbid();

        if (!perfil.Activo)
        {
            SetUiMessage(
                "error",
                "Configuración no permitida",
                "El perfil de evaluación está inactivo.");

            return RedirectToAction(
                nameof(Index),
                new { perfilId = model.PerfilEvaluacionId });
        }

        if (!await SujetoEsElegibleAsync(
            perfil,
            model.SujetoId,
            cancellationToken))
        {
            ModelState.AddModelError(
                string.Empty,
                "El sujeto seleccionado ya no es elegible para este perfil.");
        }

        if (!string.Equals(
            Convert.ToBase64String(perfil.RowVersion),
            model.PerfilRowVersion,
            StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                string.Empty,
                "El perfil fue modificado por otro usuario. Actualice la pantalla antes de guardar.");
        }

        var componentes = await ObtenerComponentesEspecificosAsync(
            model.PerfilEvaluacionId,
            cancellationToken);

        await ValidarConfiguracionAsync(
            model,
            perfil,
            componentes,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            var reconstruido = await ConstruirModeloAsync(
                model.PerfilEvaluacionId,
                model.SujetoId,
                model,
                cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(reconstruido);
        }

        var vigenciaDesde = model.VigenciaDesde!.Value;
        var componenteIds = componentes
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var activasQuery = _context.KPIsSujetosMedicion
            .Where(x =>
                x.Activo &&
                x.PerfilComponenteId.HasValue &&
                componenteIds.Contains(x.PerfilComponenteId.Value));

        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            activasQuery = activasQuery.Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Area &&
                x.AreaId == model.SujetoId);
        }
        else
        {
            activasQuery = activasQuery.Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId == model.SujetoId);
        }

        var activas = await activasQuery
            .ToListAsync(cancellationToken);

        if (activas.Count > 0)
        {
            var ultimaVigencia = activas.Max(x => x.VigenciaDesde);

            if (vigenciaDesde < ultimaVigencia)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    $"La nueva vigencia no puede ser anterior a la configuración activa ({ultimaVigencia:dd/MM/yyyy}).");
            }

            if (vigenciaDesde == ultimaVigencia)
            {
                var filasMismaFecha = activas
                    .Where(x => x.VigenciaDesde == vigenciaDesde)
                    .ToList();

                var idsMismaFecha = filasMismaFecha
                    .Select(x => x.KpiSujetoMedicionId)
                    .ToArray();

                var tieneUso = idsMismaFecha.Length > 0 &&
                    await _context.KPIsAsignaciones
                        .AsNoTracking()
                        .AnyAsync(
                            x => idsMismaFecha.Contains(
                                x.KpiSujetoMedicionId),
                            cancellationToken);

                if (tieneUso)
                {
                    ModelState.AddModelError(
                        nameof(model.VigenciaDesde),
                        "La configuración vigente ya tiene asignaciones relacionadas y no puede sobrescribirse con la misma fecha. Utilice una fecha posterior para crear una nueva versión.");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            var reconstruido = await ConstruirModeloAsync(
                model.PerfilEvaluacionId,
                model.SujetoId,
                model,
                cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(reconstruido);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                cancellationToken);

        // Corrección de una configuración creada en la misma fecha,
        // únicamente si todavía no posee asignaciones dependientes.
        var mismasFecha = activas
            .Where(x => x.VigenciaDesde == vigenciaDesde)
            .ToList();

        if (mismasFecha.Count > 0)
        {
            _context.KPIsSujetosMedicion.RemoveRange(
                mismasFecha);
        }

        // Versionar las configuraciones anteriores.
        var anteriores = activas
            .Where(x => x.VigenciaDesde < vigenciaDesde)
            .ToList();

        foreach (var anterior in anteriores)
        {
            anterior.Activo = false;
            anterior.VigenciaHasta =
                vigenciaDesde.AddDays(-1);
            anterior.FechaModificacion =
                DateTimeOffset.UtcNow;
            anterior.UsuarioModificacion =
                _currentUser.AuditUser;
        }

        foreach (var componenteVm in model.Componentes)
        {
            foreach (var item in componenteVm.Kpis
                .Where(x => x.Seleccionado))
            {
                var entidad = new KpiSujetoMedicion
                {
                    PerfilComponenteId =
                        componenteVm.PerfilComponenteId,
                    KpiId = item.KpiId,
                    TipoSujeto = perfil.TipoSujeto,
                    AreaId = perfil.TipoSujeto == TipoSujetoMedicion.Area
                        ? model.SujetoId
                        : null,
                    EmpleadoId = perfil.TipoSujeto == TipoSujetoMedicion.Empleado
                        ? model.SujetoId
                        : null,
                    PesoPct = item.PesoPct!.Value,
                    VigenciaDesde = vigenciaDesde,
                    VigenciaHasta = null,
                    Activo = true,
                    FechaCreacion = DateTimeOffset.UtcNow,
                    UsuarioCreacion = _currentUser.AuditUser
                };

                _context.KPIsSujetosMedicion.Add(
                    entidad);
            }
        }

        try
        {
            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(
                cancellationToken);

            ModelState.AddModelError(
                string.Empty,
                "No fue posible guardar la configuración. Actualice la pantalla y verifique que no exista otra configuración con la misma vigencia.");

            var reconstruido = await ConstruirModeloAsync(
                model.PerfilEvaluacionId,
                model.SujetoId,
                model,
                cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(reconstruido);
        }

        SetUiMessage(
            "success",
            "Configuración guardada",
            $"La distribución de KPI de {model.SujetoNombre} fue guardada correctamente con vigencia desde {vigenciaDesde:dd/MM/yyyy}.");

        return RedirectToAction(
            nameof(Index),
            new
            {
                perfilId = model.PerfilEvaluacionId
            });
    }

    // =========================================================
    // VALIDACIONES
    // =========================================================

    private async Task ValidarConfiguracionAsync(
        KpiSujetoConfigViewModel model,
        PerfilEvaluacion perfil,
        IReadOnlyList<ComponenteCandidate> componentes,
        CancellationToken cancellationToken)
    {
        if (!model.VigenciaDesde.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.VigenciaDesde),
                "La vigencia desde es obligatoria.");
        }
        else
        {
            if (model.VigenciaDesde.Value < perfil.EsquemaEvaluacion.VigenciaDesde)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    $"La vigencia no puede iniciar antes del esquema ({perfil.EsquemaEvaluacion.VigenciaDesde:dd/MM/yyyy}).");
            }

            if (perfil.EsquemaEvaluacion.VigenciaHasta != null &&
                model.VigenciaDesde.Value > perfil.EsquemaEvaluacion.VigenciaHasta.Value)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    $"La vigencia no puede iniciar después de la fecha fin del esquema ({perfil.EsquemaEvaluacion.VigenciaHasta.Value:dd/MM/yyyy}).");
            }
        }

        var idsDb = componentes
            .Select(x => x.PerfilComponenteId)
            .OrderBy(x => x)
            .ToArray();

        var idsPost = model.Componentes
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .OrderBy(x => x)
            .ToArray();

        if (!idsDb.SequenceEqual(idsPost))
        {
            ModelState.AddModelError(
                string.Empty,
                "La estructura de componentes del perfil cambió. Actualice la pantalla.");

            return;
        }

        var seleccionadosGlobal = model.Componentes
            .SelectMany(x => x.Kpis)
            .Where(x => x.Seleccionado)
            .Select(x => x.KpiId)
            .ToList();

        if (seleccionadosGlobal
            .GroupBy(x => x)
            .Any(g => g.Count() > 1))
        {
            ModelState.AddModelError(
                string.Empty,
                "Un mismo KPI no puede asignarse a dos componentes diferentes del mismo sujeto y perfil.");
        }

        var idsKpi = seleccionadosGlobal
            .Distinct()
            .ToArray();

        var activos = await _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                idsKpi.Contains(x.KpiId) &&
                x.Activo)
            .Select(x => x.KpiId)
            .ToListAsync(cancellationToken);

        if (idsKpi.Except(activos).Any())
        {
            ModelState.AddModelError(
                string.Empty,
                "Uno o más KPI seleccionados están inactivos o ya no existen.");
        }

        var kpiComponentes =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    idsKpi.Contains(
                        x.KpiId))
                .Select(x =>
                    new
                    {
                        x.KpiId,
                        x.ComponenteEvaluacionId
                    })
                .ToListAsync(
                    cancellationToken);

        foreach (var componente in model.Componentes)
        {
            var componenteDb =
                componentes.FirstOrDefault(x =>
                    x.PerfilComponenteId ==
                        componente.PerfilComponenteId);

            if (componenteDb is null)
                continue;

            var idsSeleccionadosComponente =
                componente.Kpis
                    .Where(x =>
                        x.Seleccionado)
                    .Select(x =>
                        x.KpiId)
                    .ToArray();

            var existeKpiDeOtroComponente =
                kpiComponentes.Any(x =>
                    idsSeleccionadosComponente.Contains(
                        x.KpiId) &&
                    x.ComponenteEvaluacionId !=
                        componenteDb.ComponenteEvaluacionId);

            if (existeKpiDeOtroComponente)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Uno o más KPI seleccionados no pertenecen al componente \"{componente.Nombre}\".");
            }
        }

        foreach (var componente in model.Componentes)
        {
            var seleccionados = componente.Kpis
                .Where(x => x.Seleccionado)
                .ToList();

            if (seleccionados.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"El componente \"{componente.Nombre}\" debe tener al menos un KPI específico para este sujeto.");

                continue;
            }

            foreach (var kpi in seleccionados)
            {
                if (!kpi.PesoPct.HasValue ||
                    kpi.PesoPct.Value <= 0m ||
                    kpi.PesoPct.Value > 100m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"El KPI \"{kpi.Nombre}\" del componente \"{componente.Nombre}\" debe tener un peso mayor que 0% y menor o igual que 100%.");
                }
            }

            var total = seleccionados.Sum(x =>
                x.PesoPct ?? 0m);

            if (Math.Abs(total - 100m) > 0.0001m)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"La distribución de \"{componente.Nombre}\" debe sumar exactamente 100%. Actualmente suma {total:0.####}%.");
            }
        }
    }

    // =========================================================
    // CONSTRUCCIÓN DEL MODELO
    // =========================================================

    private async Task<KpiSujetoConfigViewModel?> ConstruirModeloAsync(
        int perfilId,
        int sujetoId,
        KpiSujetoConfigViewModel? posted,
        CancellationToken cancellationToken)
    {
        var perfil = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.EsquemaEvaluacion)
            .Include(x => x.NivelOrganizacional)
            .FirstOrDefaultAsync(
                x => x.PerfilEvaluacionId == perfilId,
                cancellationToken);

        if (perfil is null)
            return null;

        if (!await SujetoEsElegibleAsync(
            perfil,
            sujetoId,
            cancellationToken))
        {
            return null;
        }

        string sujetoCodigo;
        string sujetoNombre;
        string? sujetoDetalle;

        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            var area = await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstAsync(
                    x => x.AreaId == sujetoId,
                    cancellationToken);

            sujetoCodigo = area.Codigo;
            sujetoNombre = area.Nombre;
            sujetoDetalle = null;
        }
        else
        {
            var empleado = await _context.Empleados
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstAsync(
                    x => x.EmpleadoId == sujetoId,
                    cancellationToken);

            sujetoCodigo = empleado.Codigo;
            sujetoNombre = empleado.NombreCompleto;
            sujetoDetalle = empleado.Cargo;
        }

        var componentes = await ObtenerComponentesEspecificosAsync(
            perfilId,
            cancellationToken);

        var componenteIds = componentes
            .Select(x => x.PerfilComponenteId)
            .ToArray();

        var asignacionesQuery = _context.KPIsSujetosMedicion
            .AsNoTracking()
            .Where(x =>
                x.PerfilComponenteId.HasValue &&
                componenteIds.Contains(x.PerfilComponenteId.Value));

        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            asignacionesQuery = asignacionesQuery.Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Area &&
                x.AreaId == sujetoId);
        }
        else
        {
            asignacionesQuery = asignacionesQuery.Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId == sujetoId);
        }

        var todasAsignaciones = await asignacionesQuery
            .Include(x => x.Kpi)
            .Include(x => x.PerfilComponente!)
                .ThenInclude(x => x.ComponenteEvaluacion)
            .ToListAsync(cancellationToken);

        var activas = todasAsignaciones
            .Where(x => x.Activo)
            .ToList();

        var kpiIdsActuales = activas
            .Select(x => x.KpiId)
            .Distinct()
            .ToArray();

        var componenteEvaluacionIds =
            componentes
                .Select(x =>
                    x.ComponenteEvaluacionId)
                .Distinct()
                .ToArray();

        var kpis = await _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.ComponenteEvaluacionId.HasValue &&
                componenteEvaluacionIds.Contains(
                    x.ComponenteEvaluacionId.Value) &&
                (x.Activo ||
                 kpiIdsActuales.Contains(
                    x.KpiId)))
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var vigenciaSugerida = hoy < perfil.EsquemaEvaluacion.VigenciaDesde
            ? perfil.EsquemaEvaluacion.VigenciaDesde
            : hoy;

        if (perfil.EsquemaEvaluacion.VigenciaHasta.HasValue &&
            vigenciaSugerida > perfil.EsquemaEvaluacion.VigenciaHasta.Value)
        {
            vigenciaSugerida = perfil.EsquemaEvaluacion.VigenciaHasta.Value;
        }

        var model = new KpiSujetoConfigViewModel
        {
            PerfilEvaluacionId = perfil.PerfilEvaluacionId,
            SujetoId = sujetoId,
            TipoSujeto = perfil.TipoSujeto == TipoSujetoMedicion.Area
                ? "Área"
                : "Empleado",
            PerfilCodigo = perfil.Codigo,
            PerfilNombre = perfil.Nombre,
            EsquemaNombre = perfil.EsquemaEvaluacion.Nombre,
            NivelNombre = perfil.NivelOrganizacional?.Nombre,
            SujetoCodigo = sujetoCodigo,
            SujetoNombre = sujetoNombre,
            SujetoDetalle = sujetoDetalle,
            VigenciaDesde = posted?.VigenciaDesde ??
                vigenciaSugerida,
            PerfilRowVersion = Convert.ToBase64String(
                perfil.RowVersion)
        };

        foreach (var componente in componentes)
        {
            var postedComponente = posted?.Componentes
                .FirstOrDefault(x =>
                    x.PerfilComponenteId ==
                        componente.PerfilComponenteId);

            var componenteVm = new KpiSujetoComponenteViewModel
            {
                PerfilComponenteId = componente.PerfilComponenteId,
                Codigo = componente.Codigo,
                Nombre = componente.Nombre,
                Orden = componente.Orden,
                PesoComponentePct = componente.PesoPct
            };

            foreach (var kpi in
                kpis.Where(x =>
                    x.ComponenteEvaluacionId ==
                        componente.ComponenteEvaluacionId))
            {
                var postKpi = postedComponente?.Kpis
                    .FirstOrDefault(x => x.KpiId == kpi.KpiId);

                var activa = activas.FirstOrDefault(x =>
                    x.PerfilComponenteId ==
                        componente.PerfilComponenteId &&
                    x.KpiId == kpi.KpiId);

                componenteVm.Kpis.Add(
                    new KpiSujetoKpiItemViewModel
                    {
                        KpiId = kpi.KpiId,
                        Codigo = kpi.Codigo,
                        Nombre = kpi.Nombre,
                        Periodicidad = kpi.Periodicidad.ToString(),
                        Seleccionado = postKpi?.Seleccionado ??
                            (activa is not null),
                        PesoPct = postKpi?.PesoPct ??
                            activa?.PesoPct
                    });
            }

            model.Componentes.Add(
                componenteVm);
        }

        model.Historial = todasAsignaciones
            .OrderByDescending(x => x.VigenciaDesde)
            .ThenBy(x => x.PerfilComponente!.Orden)
            .ThenBy(x => x.Kpi.Codigo)
            .Select(x =>
                new KpiSujetoHistorialItemViewModel
                {
                    ComponenteNombre =
                        x.PerfilComponente!.ComponenteEvaluacion.Nombre,
                    KpiCodigo = x.Kpi.Codigo,
                    KpiNombre = x.Kpi.Nombre,
                    PesoPct = x.PesoPct ?? 0m,
                    VigenciaDesde = x.VigenciaDesde,
                    VigenciaHasta = x.VigenciaHasta,
                    Activo = x.Activo
                })
            .ToList();

        return model;
    }

    private async Task<List<ComponenteCandidate>> ObtenerComponentesEspecificosAsync(
        int perfilId,
        CancellationToken cancellationToken)
    {
        return await _context.PerfilesComponentes
            .AsNoTracking()
            .Where(pc =>
                pc.PerfilEvaluacionId == perfilId &&
                pc.Activo &&
                !_context.PerfilesComponentesKPIs.Any(pk =>
                    pk.PerfilComponenteId == pc.PerfilComponenteId))
            .OrderBy(pc => pc.Orden)
            .ThenBy(pc => pc.ComponenteEvaluacion.Nombre)
            .Select(pc =>
                new ComponenteCandidate
                {
                    PerfilComponenteId = pc.PerfilComponenteId,
                    ComponenteEvaluacionId =
                        pc.ComponenteEvaluacionId,
                    Codigo = pc.ComponenteEvaluacion.Codigo,
                    Nombre = pc.ComponenteEvaluacion.Nombre,
                    Orden = pc.Orden,
                    PesoPct = pc.PesoPct
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<bool> SujetoEsElegibleAsync(
        PerfilEvaluacion perfil,
        int sujetoId,
        CancellationToken cancellationToken)
    {
        if (perfil.TipoSujeto == TipoSujetoMedicion.Area)
        {
            return await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.AreaId == sujetoId &&
                        x.Activo,
                    cancellationToken);
        }

        if (!perfil.NivelOrganizacionalId.HasValue)
            return false;

        var nivelId = perfil.NivelOrganizacionalId.Value;

        return await _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AnyAsync(
                e =>
                    e.EmpleadoId == sujetoId &&
                    e.Activo &&
                    _context.EmpleadosNiveles.Any(en =>
                        en.EmpleadoId == e.EmpleadoId &&
                        en.NivelOrganizacionalId == nivelId &&
                        en.Activo &&
                        en.VigenciaHasta == null),
                cancellationToken);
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

    private sealed class SujetoCandidate
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Detalle { get; set; }
    }

    private sealed class ComponenteCandidate
    {
        public int PerfilComponenteId { get; set; }
        public int ComponenteEvaluacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Orden { get; set; }
        public decimal PesoPct { get; set; }
    }
}
