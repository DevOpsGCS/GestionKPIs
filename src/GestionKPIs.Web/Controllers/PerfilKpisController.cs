using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.PerfilKpis;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class PerfilKpisController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IUserScopeService _userScope;

    public PerfilKpisController(
        ApplicationDbContext context,
        IUserScopeService userScope)
    {
        _context = context;
        _userScope = userScope;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Kpi.Asignar)]
    public async Task<IActionResult> Configure(
        int perfilId,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var model =
            await ConstruirModeloAsync(
                perfilId,
                null,
                cancellationToken);

        if (model is null)
            return NotFound();

        if (model.Componentes.Count == 0)
        {
            SetUiMessage(
                "error",
                "Configuración pendiente",
                "El perfil no tiene componentes activos. Primero configure las ponderaciones del perfil.");

            return RedirectToAction(
                "Index",
                "PerfilesEvaluacion");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Kpi.Asignar)]
    public async Task<IActionResult> Configure(
        PerfilKpiConfigViewModel model,
        CancellationToken cancellationToken = default)
    {
        var scope = await _userScope.GetCurrentAsync(cancellationToken);
        if (!scope.AlcanceGlobal) return Forbid();

        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId ==
                            model.PerfilEvaluacionId,
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        if (!perfil.Activo)
        {
            SetUiMessage(
                "error",
                "Configuración no permitida",
                "El perfil de evaluación está inactivo.");

            return RedirectToAction(
                "Index",
                "PerfilesEvaluacion");
        }

        var rowVersionActual =
            Convert.ToBase64String(
                perfil.RowVersion);

        if (!string.Equals(
            rowVersionActual,
            model.PerfilRowVersion,
            StringComparison.Ordinal))
        {
            ModelState.AddModelError(
                string.Empty,
                "El perfil fue modificado por otro usuario. Actualice la pantalla antes de guardar la distribución de KPI.");
        }

        await ValidarConfiguracionAsync(
            model,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            var reconstruido =
                await ConstruirModeloAsync(
                    model.PerfilEvaluacionId,
                    model,
                    cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(
                reconstruido);
        }

        var componenteIds =
            model.Componentes
                .Select(x =>
                    x.PerfilComponenteId)
                .ToArray();

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(
                    cancellationToken);

        var existentes =
            await _context.PerfilesComponentesKPIs
                .Where(x =>
                    componenteIds.Contains(
                        x.PerfilComponenteId))
                .ToListAsync(
                    cancellationToken);

        _context.PerfilesComponentesKPIs
            .RemoveRange(
                existentes);

        foreach (var componenteVm in
            model.Componentes)
        {
            var componenteDb =
                await _context.PerfilesComponentes
                    .FirstAsync(
                        x =>
                            x.PerfilComponenteId ==
                                componenteVm.PerfilComponenteId,
                        cancellationToken);

            TrySetEnumProperty(
                componenteDb,
                "ModoPonderacionKpi",
                "Manual");

            var seleccionados =
                componenteVm.Kpis
                    .Where(x =>
                        x.Seleccionado)
                    .OrderBy(x =>
                        x.Codigo)
                    .ToList();

            var orden = 1;

            foreach (var item in
                seleccionados)
            {
                var relacion =
                    new PerfilComponenteKpi
                    {
                        PerfilComponenteId =
                            componenteVm.PerfilComponenteId,

                        KpiId =
                            item.KpiId,

                        PesoPct =
                            item.PesoPct
                    };

                SetPropertyIfExists(
                    relacion,
                    "Orden",
                    orden);

                SetPropertyIfExists(
                    relacion,
                    "Activo",
                    true);

                SetPropertyIfExists(
                    relacion,
                    "FechaCreacion",
                    DateTimeOffset.UtcNow);

                _context.PerfilesComponentesKPIs
                    .Add(
                        relacion);

                orden++;
            }
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Distribución guardada",
            $"La distribución de KPI comunes del perfil \"{perfil.Nombre}\" fue guardada correctamente.");

        return RedirectToAction(
            "Index",
            "PerfilesEvaluacion");
    }

    private async Task ValidarConfiguracionAsync(
        PerfilKpiConfigViewModel model,
        CancellationToken cancellationToken)
    {
        var componentesDb =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId ==
                        model.PerfilEvaluacionId &&
                    x.Activo)
                .ToListAsync(
                    cancellationToken);

        var idsDb =
            componentesDb
                .Select(x =>
                    x.PerfilComponenteId)
                .OrderBy(x => x)
                .ToArray();

        var idsPost =
            model.Componentes
                .Select(x =>
                    x.PerfilComponenteId)
                .Distinct()
                .OrderBy(x => x)
                .ToArray();

        if (!idsDb.SequenceEqual(
            idsPost))
        {
            ModelState.AddModelError(
                string.Empty,
                "La estructura de componentes cambió mientras configuraba los KPI. Actualice la pantalla.");

            return;
        }

        var kpiIdsSeleccionados =
            model.Componentes
                .SelectMany(x =>
                    x.Kpis)
                .Where(x =>
                    x.Seleccionado)
                .Select(x =>
                    x.KpiId)
                .ToList();

        if (kpiIdsSeleccionados
            .GroupBy(x => x)
            .Any(g => g.Count() > 1))
        {
            ModelState.AddModelError(
                string.Empty,
                "Un mismo KPI no puede pertenecer a más de un componente común dentro del mismo perfil.");
        }

        var idsUnicos =
            kpiIdsSeleccionados
                .Distinct()
                .ToArray();

        var kpisActivos =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    idsUnicos.Contains(
                        x.KpiId) &&
                    x.Activo)
                .Select(x =>
                    x.KpiId)
                .ToListAsync(
                    cancellationToken);

        var noDisponibles =
            idsUnicos
                .Except(
                    kpisActivos)
                .ToArray();

        if (noDisponibles.Length > 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Uno o más KPI seleccionados ya no están activos. Actualice la pantalla.");
        }

        var kpiComponentes =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    idsUnicos.Contains(
                        x.KpiId))
                .Select(x =>
                    new
                    {
                        x.KpiId,
                        x.ComponenteEvaluacionId
                    })
                .ToListAsync(
                    cancellationToken);

        foreach (var componente in
            model.Componentes)
        {
            var componenteDb =
                componentesDb.FirstOrDefault(x =>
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

        foreach (var componente in
            model.Componentes)
        {
            var seleccionados =
                componente.Kpis
                    .Where(x =>
                        x.Seleccionado)
                    .ToList();

            // En esta pantalla configuramos KPI COMUNES del perfil.
            // No obligamos a que todos los componentes tengan KPI comunes,
            // porque Objetivos Individuales podrá configurarse por sujeto.
            if (seleccionados.Count == 0)
                continue;

            foreach (var kpi in
                seleccionados)
            {
                if (!kpi.PesoPct.HasValue ||
                    kpi.PesoPct.Value <= 0m ||
                    kpi.PesoPct.Value > 100m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"El KPI \"{kpi.Nombre}\" del componente \"{componente.Nombre}\" debe tener una ponderación mayor que 0% y menor o igual que 100%.");
                }
            }

            var total =
                seleccionados.Sum(x =>
                    x.PesoPct ?? 0m);

            if (Math.Abs(
                total - 100m) > 0.0001m)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Si el componente \"{componente.Nombre}\" utiliza KPI comunes, su distribución debe sumar exactamente 100%. Actualmente suma {total:0.####}%.");
            }
        }
    }

    private async Task<PerfilKpiConfigViewModel?>
        ConstruirModeloAsync(
            int perfilId,
            PerfilKpiConfigViewModel? posted,
            CancellationToken cancellationToken)
    {
        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(x =>
                    x.EsquemaEvaluacion)
                .Include(x =>
                    x.NivelOrganizacional)
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId ==
                            perfilId,
                    cancellationToken);

        if (perfil is null)
            return null;

        var componentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Include(x =>
                    x.ComponenteEvaluacion)
                .Where(x =>
                    x.PerfilEvaluacionId ==
                        perfilId &&
                    x.Activo)
                .OrderBy(x =>
                    x.Orden)
                .ThenBy(x =>
                    x.ComponenteEvaluacion.Nombre)
                .ToListAsync(
                    cancellationToken);

        var componenteIds =
            componentes
                .Select(x =>
                    x.PerfilComponenteId)
                .ToArray();

        var existentes =
            await _context.PerfilesComponentesKPIs
                .AsNoTracking()
                .Where(x =>
                    componenteIds.Contains(
                        x.PerfilComponenteId))
                .ToListAsync(
                    cancellationToken);

        var kpiIdsAsignados =
            existentes
                .Select(x =>
                    x.KpiId)
                .Distinct()
                .ToArray();

        var componenteEvaluacionIds =
            componentes
                .Select(x =>
                    x.ComponenteEvaluacionId)
                .Distinct()
                .ToArray();

        var kpis =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.ComponenteEvaluacionId.HasValue &&
                    componenteEvaluacionIds.Contains(
                        x.ComponenteEvaluacionId.Value) &&
                    (x.Activo ||
                     kpiIdsAsignados.Contains(
                        x.KpiId)))
                .OrderBy(x =>
                    x.Codigo)
                .ThenBy(x =>
                    x.Nombre)
                .ToListAsync(
                    cancellationToken);

        var model =
            new PerfilKpiConfigViewModel
            {
                PerfilEvaluacionId =
                    perfil.PerfilEvaluacionId,

                PerfilCodigo =
                    perfil.Codigo,

                PerfilNombre =
                    perfil.Nombre,

                EsquemaNombre =
                    perfil.EsquemaEvaluacion.Nombre,

                TipoSujeto =
                    perfil.TipoSujeto.ToString() ==
                        "Area"
                        ? "Área"
                        : "Empleado",

                NivelNombre =
                    perfil.NivelOrganizacional?.Nombre,

                PerfilRowVersion =
                    Convert.ToBase64String(
                        perfil.RowVersion)
            };

        foreach (var componente in
            componentes)
        {
            var postedComponente =
                posted?.Componentes
                    .FirstOrDefault(x =>
                        x.PerfilComponenteId ==
                            componente.PerfilComponenteId);

            var componenteVm =
                new PerfilComponenteKpiConfigViewModel
                {
                    PerfilComponenteId =
                        componente.PerfilComponenteId,

                    ComponenteEvaluacionId =
                        componente.ComponenteEvaluacionId,

                    Codigo =
                        componente.ComponenteEvaluacion.Codigo,

                    Nombre =
                        componente.ComponenteEvaluacion.Nombre,

                    Orden =
                        componente.Orden,

                    PesoComponentePct =
                        componente.PesoPct
                };

            foreach (var kpi in
                kpis.Where(x =>
                    x.ComponenteEvaluacionId ==
                        componente.ComponenteEvaluacionId))
            {
                var postKpi =
                    postedComponente?.Kpis
                        .FirstOrDefault(x =>
                            x.KpiId ==
                                kpi.KpiId);

                var existente =
                    existentes
                        .FirstOrDefault(x =>
                            x.PerfilComponenteId ==
                                componente.PerfilComponenteId &&
                            x.KpiId ==
                                kpi.KpiId);

                componenteVm.Kpis.Add(
                    new PerfilKpiItemViewModel
                    {
                        KpiId =
                            kpi.KpiId,

                        Codigo =
                            kpi.Codigo,

                        Nombre =
                            kpi.Nombre,

                        Periodicidad =
                            kpi.Periodicidad.ToString(),

                        Seleccionado =
                            postKpi?.Seleccionado ??
                            (existente is not null),

                        PesoPct =
                            postKpi?.PesoPct ??
                            existente?.PesoPct
                    });
            }

            model.Componentes.Add(
                componenteVm);
        }

        return model;
    }

    private static void TrySetEnumProperty(
        object entity,
        string propertyName,
        string value)
    {
        var property =
            entity.GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null)
            return;

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ?? property.PropertyType;

        if (!targetType.IsEnum)
            return;

        if (!Enum.TryParse(
            targetType,
            value,
            ignoreCase: true,
            out var enumValue))
        {
            return;
        }

        property.SetValue(
            entity,
            enumValue);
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
            ?? property.PropertyType;

        if (targetType.IsAssignableFrom(
            value.GetType()))
        {
            property.SetValue(
                entity,
                value);
        }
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
