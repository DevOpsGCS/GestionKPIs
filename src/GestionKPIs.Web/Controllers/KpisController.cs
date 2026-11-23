using System.Reflection;
using System.Data;
using System.Data.Common;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.Kpis;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class KpisController : Controller
{
    private const int PageSize = 10;

    private static readonly string[] PeriodicidadesPermitidas =
    {
        "Mensual",
        "Trimestral",
        "Semestral",
        "Anual"
    };

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public KpisController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    // =========================================================
    // INDEX
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        estado = NormalizarEstado(estado);

        var query =
            _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                (x.Descripcion != null &&
                 x.Descripcion.Contains(q)) ||
                (x.InstruccionesCaptura != null &&
                 x.InstruccionesCaptura.Contains(q)));
        }

        query = estado switch
        {
            "inactivos" =>
                query.Where(x => !x.Activo),

            "todos" =>
                query,

            _ =>
                query.Where(x => x.Activo)
        };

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

        var entidades =
            await query
                .OrderBy(x => x.Codigo)
                .ThenBy(x => x.Nombre)
                .Skip(
                    (page - 1) *
                    PageSize)
                .Take(PageSize)
                .ToListAsync(
                    cancellationToken);

        var clasificaciones = await ObtenerClasificacionesBscAsync(
            entidades.Select(x => x.KpiId), cancellationToken);

        var items =
            entidades
                .Select(x =>
                    new KpiListItemViewModel
                    {
                        KpiId =
                            x.KpiId,

                        Codigo =
                            x.Codigo,

                        Nombre =
                            x.Nombre,

                        Periodicidad =
                            x.Periodicidad.ToString(),

                        ObjetivoEstrategicoId = clasificaciones.TryGetValue(x.KpiId, out var bsc) ? bsc.ObjetivoEstrategicoId : null,
                        ObjetivoEstrategicoCodigo = clasificaciones.TryGetValue(x.KpiId, out bsc) ? bsc.ObjetivoEstrategicoCodigo : null,
                        ObjetivoEstrategicoNombre = clasificaciones.TryGetValue(x.KpiId, out bsc) ? bsc.ObjetivoEstrategicoNombre : null,
                        PerspectivaCodigo = clasificaciones.TryGetValue(x.KpiId, out bsc) ? bsc.PerspectivaCodigo : null,
                        PerspectivaNombre = clasificaciones.TryGetValue(x.KpiId, out bsc) ? bsc.PerspectivaNombre : null,

                        Activo =
                            x.Activo,

                        RowVersion =
                            Convert.ToBase64String(
                                x.RowVersion)
                    })
                .ToList();

        return View(
            new KpiIndexViewModel
            {
                Items =
                    items,

                Busqueda =
                    q ?? string.Empty,

                Estado =
                    estado,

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
    // DETAILS
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var kpi =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.KpiId == id,
                    cancellationToken);

        if (kpi is null)
            return NotFound();

        var clasificacion = await ObtenerClasificacionBscAsync(id, cancellationToken);

        var totalPerfiles =
            await _context.PerfilesComponentesKPIs
                .AsNoTracking()
                .CountAsync(
                    x => x.KpiId == id,
                    cancellationToken);

        var totalSujetos =
            await _context.KPIsSujetosMedicion
                .AsNoTracking()
                .CountAsync(
                    x =>
                        x.KpiId == id &&
                        x.Activo,
                    cancellationToken);

        return View(
            new KpiDetailsViewModel
            {
                KpiId =
                    kpi.KpiId,

                Codigo =
                    kpi.Codigo,

                Nombre =
                    kpi.Nombre,

                Descripcion =
                    kpi.Descripcion,

                Periodicidad =
                    kpi.Periodicidad.ToString(),

                ObjetivoEstrategicoId = clasificacion?.ObjetivoEstrategicoId,
                ObjetivoEstrategicoCodigo = clasificacion?.ObjetivoEstrategicoCodigo,
                ObjetivoEstrategicoNombre = clasificacion?.ObjetivoEstrategicoNombre,
                PerspectivaCodigo = clasificacion?.PerspectivaCodigo,
                PerspectivaNombre = clasificacion?.PerspectivaNombre,

                InstruccionesCaptura =
                    kpi.InstruccionesCaptura,

                Activo =
                    kpi.Activo,

                TotalPerfiles =
                    totalPerfiles,

                TotalSujetosMedicion =
                    totalSujetos,

                FechaCreacion =
                    kpi.FechaCreacion,

                UsuarioCreacion =
                    kpi.UsuarioCreacion,

                FechaModificacion =
                    kpi.FechaModificacion,

                UsuarioModificacion =
                    kpi.UsuarioModificacion
            });
    }

    // =========================================================
    // CREATE
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.Crear)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var model = new KpiFormViewModel();

        await CargarComponentesAsync(model, null, cancellationToken);
        await CargarObjetivosEstrategicosAsync(model, null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.Crear)]
    public async Task<IActionResult> Create(
        KpiFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);

        await ValidarFormularioAsync(
            model,
            null,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            await CargarComponentesAsync(model, model.ComponenteEvaluacionId, cancellationToken);
            await CargarObjetivosEstrategicosAsync(model, model.ObjetivoEstrategicoId, cancellationToken);
            return View(model);
        }

        var kpi =
            new Kpi
            {
                Codigo =
                    model.Codigo,

                Nombre =
                    model.Nombre,

                Descripcion =
                    model.Descripcion,

                InstruccionesCaptura =
                    model.InstruccionesCaptura,

                ComponenteEvaluacionId =
                    model.ComponenteEvaluacionId!.Value,

                Activo =
                    true,

                FechaCreacion =
                    DateTimeOffset.UtcNow,

                UsuarioCreacion =
                    _currentUser.AuditUser
            };

        SetEnumProperty(
            kpi,
            nameof(Kpi.Periodicidad),
            model.Periodicidad!);

        _context.KPIs.Add(
            kpi);

        await _context.SaveChangesAsync(
            cancellationToken);

        await ActualizarObjetivoEstrategicoKpiAsync(
            kpi.KpiId, model.ObjetivoEstrategicoId!.Value, cancellationToken);

        SetUiMessage(
            "success",
            "KPI creado",
            $"El KPI \"{kpi.Nombre}\" fue creado correctamente.");

        return RedirectToAction(
            nameof(Index));
    }

    // =========================================================
    // EDIT
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var kpi =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.KpiId == id,
                    cancellationToken);

        if (kpi is null)
            return NotFound();

        if (!kpi.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El KPI \"{kpi.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(
                nameof(Index),
                new
                {
                    estado =
                        "inactivos"
                });
        }

        var clasificacion = await ObtenerClasificacionBscAsync(id, cancellationToken);

        var model = new KpiFormViewModel
            {
                KpiId =
                    kpi.KpiId,

                Codigo =
                    kpi.Codigo,

                Nombre =
                    kpi.Nombre,

                Descripcion =
                    kpi.Descripcion,

                Periodicidad =
                    kpi.Periodicidad.ToString(),

                InstruccionesCaptura =
                    kpi.InstruccionesCaptura,

                ComponenteEvaluacionId =
                    kpi.ComponenteEvaluacionId,

                ObjetivoEstrategicoId = clasificacion?.ObjetivoEstrategicoId,

                RowVersion =
                    Convert.ToBase64String(
                        kpi.RowVersion)
            };

        await CargarComponentesAsync(model, model.ComponenteEvaluacionId, cancellationToken);
        await CargarObjetivosEstrategicosAsync(model, model.ObjetivoEstrategicoId, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        KpiFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.KpiId)
            return BadRequest();

        Normalize(model);

        if (string.IsNullOrWhiteSpace(
            model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        await ValidarFormularioAsync(
            model,
            model.KpiId,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            await CargarComponentesAsync(model, model.ComponenteEvaluacionId, cancellationToken);
            await CargarObjetivosEstrategicosAsync(model, model.ObjetivoEstrategicoId, cancellationToken);
            return View(model);
        }

        var kpi =
            await _context.KPIs
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x => x.KpiId == id,
                    cancellationToken);

        if (kpi is null)
            return NotFound();

        if (!kpi.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El KPI \"{kpi.Nombre}\" está inactivo y no puede editarse.");

            return RedirectToAction(
                nameof(Index),
                new
                {
                    estado =
                        "inactivos"
                });
        }

        try
        {
            _context.Entry(kpi)
                .Property(x =>
                    x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        model.RowVersion!);

            kpi.Codigo =
                model.Codigo;

            kpi.Nombre =
                model.Nombre;

            kpi.Descripcion =
                model.Descripcion;

            kpi.InstruccionesCaptura =
                model.InstruccionesCaptura;

            kpi.ComponenteEvaluacionId =
                model.ComponenteEvaluacionId!.Value;

            kpi.FechaModificacion =
                DateTimeOffset.UtcNow;

            kpi.UsuarioModificacion =
                _currentUser.AuditUser;

            SetEnumProperty(
                kpi,
                nameof(Kpi.Periodicidad),
                model.Periodicidad!);

            await _context.SaveChangesAsync(
                cancellationToken);

            await ActualizarObjetivoEstrategicoKpiAsync(
                kpi.KpiId, model.ObjetivoEstrategicoId!.Value, cancellationToken);

            SetUiMessage(
                "success",
                "KPI actualizado",
                $"El KPI \"{kpi.Nombre}\" fue actualizado correctamente.");

            return RedirectToAction(
                nameof(Index));
        }
        catch (FormatException)
        {
            ModelState.AddModelError(
                string.Empty,
                "La versión del registro no es válida. Vuelva a cargar la pantalla.");
        }
        catch (DbUpdateConcurrencyException)
        {
            var actual =
                await _context.KPIs
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x => x.KpiId == id,
                        cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion =
                Convert.ToBase64String(
                    actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El KPI fue modificado por otro usuario. Revise la información y vuelva a guardar.");
        }

        await CargarComponentesAsync(model, model.ComponenteEvaluacionId, cancellationToken);
        await CargarObjetivosEstrategicosAsync(model, model.ObjetivoEstrategicoId, cancellationToken);
        return View(model);
    }

    // =========================================================
    // INACTIVAR / RESTAURAR
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var kpi =
            await _context.KPIs
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x => x.KpiId == id,
                    cancellationToken);

        if (kpi is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(
            rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro.");

            return RedirectToIndex(
                returnEstado,
                returnQ,
                returnPage);
        }

        if (kpi.Activo)
        {
            var usadoEnPerfil =
                await _context.PerfilesComponentesKPIs
                    .AsNoTracking()
                    .AnyAsync(
                        x => x.KpiId == id,
                        cancellationToken);

            var tieneSujetosActivos =
                await _context.KPIsSujetosMedicion
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.KpiId == id &&
                            x.Activo,
                        cancellationToken);

            if (usadoEnPerfil ||
                tieneSujetosActivos)
            {
                var razones =
                    new List<string>();

                if (usadoEnPerfil)
                {
                    razones.Add(
                        "está asignado como KPI común en uno o más componentes de perfiles");
                }

                if (tieneSujetosActivos)
                {
                    razones.Add(
                        "tiene sujetos de medición activos");
                }

                SetUiMessage(
                    "error",
                    "Inactivación no permitida",
                    $"No se puede inactivar el KPI \"{kpi.Nombre}\" porque {string.Join(" y ", razones)}.");

                return RedirectToIndex(
                    returnEstado,
                    returnQ,
                    returnPage);
            }
        }

        try
        {
            _context.Entry(kpi)
                .Property(x =>
                    x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        rowVersion);

            kpi.Activo =
                !kpi.Activo;

            kpi.FechaModificacion =
                DateTimeOffset.UtcNow;

            kpi.UsuarioModificacion =
                _currentUser.AuditUser;

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                kpi.Activo
                    ? "KPI restaurado"
                    : "KPI inactivado",
                $"El KPI \"{kpi.Nombre}\" fue {(kpi.Activo ? "restaurado" : "inactivado")} correctamente.");
        }
        catch (FormatException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La versión del registro no es válida. Actualice la pantalla e intente nuevamente.");
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "El KPI fue modificado por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToIndex(
            returnEstado,
            returnQ,
            returnPage);
    }

    // =========================================================
    // VALIDACIONES
    // =========================================================

    private async Task ValidarFormularioAsync(
        KpiFormViewModel model,
        int? excluirId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(
            model.Periodicidad) ||
            !PeriodicidadesPermitidas.Contains(
                model.Periodicidad,
                StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(
                nameof(model.Periodicidad),
                "Seleccione una periodicidad válida.");
        }

        if (!model.ComponenteEvaluacionId.HasValue || model.ComponenteEvaluacionId.Value <= 0)
        {
            ModelState.AddModelError(
                nameof(model.ComponenteEvaluacionId),
                "Seleccione un componente de evaluación.");
        }
        else
        {
            var componenteActivo = await _context.ComponentesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(
                    x => x.ComponenteEvaluacionId == model.ComponenteEvaluacionId.Value && x.Activo,
                    cancellationToken);

            if (!componenteActivo)
            {
                ModelState.AddModelError(
                    nameof(model.ComponenteEvaluacionId),
                    "El componente seleccionado no existe o está inactivo.");
            }
        }

        if (!model.ObjetivoEstrategicoId.HasValue || model.ObjetivoEstrategicoId.Value <= 0)
        {
            ModelState.AddModelError(nameof(model.ObjetivoEstrategicoId), "Seleccione un objetivo estratégico.");
        }
        else if (!await ObjetivoEstrategicoActivoExisteAsync(model.ObjetivoEstrategicoId.Value, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.ObjetivoEstrategicoId), "El objetivo estratégico seleccionado no existe o está inactivo.");
        }

        if (!string.IsNullOrWhiteSpace(
            model.Codigo))
        {
            var codigo =
                model.Codigo
                    .ToUpperInvariant();

            var duplicado =
                await _context.KPIs
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.Codigo.ToUpper() ==
                                codigo &&
                            (!excluirId.HasValue ||
                             x.KpiId !=
                                excluirId.Value),
                        cancellationToken);

            if (duplicado)
            {
                ModelState.AddModelError(
                    nameof(model.Codigo),
                    "Ya existe un KPI con ese código.");
            }
        }
    }

    private async Task CargarComponentesAsync(
        KpiFormViewModel model,
        int? incluirId,
        CancellationToken cancellationToken)
    {
        model.Componentes = await _context.ComponentesEvaluacion
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo || (incluirId.HasValue && x.ComponenteEvaluacionId == incluirId.Value))
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Codigo)
            .Select(x => new KpiComponenteOptionViewModel
            {
                ComponenteEvaluacionId = x.ComponenteEvaluacionId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);
    }

    // =========================================================
    // CLASIFICACIÓN ESTRATÉGICA BSC
    // =========================================================

    private async Task CargarObjetivosEstrategicosAsync(
        KpiFormViewModel model,
        int? incluirId,
        CancellationToken cancellationToken)
    {
        const string sql = @"SELECT oe.[ObjetivoEstrategicoId],oe.[Codigo],oe.[Nombre],oe.[Activo],p.[Codigo],p.[Nombre],p.[Activo]
            FROM [kpi].[ObjetivosEstrategicos] oe
            INNER JOIN [kpi].[Perspectivas] p ON p.[PerspectivaId]=oe.[PerspectivaId]
            ORDER BY p.[Codigo],oe.[Codigo]";

        var rows = await QueryBscAsync(sql, cancellationToken, r => new KpiObjetivoEstrategicoOptionViewModel
        {
            ObjetivoEstrategicoId = r.GetInt32(0),
            Codigo = r.GetString(1),
            Nombre = r.GetString(2),
            Activo = r.GetBoolean(3) && r.GetBoolean(6),
            PerspectivaCodigo = r.GetString(4),
            PerspectivaNombre = r.GetString(5)
        });

        model.ObjetivosEstrategicos = rows
            .Where(x => x.Activo || x.ObjetivoEstrategicoId == incluirId)
            .ToList();
    }

    private async Task<bool> ObjetivoEstrategicoActivoExisteAsync(int id, CancellationToken ct)
    {
        const string sql = @"SELECT COUNT(1) FROM [kpi].[ObjetivosEstrategicos] oe
            INNER JOIN [kpi].[Perspectivas] p ON p.[PerspectivaId]=oe.[PerspectivaId]
            WHERE oe.[ObjetivoEstrategicoId]=@id AND oe.[Activo]=1 AND p.[Activo]=1";
        return await ScalarBscIntAsync(sql, ct, ("@id", id)) > 0;
    }

    private async Task ActualizarObjetivoEstrategicoKpiAsync(int kpiId, int objetivoEstrategicoId, CancellationToken ct)
    {
        await ExecuteBscAsync("UPDATE [kpi].[KPIs] SET [ObjetivoEstrategicoId]=@oe WHERE [KpiId]=@kpi", ct,
            ("@oe", objetivoEstrategicoId), ("@kpi", kpiId));
    }

    private async Task<KpiClasificacionBsc?> ObtenerClasificacionBscAsync(int kpiId, CancellationToken ct)
    {
        var d = await ObtenerClasificacionesBscAsync(new[] { kpiId }, ct);
        return d.TryGetValue(kpiId, out var value) ? value : null;
    }

    private async Task<Dictionary<int,KpiClasificacionBsc>> ObtenerClasificacionesBscAsync(IEnumerable<int> ids, CancellationToken ct)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new Dictionary<int,KpiClasificacionBsc>();
        var names = list.Select((_,i) => "@id"+i).ToArray();
        var sql = $@"SELECT k.[KpiId],oe.[ObjetivoEstrategicoId],oe.[Codigo],oe.[Nombre],p.[Codigo],p.[Nombre]
            FROM [kpi].[KPIs] k
            LEFT JOIN [kpi].[ObjetivosEstrategicos] oe ON oe.[ObjetivoEstrategicoId]=k.[ObjetivoEstrategicoId]
            LEFT JOIN [kpi].[Perspectivas] p ON p.[PerspectivaId]=oe.[PerspectivaId]
            WHERE k.[KpiId] IN ({string.Join(",", names)})";
        var ps = list.Select((v,i)=>("@id"+i,(object?)v)).ToArray();
        var rows = await QueryBscAsync(sql, ct, r => new KpiClasificacionBsc
        {
            KpiId=r.GetInt32(0),
            ObjetivoEstrategicoId=r.IsDBNull(1)?null:r.GetInt32(1),
            ObjetivoEstrategicoCodigo=r.IsDBNull(2)?null:r.GetString(2),
            ObjetivoEstrategicoNombre=r.IsDBNull(3)?null:r.GetString(3),
            PerspectivaCodigo=r.IsDBNull(4)?null:r.GetString(4),
            PerspectivaNombre=r.IsDBNull(5)?null:r.GetString(5)
        }, ps);
        return rows.ToDictionary(x=>x.KpiId);
    }

    private async Task<List<T>> QueryBscAsync<T>(string sql,CancellationToken ct,Func<DbDataReader,T> map,params (string Name,object? Value)[] ps)
    {
        var c=_context.Database.GetDbConnection(); var close=c.State!=ConnectionState.Open; if(close)await c.OpenAsync(ct);
        try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddBscParameter(cmd,p.Name,p.Value);await using var r=await cmd.ExecuteReaderAsync(ct);var l=new List<T>();while(await r.ReadAsync(ct))l.Add(map(r));return l;}
        finally{if(close)await c.CloseAsync();}
    }
    private async Task<int> ExecuteBscAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] ps)
    {var c=_context.Database.GetDbConnection();var close=c.State!=ConnectionState.Open;if(close)await c.OpenAsync(ct);try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddBscParameter(cmd,p.Name,p.Value);return await cmd.ExecuteNonQueryAsync(ct);}finally{if(close)await c.CloseAsync();}}
    private async Task<int> ScalarBscIntAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] ps)
    {var c=_context.Database.GetDbConnection();var close=c.State!=ConnectionState.Open;if(close)await c.OpenAsync(ct);try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddBscParameter(cmd,p.Name,p.Value);return Convert.ToInt32((await cmd.ExecuteScalarAsync(ct))??0);}finally{if(close)await c.CloseAsync();}}
    private static void AddBscParameter(DbCommand cmd,string name,object? value){var p=cmd.CreateParameter();p.ParameterName=name;p.Value=value??DBNull.Value;cmd.Parameters.Add(p);}
    private sealed class KpiClasificacionBsc
    {public int KpiId{get;set;}public int? ObjetivoEstrategicoId{get;set;}public string? ObjetivoEstrategicoCodigo{get;set;}public string? ObjetivoEstrategicoNombre{get;set;}public string? PerspectivaCodigo{get;set;}public string? PerspectivaNombre{get;set;}}

    // =========================================================
    // UTILIDADES
    // =========================================================

    private static void SetEnumProperty(
        object entity,
        string propertyName,
        string value)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"No existe la propiedad {propertyName}.");

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ?? property.PropertyType;

        if (!targetType.IsEnum)
        {
            throw new InvalidOperationException(
                $"La propiedad {propertyName} no es un enum.");
        }

        var enumValue =
            Enum.Parse(
                targetType,
                value,
                ignoreCase: true);

        property.SetValue(
            entity,
            enumValue);
    }

    private static void Normalize(
        KpiFormViewModel model)
    {
        model.Codigo =
            (model.Codigo ??
             string.Empty)
                .Trim()
                .ToUpperInvariant();

        model.Nombre =
            (model.Nombre ??
             string.Empty)
                .Trim();

        model.Descripcion =
            string.IsNullOrWhiteSpace(
                model.Descripcion)
                ? null
                : model.Descripcion.Trim();

        model.InstruccionesCaptura =
            string.IsNullOrWhiteSpace(
                model.InstruccionesCaptura)
                ? null
                : model.InstruccionesCaptura.Trim();

        model.Periodicidad =
            NormalizarValor(
                model.Periodicidad,
                PeriodicidadesPermitidas);
    }

    private static string? NormalizarValor(
        string? value,
        IEnumerable<string> values)
    {
        if (string.IsNullOrWhiteSpace(
            value))
        {
            return null;
        }

        return values.FirstOrDefault(x =>
            string.Equals(
                x,
                value.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizarEstado(
        string? estado)
    {
        var valor =
            string.IsNullOrWhiteSpace(
                estado)
                ? "activos"
                : estado.Trim()
                    .ToLowerInvariant();

        return valor is
            "activos" or
            "inactivos" or
            "todos"
                ? valor
                : "activos";
    }

    private IActionResult RedirectToIndex(
        string? estado,
        string? q,
        int page)
    {
        return RedirectToAction(
            nameof(Index),
            new
            {
                estado,
                q,
                page =
                    Math.Max(
                        1,
                        page)
            });
    }

    private void SetUiMessage(
        string type,
        string title,
        string message)
    {
        TempData["UiMessage.Type"] =
            type;

        TempData["UiMessage.Title"] =
            title;

        TempData["UiMessage.Text"] =
            message;
    }
}
