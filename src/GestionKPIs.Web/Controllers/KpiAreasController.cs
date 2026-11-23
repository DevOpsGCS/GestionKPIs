using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.KpiAreas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class KpiAreasController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public KpiAreasController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    // =========================================================
    // ÁREAS DISPONIBLES PARA ASIGNACIÓN MASIVA
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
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
            .Select(x => new KpiAreaEsquemaOptionViewModel
            {
                EsquemaEvaluacionId = x.EsquemaEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre
            })
            .ToListAsync(cancellationToken);

        if (esquemas.Count == 0)
        {
            return View(new KpiAreaIndexViewModel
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

        var perfiles = await _context.PerfilesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x =>
                x.EsquemaEvaluacionId == esquemaId.Value &&
                x.Activo &&
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.NivelOrganizacionalId.HasValue)
            .Select(x => new
            {
                x.PerfilEvaluacionId,
                NivelOrganizacionalId = x.NivelOrganizacionalId!.Value
            })
            .ToListAsync(cancellationToken);

        var perfilesPorNivel = perfiles
            .GroupBy(x => x.NivelOrganizacionalId)
            .ToDictionary(
                x => x.Key,
                x => x.Select(p => p.PerfilEvaluacionId).ToArray());

        var areasQuery = _context.Areas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo)
            .Select(x => new
            {
                x.AreaId,
                x.Codigo,
                x.Nombre,
                DireccionNombre = x.Direccion.Nombre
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

        var areas = await areasQuery
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var areaIds = areas.Select(x => x.AreaId).ToArray();

        var empleados = areaIds.Length == 0
            ? new List<EmpleadoAreaLite>()
            : await _context.Empleados
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.AreaId.HasValue &&
                    areaIds.Contains(x.AreaId.Value))
                .Select(x => new EmpleadoAreaLite
                {
                    EmpleadoId = x.EmpleadoId,
                    AreaId = x.AreaId!.Value
                })
                .ToListAsync(cancellationToken);

        var empleadoIds = empleados.Select(x => x.EmpleadoId).ToArray();

        var niveles = empleadoIds.Length == 0
            ? new List<EmpleadoNivelLite>()
            : await _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId) &&
                    x.Activo &&
                    x.VigenciaHasta == null)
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

        var todosItems = new List<KpiAreaListItemViewModel>();

        foreach (var area in areas)
        {
            var empleadosArea = empleados
                .Where(x => x.AreaId == area.AreaId)
                .ToList();

            var perfilesDetectados = new HashSet<int>();
            var sinPerfil = 0;

            foreach (var empleado in empleadosArea)
            {
                if (!nivelPorEmpleado.TryGetValue(
                        empleado.EmpleadoId,
                        out var nivelId) ||
                    !perfilesPorNivel.TryGetValue(
                        nivelId,
                        out var perfilIds) ||
                    perfilIds.Length != 1)
                {
                    sinPerfil++;
                    continue;
                }

                perfilesDetectados.Add(perfilIds[0]);
            }

            todosItems.Add(new KpiAreaListItemViewModel
            {
                AreaId = area.AreaId,
                Codigo = area.Codigo,
                Nombre = area.Nombre,
                DireccionNombre = area.DireccionNombre,
                TotalEmpleados = empleadosArea.Count,
                TotalPerfiles = perfilesDetectados.Count,
                EmpleadosSinPerfil = sinPerfil
            });
        }

        var totalRegistros = todosItems.Count;
        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var paginaItems = todosItems
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        var esquemaNombre = esquemas
            .First(x => x.EsquemaEvaluacionId == esquemaId.Value)
            .Nombre;

        return View(new KpiAreaIndexViewModel
        {
            EsquemaEvaluacionId = esquemaId,
            EsquemaNombre = esquemaNombre,
            Busqueda = q ?? string.Empty,
            Esquemas = esquemas,
            Items = paginaItems,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = totalRegistros
        });
    }

    // =========================================================
    // CONFIGURAR KPI POR ÁREA
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Configure(
        int esquemaId,
        int areaId,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken)) return Forbid();

        var model = await ConstruirModeloAsync(
            esquemaId,
            areaId,
            null,
            cancellationToken);

        if (model is null)
            return NotFound();

        if (model.EmpleadosIncluidos == 0)
        {
            SetUiMessage(
                "error",
                "Sin empleados elegibles",
                "No se encontraron empleados activos del área con un nivel y perfil válidos dentro del esquema seleccionado.");

            return RedirectToAction(nameof(Index), new { esquemaId });
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.ConfigurarSujetos)]
    public async Task<IActionResult> Configure(
        KpiAreaConfigViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(model.AreaId, cancellationToken)) return Forbid();

        var runtime = await CargarRuntimeAsync(
            model.EsquemaEvaluacionId,
            model.AreaId,
            cancellationToken);

        if (runtime is null)
            return NotFound();

        await ValidarModeloAsync(
            model,
            runtime,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            var reconstruido = await ConstruirModeloAsync(
                model.EsquemaEvaluacionId,
                model.AreaId,
                model,
                cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(reconstruido);
        }

        var vigenciaDesde = model.VigenciaDesde!.Value;

        var componentesConfigurables = ObtenerComponentesConfigurables(runtime);
        var componenteIds = componentesConfigurables
            .Select(x => x.ComponenteEvaluacionId)
            .ToHashSet();

        var perfilesComponentes = runtime.PerfilesComponentes
            .Where(x => componenteIds.Contains(x.ComponenteEvaluacionId))
            .ToList();

        var perfilComponenteIds = perfilesComponentes
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .ToArray();

        var empleadoIds = runtime.Empleados
            .Select(x => x.EmpleadoId)
            .Distinct()
            .ToArray();

        var filasExistentes = await _context.KPIsSujetosMedicion
            .Where(x =>
                x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                x.EmpleadoId.HasValue &&
                empleadoIds.Contains(x.EmpleadoId.Value) &&
                x.PerfilComponenteId.HasValue &&
                perfilComponenteIds.Contains(x.PerfilComponenteId.Value))
            .ToListAsync(cancellationToken);

        var idsMismaFecha = filasExistentes
            .Where(x => x.VigenciaDesde == vigenciaDesde)
            .Select(x => x.KpiSujetoMedicionId)
            .Distinct()
            .ToArray();

        var idsConDependencia = new HashSet<int>();

        if (idsMismaFecha.Length > 0)
        {
            var conAsignacion = await _context.KPIsAsignaciones
                .AsNoTracking()
                .Where(x => idsMismaFecha.Contains(x.KpiSujetoMedicionId))
                .Select(x => x.KpiSujetoMedicionId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var id in conAsignacion)
                idsConDependencia.Add(id);

            var conEvaluacion = await _context.EvaluacionesKPIs
                .AsNoTracking()
                .Where(x =>
                    x.KpiSujetoMedicionId.HasValue &&
                    idsMismaFecha.Contains(x.KpiSujetoMedicionId.Value))
                .Select(x => x.KpiSujetoMedicionId!.Value)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var id in conEvaluacion)
                idsConDependencia.Add(id);
        }

        var conflictos = new List<string>();

        foreach (var empleado in runtime.Empleados)
        {
            foreach (var componente in componentesConfigurables)
            {
                var pc = runtime.PerfilesComponentes.First(x =>
                    x.PerfilEvaluacionId == empleado.PerfilEvaluacionId &&
                    x.ComponenteEvaluacionId == componente.ComponenteEvaluacionId);

                var filas = filasExistentes
                    .Where(x =>
                        x.EmpleadoId == empleado.EmpleadoId &&
                        x.PerfilComponenteId == pc.PerfilComponenteId)
                    .ToList();

                var activas = filas.Where(x => x.Activo).ToList();

                if (activas.Count > 0 &&
                    activas.Max(x => x.VigenciaDesde) > vigenciaDesde)
                {
                    conflictos.Add(
                        $"{empleado.Codigo} - {empleado.Nombre}: existe una configuración activa posterior a {vigenciaDesde:dd/MM/yyyy}.");
                    continue;
                }

                if (filas.Any(x =>
                    x.VigenciaDesde == vigenciaDesde &&
                    idsConDependencia.Contains(x.KpiSujetoMedicionId)))
                {
                    conflictos.Add(
                        $"{empleado.Codigo} - {empleado.Nombre}: la configuración de {vigenciaDesde:dd/MM/yyyy} ya está siendo utilizada. Use una fecha posterior.");
                }
            }
        }

        if (conflictos.Count > 0)
        {
            foreach (var conflicto in conflictos.Take(10))
                ModelState.AddModelError(string.Empty, conflicto);

            if (conflictos.Count > 10)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Existen {conflictos.Count - 10} conflicto(s) adicionales. Corrija la vigencia antes de continuar.");
            }

            var reconstruido = await ConstruirModeloAsync(
                model.EsquemaEvaluacionId,
                model.AreaId,
                model,
                cancellationToken);

            return View(reconstruido!);
        }

        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        try
        {
            // Eliminar versiones de la misma fecha únicamente cuando aún no
            // tienen dependencias. Las versiones anteriores se cierran.
            var mismaFechaSinUso = filasExistentes
                .Where(x =>
                    x.VigenciaDesde == vigenciaDesde &&
                    !idsConDependencia.Contains(x.KpiSujetoMedicionId))
                .ToList();

            if (mismaFechaSinUso.Count > 0)
                _context.KPIsSujetosMedicion.RemoveRange(mismaFechaSinUso);

            foreach (var fila in filasExistentes.Where(x =>
                x.Activo &&
                x.VigenciaDesde < vigenciaDesde))
            {
                fila.Activo = false;
                fila.VigenciaHasta = vigenciaDesde.AddDays(-1);
                fila.FechaModificacion = DateTimeOffset.UtcNow;
                fila.UsuarioModificacion = _currentUser.AuditUser;
            }

            var nuevos = 0;

            foreach (var empleado in runtime.Empleados)
            {
                foreach (var componente in componentesConfigurables)
                {
                    var postedComponente = model.Componentes.First(x =>
                        x.ComponenteEvaluacionId == componente.ComponenteEvaluacionId);

                    var pc = runtime.PerfilesComponentes.First(x =>
                        x.PerfilEvaluacionId == empleado.PerfilEvaluacionId &&
                        x.ComponenteEvaluacionId == componente.ComponenteEvaluacionId);

                    foreach (var kpi in postedComponente.Kpis.Where(x => x.Seleccionado))
                    {
                        var peso = kpi.Pesos.First(x =>
                            x.PerfilEvaluacionId == empleado.PerfilEvaluacionId &&
                            x.PerfilComponenteId == pc.PerfilComponenteId);

                        _context.KPIsSujetosMedicion.Add(new KpiSujetoMedicion
                        {
                            PerfilComponenteId = pc.PerfilComponenteId,
                            KpiId = kpi.KpiId,
                            TipoSujeto = TipoSujetoMedicion.Empleado,
                            AreaId = null,
                            EmpleadoId = empleado.EmpleadoId,
                            PesoPct = peso.PesoPct!.Value,
                            VigenciaDesde = vigenciaDesde,
                            VigenciaHasta = null,
                            Activo = true,
                            FechaCreacion = DateTimeOffset.UtcNow,
                            UsuarioCreacion = _currentUser.AuditUser
                        });

                        nuevos++;
                    }
                }
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            SetUiMessage(
                "success",
                "KPI por área asignados",
                $"Se aplicó la configuración de {model.AreaNombre} a {runtime.Empleados.Count} empleado(s). Se generaron {nuevos} asignaciones de KPI respetando el peso definido para cada perfil.");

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
                "No fue posible aplicar la configuración masiva. Actualice la pantalla y verifique que no exista otra versión con la misma vigencia.");

            var reconstruido = await ConstruirModeloAsync(
                model.EsquemaEvaluacionId,
                model.AreaId,
                model,
                cancellationToken);

            return View(reconstruido!);
        }
    }

    // =========================================================
    // VALIDACIÓN
    // =========================================================

    private async Task ValidarModeloAsync(
        KpiAreaConfigViewModel model,
        AreaRuntime runtime,
        CancellationToken cancellationToken)
    {
        if (runtime.Empleados.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "El área ya no tiene empleados elegibles para el esquema seleccionado.");
            return;
        }

        if (runtime.NivelesConPerfilAmbiguo.Count > 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Existen niveles organizacionales con más de un perfil activo dentro del mismo esquema. Corrija los perfiles antes de usar la asignación por área.");
        }

        if (!model.VigenciaDesde.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.VigenciaDesde),
                "La vigencia desde es obligatoria.");
        }
        else
        {
            if (model.VigenciaDesde.Value < runtime.EsquemaVigenciaDesde)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    $"La vigencia no puede iniciar antes del esquema ({runtime.EsquemaVigenciaDesde:dd/MM/yyyy}).");
            }

            if (runtime.EsquemaVigenciaHasta.HasValue &&
                model.VigenciaDesde.Value > runtime.EsquemaVigenciaHasta.Value)
            {
                ModelState.AddModelError(
                    nameof(model.VigenciaDesde),
                    $"La vigencia no puede iniciar después del esquema ({runtime.EsquemaVigenciaHasta.Value:dd/MM/yyyy}).");
            }
        }

        var componentesConfigurables = ObtenerComponentesConfigurables(runtime);

        if (componentesConfigurables.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "No hay componentes disponibles para configuración por área. Revise si los perfiles usan KPI comunes o si falta algún componente en uno de los perfiles.");
            return;
        }

        var idsKpiSeleccionados = new List<int>();

        foreach (var componenteRuntime in componentesConfigurables)
        {
            var componentePost = model.Componentes.FirstOrDefault(x =>
                x.ComponenteEvaluacionId == componenteRuntime.ComponenteEvaluacionId);

            if (componentePost is null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"La estructura del componente {componenteRuntime.Nombre} cambió. Actualice la pantalla.");
                continue;
            }

            var kpiIdsValidos = runtime.Kpis
                .Where(x => x.ComponenteEvaluacionId == componenteRuntime.ComponenteEvaluacionId)
                .Select(x => x.KpiId)
                .ToHashSet();

            var seleccionados = componentePost.Kpis
                .Where(x => x.Seleccionado && kpiIdsValidos.Contains(x.KpiId))
                .ToList();

            if (seleccionados.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"El componente \"{componenteRuntime.Nombre}\" debe tener al menos un KPI seleccionado.");
                continue;
            }

            idsKpiSeleccionados.AddRange(seleccionados.Select(x => x.KpiId));

            foreach (var perfil in runtime.Perfiles)
            {
                var pc = runtime.PerfilesComponentes.First(x =>
                    x.PerfilEvaluacionId == perfil.PerfilEvaluacionId &&
                    x.ComponenteEvaluacionId == componenteRuntime.ComponenteEvaluacionId);

                decimal total = 0m;

                foreach (var kpi in seleccionados)
                {
                    var peso = kpi.Pesos.FirstOrDefault(x =>
                        x.PerfilEvaluacionId == perfil.PerfilEvaluacionId &&
                        x.PerfilComponenteId == pc.PerfilComponenteId);

                    if (peso is null ||
                        !peso.PesoPct.HasValue ||
                        peso.PesoPct.Value <= 0m ||
                        peso.PesoPct.Value > 100m)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"El KPI \"{kpi.Nombre}\" debe tener un peso válido para el perfil {perfil.Codigo}.");
                        continue;
                    }

                    total += peso.PesoPct.Value;
                }

                if (Math.Abs(total - 100m) > 0.0001m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"Los pesos de \"{componenteRuntime.Nombre}\" para el perfil {perfil.Codigo} deben sumar exactamente 100%. Actualmente suman {total:0.##}%.");
                }
            }
        }

        if (idsKpiSeleccionados
            .GroupBy(x => x)
            .Any(x => x.Count() > 1))
        {
            ModelState.AddModelError(
                string.Empty,
                "Un mismo KPI no puede asignarse a más de un componente dentro de la configuración del área.");
        }

        var idsDistintos = idsKpiSeleccionados.Distinct().ToArray();

        if (idsDistintos.Length > 0)
        {
            var activos = await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => idsDistintos.Contains(x.KpiId) && x.Activo)
                .Select(x => x.KpiId)
                .ToListAsync(cancellationToken);

            if (idsDistintos.Except(activos).Any())
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Uno o más KPI seleccionados están inactivos o ya no existen.");
            }
        }
    }

    // =========================================================
    // CONSTRUCCIÓN DE PANTALLAS
    // =========================================================

    private async Task<KpiAreaConfigViewModel?> ConstruirModeloAsync(
        int esquemaId,
        int areaId,
        KpiAreaConfigViewModel? posted,
        CancellationToken cancellationToken)
    {
        var runtime = await CargarRuntimeAsync(
            esquemaId,
            areaId,
            cancellationToken);

        if (runtime is null)
            return null;

        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var sugerida = hoy < runtime.EsquemaVigenciaDesde
            ? runtime.EsquemaVigenciaDesde
            : hoy;

        if (runtime.EsquemaVigenciaHasta.HasValue &&
            sugerida > runtime.EsquemaVigenciaHasta.Value)
        {
            sugerida = runtime.EsquemaVigenciaHasta.Value;
        }

        var model = new KpiAreaConfigViewModel
        {
            EsquemaEvaluacionId = runtime.EsquemaEvaluacionId,
            AreaId = runtime.AreaId,
            EsquemaCodigo = runtime.EsquemaCodigo,
            EsquemaNombre = runtime.EsquemaNombre,
            AreaCodigo = runtime.AreaCodigo,
            AreaNombre = runtime.AreaNombre,
            DireccionNombre = runtime.DireccionNombre,
            EmpleadosIncluidos = runtime.Empleados.Count,
            EmpleadosExcluidos = runtime.EmpleadosExcluidos,
            VigenciaDesde = posted?.VigenciaDesde ?? sugerida,
            Perfiles = runtime.Perfiles
                .OrderBy(x => x.Codigo)
                .Select(x => new KpiAreaPerfilViewModel
                {
                    PerfilEvaluacionId = x.PerfilEvaluacionId,
                    Codigo = x.Codigo,
                    Nombre = x.Nombre,
                    NivelNombre = x.NivelNombre,
                    TotalEmpleados = x.TotalEmpleados
                })
                .ToList()
        };

        var pcIds = runtime.PerfilesComponentes
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .ToArray();

        var empleadoIds = runtime.Empleados
            .Select(x => x.EmpleadoId)
            .Distinct()
            .ToArray();

        var asignaciones = pcIds.Length == 0 || empleadoIds.Length == 0
            ? new List<KpiSujetoMedicion>()
            : await _context.KPIsSujetosMedicion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.TipoSujeto == TipoSujetoMedicion.Empleado &&
                    x.EmpleadoId.HasValue &&
                    empleadoIds.Contains(x.EmpleadoId.Value) &&
                    x.PerfilComponenteId.HasValue &&
                    pcIds.Contains(x.PerfilComponenteId.Value))
                .ToListAsync(cancellationToken);

        foreach (var componenteRuntime in runtime.Componentes
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Nombre))
        {
            var perfilesComponente = runtime.PerfilesComponentes
                .Where(x => x.ComponenteEvaluacionId == componenteRuntime.ComponenteEvaluacionId)
                .ToList();

            var faltanPerfiles = perfilesComponente
                .Select(x => x.PerfilEvaluacionId)
                .Distinct()
                .Count() != runtime.Perfiles.Count;

            var tieneComun = perfilesComponente.Any(x => x.TieneKpiComun);

            var bloqueado = faltanPerfiles || tieneComun;
            string? motivo = null;

            if (faltanPerfiles)
            {
                motivo = "Este componente no está configurado en todos los perfiles presentes en el área.";
            }
            else if (tieneComun)
            {
                var perfilesComun = perfilesComponente
                    .Where(x => x.TieneKpiComun)
                    .Select(x => x.PerfilCodigo)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToArray();

                motivo = $"No se puede administrar por área porque utiliza KPI comunes en: {string.Join(", ", perfilesComun)}.";
            }

            var componenteVm = new KpiAreaComponenteViewModel
            {
                ComponenteEvaluacionId = componenteRuntime.ComponenteEvaluacionId,
                Codigo = componenteRuntime.Codigo,
                Nombre = componenteRuntime.Nombre,
                Orden = componenteRuntime.Orden,
                Bloqueado = bloqueado,
                MotivoBloqueo = motivo
            };

            foreach (var kpiRuntime in runtime.Kpis
                .Where(x => x.ComponenteEvaluacionId == componenteRuntime.ComponenteEvaluacionId))
            {
                var kpiVm = new KpiAreaKpiItemViewModel
                {
                    KpiId = kpiRuntime.KpiId,
                    Codigo = kpiRuntime.Codigo,
                    Nombre = kpiRuntime.Nombre,
                    Periodicidad = kpiRuntime.Periodicidad
                };

                var totalConAsignacion = 0;
                var tieneMixtos = false;

                foreach (var perfil in runtime.Perfiles.OrderBy(x => x.Codigo))
                {
                    var pc = perfilesComponente.FirstOrDefault(x =>
                        x.PerfilEvaluacionId == perfil.PerfilEvaluacionId);

                    if (pc is null)
                        continue;

                    var empleadosPerfil = runtime.Empleados
                        .Where(x => x.PerfilEvaluacionId == perfil.PerfilEvaluacionId)
                        .Select(x => x.EmpleadoId)
                        .ToArray();

                    var filas = asignaciones
                        .Where(x =>
                            x.PerfilComponenteId == pc.PerfilComponenteId &&
                            x.KpiId == kpiRuntime.KpiId &&
                            x.EmpleadoId.HasValue &&
                            empleadosPerfil.Contains(x.EmpleadoId.Value))
                        .ToList();

                    totalConAsignacion += filas.Count;

                    var pesosDistintos = filas
                        .Where(x => x.PesoPct.HasValue)
                        .Select(x => x.PesoPct!.Value)
                        .Distinct()
                        .ToList();

                    var completoPerfil = filas.Count == empleadosPerfil.Length && empleadosPerfil.Length > 0;
                    var pesoUniforme = completoPerfil && pesosDistintos.Count == 1;
                    var mixtoPerfil = filas.Count > 0 && (!completoPerfil || !pesoUniforme);

                    if (mixtoPerfil)
                        tieneMixtos = true;

                    kpiVm.Pesos.Add(new KpiAreaPesoPerfilViewModel
                    {
                        PerfilEvaluacionId = perfil.PerfilEvaluacionId,
                        PerfilComponenteId = pc.PerfilComponenteId,
                        PerfilCodigo = perfil.Codigo,
                        PerfilNombre = perfil.Nombre,
                        TotalEmpleados = empleadosPerfil.Length,
                        PesoPct = pesoUniforme ? pesosDistintos[0] : null,
                        ConfiguracionMixta = mixtoPerfil
                    });
                }

                kpiVm.Seleccionado =
                    !bloqueado &&
                    runtime.Empleados.Count > 0 &&
                    totalConAsignacion == runtime.Empleados.Count &&
                    kpiVm.Pesos.Count == runtime.Perfiles.Count &&
                    kpiVm.Pesos.All(x => x.PesoPct.HasValue);

                kpiVm.ConfiguracionMixta =
                    !kpiVm.Seleccionado &&
                    (totalConAsignacion > 0 || tieneMixtos);

                componenteVm.Kpis.Add(kpiVm);
            }

            model.Componentes.Add(componenteVm);
        }

        if (posted is not null)
            AplicarPosted(model, posted);

        return model;
    }

    private async Task<AreaRuntime?> CargarRuntimeAsync(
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
            .Where(x =>
                x.Activo &&
                x.AreaId == areaId)
            .Select(x => new
            {
                x.EmpleadoId,
                x.Codigo,
                Nombre = x.NombreCompleto
            })
            .OrderBy(x => x.Nombre)
            .ToListAsync(cancellationToken);

        var empleadoIds = empleadosDb.Select(x => x.EmpleadoId).ToArray();

        var niveles = empleadoIds.Length == 0
            ? new List<EmpleadoNivelLite>()
            : await _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    empleadoIds.Contains(x.EmpleadoId) &&
                    x.Activo &&
                    x.VigenciaHasta == null)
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

        var nivelesPresentesEnArea = nivelPorEmpleado.Values.ToHashSet();

        var ambiguos = perfilesPorNivel
            .Where(x =>
                x.Value.Count > 1 &&
                nivelesPresentesEnArea.Contains(x.Key))
            .Select(x => x.Key)
            .ToHashSet();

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
                NivelOrganizacionalId = nivelId,
                PerfilEvaluacionId = perfil.PerfilEvaluacionId
            });
        }

        var perfilesUsadosIds = empleados
            .Select(x => x.PerfilEvaluacionId)
            .Distinct()
            .ToHashSet();

        var perfilesUsados = perfilesDb
            .Where(x => perfilesUsadosIds.Contains(x.PerfilEvaluacionId))
            .ToList();

        foreach (var perfil in perfilesUsados)
        {
            perfil.TotalEmpleados = empleados.Count(x =>
                x.PerfilEvaluacionId == perfil.PerfilEvaluacionId);
        }

        var perfilIds = perfilesUsados.Select(x => x.PerfilEvaluacionId).ToArray();

        var pcDb = perfilIds.Length == 0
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
                    ComponenteEvaluacionId = x.ComponenteEvaluacionId,
                    ComponenteCodigo = x.ComponenteEvaluacion.Codigo,
                    ComponenteNombre = x.ComponenteEvaluacion.Nombre,
                    Orden = x.Orden,
                    TieneKpiComun = _context.PerfilesComponentesKPIs.Any(pk =>
                        pk.PerfilComponenteId == x.PerfilComponenteId)
                })
                .ToListAsync(cancellationToken);

        foreach (var pc in pcDb)
        {
            pc.PerfilCodigo = perfilesUsados
                .First(x => x.PerfilEvaluacionId == pc.PerfilEvaluacionId)
                .Codigo;
        }

        var componentes = pcDb
            .GroupBy(x => new
            {
                x.ComponenteEvaluacionId,
                x.ComponenteCodigo,
                x.ComponenteNombre
            })
            .Select(x => new ComponenteRuntime
            {
                ComponenteEvaluacionId = x.Key.ComponenteEvaluacionId,
                Codigo = x.Key.ComponenteCodigo,
                Nombre = x.Key.ComponenteNombre,
                Orden = x.Min(z => z.Orden)
            })
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Nombre)
            .ToList();

        var kpis = await _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .Select(x => new KpiRuntime
            {
                KpiId = x.KpiId,
                ComponenteEvaluacionId = x.ComponenteEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Periodicidad = x.Periodicidad.ToString()
            })
            .ToListAsync(cancellationToken);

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
            Empleados = empleados,
            EmpleadosExcluidos = excluidos,
            Perfiles = perfilesUsados,
            PerfilesComponentes = pcDb,
            Componentes = componentes,
            Kpis = kpis,
            NivelesConPerfilAmbiguo = ambiguos
        };
    }

    private static List<ComponenteRuntime> ObtenerComponentesConfigurables(
        AreaRuntime runtime)
    {
        return runtime.Componentes
            .Where(c =>
            {
                var pcs = runtime.PerfilesComponentes
                    .Where(x => x.ComponenteEvaluacionId == c.ComponenteEvaluacionId)
                    .ToList();

                var cubreTodos = pcs
                    .Select(x => x.PerfilEvaluacionId)
                    .Distinct()
                    .Count() == runtime.Perfiles.Count;

                return cubreTodos && !pcs.Any(x => x.TieneKpiComun);
            })
            .ToList();
    }

    private static void AplicarPosted(
        KpiAreaConfigViewModel destino,
        KpiAreaConfigViewModel posted)
    {
        foreach (var componente in destino.Componentes)
        {
            var postComponente = posted.Componentes.FirstOrDefault(x =>
                x.ComponenteEvaluacionId == componente.ComponenteEvaluacionId);

            if (postComponente is null)
                continue;

            foreach (var kpi in componente.Kpis)
            {
                var postKpi = postComponente.Kpis.FirstOrDefault(x =>
                    x.KpiId == kpi.KpiId);

                if (postKpi is null)
                    continue;

                kpi.Seleccionado = postKpi.Seleccionado;

                foreach (var peso in kpi.Pesos)
                {
                    var postPeso = postKpi.Pesos.FirstOrDefault(x =>
                        x.PerfilEvaluacionId == peso.PerfilEvaluacionId);

                    if (postPeso is not null)
                        peso.PesoPct = postPeso.PesoPct;
                }
            }
        }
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

    private sealed class EmpleadoAreaLite
    {
        public int EmpleadoId { get; set; }
        public int AreaId { get; set; }
    }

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
        public int NivelOrganizacionalId { get; set; }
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
        public string PerfilCodigo { get; set; } = string.Empty;
        public int ComponenteEvaluacionId { get; set; }
        public string ComponenteCodigo { get; set; } = string.Empty;
        public string ComponenteNombre { get; set; } = string.Empty;
        public int Orden { get; set; }
        public bool TieneKpiComun { get; set; }
    }

    private sealed class ComponenteRuntime
    {
        public int ComponenteEvaluacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Orden { get; set; }
    }

    private sealed class KpiRuntime
    {
        public int KpiId { get; set; }
        public int? ComponenteEvaluacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Periodicidad { get; set; } = string.Empty;
    }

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

        public int EmpleadosExcluidos { get; set; }
        public List<EmpleadoRuntime> Empleados { get; set; } = new();
        public List<PerfilRuntime> Perfiles { get; set; } = new();
        public List<PerfilComponenteRuntime> PerfilesComponentes { get; set; } = new();
        public List<ComponenteRuntime> Componentes { get; set; } = new();
        public List<KpiRuntime> Kpis { get; set; } = new();
        public HashSet<int> NivelesConPerfilAmbiguo { get; set; } = new();
    }
}
