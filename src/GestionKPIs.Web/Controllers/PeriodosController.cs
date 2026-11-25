using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.ViewModels.Periodos;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class PeriodosController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;

    public PeriodosController(
        ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Periodo.Listar)]
    public async Task<IActionResult> Index(
        int? anio,
        string periodicidad = "todas",
        string estado = "todos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        periodicidad =
            string.IsNullOrWhiteSpace(periodicidad)
                ? "todas"
                : periodicidad.Trim().ToLowerInvariant();

        estado =
            string.IsNullOrWhiteSpace(estado)
                ? "todos"
                : estado.Trim().ToLowerInvariant();

        var query =
            _context.Periodos
                .AsNoTracking()
                .AsQueryable();

        if (anio.HasValue)
        {
            query = query.Where(x =>
                x.Anio == anio.Value);
        }

        if (TryParsePeriodicidad(
            periodicidad,
            out var periodicidadEnum))
        {
            query = query.Where(x =>
                x.Periodicidad == periodicidadEnum);
        }

        if (estado == "abierto")
        {
            query = query.Where(x =>
                x.Estado == EstadoPeriodo.Abierto);
        }
        else if (estado == "cerrado")
        {
            query = query.Where(x =>
                x.Estado == EstadoPeriodo.Cerrado);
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
                .OrderByDescending(x => x.Anio)
                .ThenBy(x => x.Periodicidad)
                .ThenBy(x => x.NumeroPeriodo)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .Select(x =>
                    new PeriodoIndexItemViewModel
                    {
                        PeriodoId =
                            x.PeriodoId,

                        Nombre =
                            x.Nombre,

                        EsquemaEvaluacionId =
                            x.EsquemaEvaluacionId,

                        EsquemaCodigo =
                            x.EsquemaEvaluacion.Codigo,

                        EsquemaNombre =
                            x.EsquemaEvaluacion.Nombre,

                        Periodicidad =
                            x.Periodicidad.ToString(),

                        Anio =
                            x.Anio,

                        NumeroPeriodo =
                            x.NumeroPeriodo,

                        FechaInicio =
                            x.FechaInicio,

                        FechaFin =
                            x.FechaFin,

                        Estado =
                            x.Estado.ToString(),

                        PermiteAutoevaluacion =
                            x.PermiteAutoevaluacion,

                        TotalEvaluaciones =
                            _context.EvaluacionesKPIs
                                .Count(e =>
                                    e.PeriodoId ==
                                    x.PeriodoId)
                    })
                .ToListAsync(
                    cancellationToken);

        return View(
            new PeriodoIndexViewModel
            {
                Items =
                    items,

                Anio =
                    anio,

                Periodicidad =
                    periodicidad,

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

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Periodo.Administrar)]
    public async Task<IActionResult> Generar(
        CancellationToken cancellationToken = default)
    {
        var model =
            new PeriodoGenerarViewModel
            {
                Anio =
                    DateTime.Today.Year + 1,

                Periodicidad =
                    "Todas"
            };

        await CargarEsquemasAsync(
            model,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Periodo.Administrar)]
    public async Task<IActionResult> Generar(
        PeriodoGenerarViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!EsPeriodicidadGenerable(
            model.Periodicidad))
        {
            ModelState.AddModelError(
                nameof(model.Periodicidad),
                "Seleccione una periodicidad válida.");
        }

        var esquema =
            model.EsquemaEvaluacionId.HasValue
                ? await _context.EsquemasEvaluacion
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.EsquemaEvaluacionId ==
                                model.EsquemaEvaluacionId.Value &&
                            x.Activo,
                        cancellationToken)
                : null;

        if (esquema is null)
        {
            ModelState.AddModelError(
                nameof(model.EsquemaEvaluacionId),
                "Seleccione un esquema de evaluación activo.");
        }

        if (!ModelState.IsValid)
        {
            await CargarEsquemasAsync(
                model,
                cancellationToken);

            return View(model);
        }

        var anio =
            model.Anio!.Value;

        var inicioAnio =
            new DateOnly(anio, 1, 1);

        var finAnio =
            new DateOnly(anio, 12, 31);

        var esquemaFin =
            esquema!.VigenciaHasta ??
            DateOnly.MaxValue;

        if (inicioAnio < esquema.VigenciaDesde ||
            finAnio > esquemaFin)
        {
            ModelState.AddModelError(
                nameof(model.Anio),
                $"El año {anio} no está completamente contenido en la vigencia del esquema seleccionado " +
                $"({esquema.VigenciaDesde:dd/MM/yyyy} - " +
                $"{(esquema.VigenciaHasta.HasValue ? esquema.VigenciaHasta.Value.ToString("dd/MM/yyyy") : "sin fecha fin")}).");

            await CargarEsquemasAsync(
                model,
                cancellationToken);

            return View(model);
        }

        var tipos =
            ObtenerPeriodicidades(
                model.Periodicidad);

        var existentes =
            await _context.Periodos
                .AsNoTracking()
                .Where(x =>
                    x.Anio == anio &&
                    tipos.Contains(
                        x.Periodicidad))
                .Select(x => new
                {
                    x.Periodicidad,
                    x.NumeroPeriodo
                })
                .ToListAsync(
                    cancellationToken);

        var existentesSet =
            existentes
                .Select(x =>
                    $"{x.Periodicidad}|{x.NumeroPeriodo}")
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        var nuevos =
            new List<Periodo>();

        foreach (var periodicidad in tipos)
        {
            foreach (var item in
                ConstruirPeriodos(
                    anio,
                    periodicidad))
            {
                var clave =
                    $"{item.Periodicidad}|{item.NumeroPeriodo}";

                if (existentesSet.Contains(
                    clave))
                {
                    continue;
                }

                nuevos.Add(
                    new Periodo
                    {
                        EsquemaEvaluacionId =
                            esquema.EsquemaEvaluacionId,

                        Periodicidad =
                            item.Periodicidad,

                        Anio =
                            item.Anio,

                        NumeroPeriodo =
                            item.NumeroPeriodo,

                        Nombre =
                            item.Nombre,

                        FechaInicio =
                            item.FechaInicio,

                        FechaFin =
                            item.FechaFin,

                        Estado =
                            EstadoPeriodo.Abierto,

                        PermiteAutoevaluacion =
                            model.PermiteAutoevaluacion
                    });
            }
        }

        if (nuevos.Count == 0)
        {
            SetUiMessage(
                "warning",
                "Sin períodos nuevos",
                $"Los períodos seleccionados para {anio} ya existen.");

            return RedirectToAction(
                nameof(Index),
                new
                {
                    anio
                });
        }

        _context.Periodos.AddRange(
            nuevos);

        await _context.SaveChangesAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Períodos generados",
            $"Se generaron {nuevos.Count} período(s) para {anio} vinculados al esquema {esquema.Codigo}.");

        return RedirectToAction(
            nameof(Index),
            new
            {
                anio
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Periodo.Administrar)]
    public async Task<IActionResult> CambiarEstado(
        int id,
        int? anio,
        string periodicidad = "todas",
        string estado = "todos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var periodo =
            await _context.Periodos
                .FirstOrDefaultAsync(
                    x =>
                        x.PeriodoId == id,
                    cancellationToken);

        if (periodo is null)
        {
            return NotFound();
        }

        if (periodo.Estado ==
            EstadoPeriodo.Abierto)
        {
            periodo.Estado =
                EstadoPeriodo.Cerrado;

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Período cerrado",
                $"El período \"{periodo.Nombre}\" fue cerrado correctamente.");
        }
        else
        {
            periodo.Estado =
                EstadoPeriodo.Abierto;

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Período reabierto",
                $"El período \"{periodo.Nombre}\" fue reabierto correctamente.");
        }

        return RedirectToAction(
            nameof(Index),
            new
            {
                anio,
                periodicidad,
                estado,
                page
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Periodo.Administrar)]
    public async Task<IActionResult> CambiarAutoevaluacion(
        int id,
        int? anio,
        string periodicidad = "todas",
        string estado = "todos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        var periodo = await _context.Periodos
            .FirstOrDefaultAsync(x => x.PeriodoId == id, cancellationToken);

        if (periodo is null)
            return NotFound();

        periodo.PermiteAutoevaluacion = !periodo.PermiteAutoevaluacion;

        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage(
            "success",
            "Regla de autoevaluación actualizada",
            periodo.PermiteAutoevaluacion
                ? $"El período '{periodo.Nombre}' ahora permite que el evaluador opere su propio registro."
                : $"El período '{periodo.Nombre}' ya no permite que el evaluador opere su propio registro.");

        return RedirectToAction(nameof(Index), new
        {
            anio,
            periodicidad,
            estado,
            page
        });
    }


    private async Task CargarEsquemasAsync(
        PeriodoGenerarViewModel model,
        CancellationToken cancellationToken)
    {
        model.Esquemas =
            await _context.EsquemasEvaluacion
                .AsNoTracking()
                .Where(x => x.Activo)
                .OrderByDescending(x => x.VigenciaDesde)
                .ThenBy(x => x.Codigo)
                .Select(x =>
                    new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                    {
                        Value =
                            x.EsquemaEvaluacionId.ToString(),

                        Text =
                            x.Codigo + " - " +
                            x.Nombre + " (" +
                            x.VigenciaDesde.ToString("dd/MM/yyyy") +
                            " - " +
                            (x.VigenciaHasta.HasValue
                                ? x.VigenciaHasta.Value.ToString("dd/MM/yyyy")
                                : "sin fecha fin") +
                            ")"
                    })
                .ToListAsync(cancellationToken);
    }

    private static bool TryParsePeriodicidad(
        string value,
        out PeriodicidadKpi periodicidad)
    {
        periodicidad =
            default;

        return value switch
        {
            "mensual" =>
                Asignar(
                    PeriodicidadKpi.Mensual,
                    out periodicidad),

            "trimestral" =>
                Asignar(
                    PeriodicidadKpi.Trimestral,
                    out periodicidad),

            "semestral" =>
                Asignar(
                    PeriodicidadKpi.Semestral,
                    out periodicidad),

            "anual" =>
                Asignar(
                    PeriodicidadKpi.Anual,
                    out periodicidad),

            _ =>
                false
        };
    }

    private static bool Asignar(
        PeriodicidadKpi value,
        out PeriodicidadKpi result)
    {
        result =
            value;

        return true;
    }

    private static bool EsPeriodicidadGenerable(
        string? value)
    {
        return value is
            "Todas" or
            "Mensual" or
            "Trimestral" or
            "Semestral" or
            "Anual";
    }

    private static IReadOnlyList<PeriodicidadKpi>
        ObtenerPeriodicidades(
            string value)
    {
        return value switch
        {
            "Mensual" =>
                new[]
                {
                    PeriodicidadKpi.Mensual
                },

            "Trimestral" =>
                new[]
                {
                    PeriodicidadKpi.Trimestral
                },

            "Semestral" =>
                new[]
                {
                    PeriodicidadKpi.Semestral
                },

            "Anual" =>
                new[]
                {
                    PeriodicidadKpi.Anual
                },

            _ =>
                new[]
                {
                    PeriodicidadKpi.Mensual,
                    PeriodicidadKpi.Trimestral,
                    PeriodicidadKpi.Semestral,
                    PeriodicidadKpi.Anual
                }
        };
    }

    private static IReadOnlyList<PeriodoDefinicion>
        ConstruirPeriodos(
            int anio,
            PeriodicidadKpi periodicidad)
    {
        return periodicidad switch
        {
            PeriodicidadKpi.Mensual =>
                ConstruirMensuales(anio),

            PeriodicidadKpi.Trimestral =>
                ConstruirTrimestrales(anio),

            PeriodicidadKpi.Semestral =>
                ConstruirSemestrales(anio),

            PeriodicidadKpi.Anual =>
                new[]
                {
                    new PeriodoDefinicion(
                        PeriodicidadKpi.Anual,
                        anio,
                        1,
                        $"Año {anio}",
                        new DateOnly(
                            anio,
                            1,
                            1),
                        new DateOnly(
                            anio,
                            12,
                            31))
                },

            _ =>
                Array.Empty<PeriodoDefinicion>()
        };
    }

    private static IReadOnlyList<PeriodoDefinicion>
        ConstruirMensuales(
            int anio)
    {
        var resultado =
            new List<PeriodoDefinicion>();

        for (var mes = 1;
            mes <= 12;
            mes++)
        {
            var inicio =
                new DateOnly(
                    anio,
                    mes,
                    1);

            var fin =
                inicio
                    .AddMonths(1)
                    .AddDays(-1);

            resultado.Add(
                new PeriodoDefinicion(
                    PeriodicidadKpi.Mensual,
                    anio,
                    mes,
                    $"{NombreMes(mes)} {anio}",
                    inicio,
                    fin));
        }

        return resultado;
    }

    private static IReadOnlyList<PeriodoDefinicion>
        ConstruirTrimestrales(
            int anio)
    {
        var resultado =
            new List<PeriodoDefinicion>();

        for (var trimestre = 1;
            trimestre <= 4;
            trimestre++)
        {
            var mesInicio =
                ((trimestre - 1) * 3) + 1;

            var inicio =
                new DateOnly(
                    anio,
                    mesInicio,
                    1);

            var fin =
                inicio
                    .AddMonths(3)
                    .AddDays(-1);

            resultado.Add(
                new PeriodoDefinicion(
                    PeriodicidadKpi.Trimestral,
                    anio,
                    trimestre,
                    $"Trimestre {trimestre} - {anio}",
                    inicio,
                    fin));
        }

        return resultado;
    }

    private static IReadOnlyList<PeriodoDefinicion>
        ConstruirSemestrales(
            int anio)
    {
        return new[]
        {
            new PeriodoDefinicion(
                PeriodicidadKpi.Semestral,
                anio,
                1,
                $"Semestre 1 - {anio}",
                new DateOnly(
                    anio,
                    1,
                    1),
                new DateOnly(
                    anio,
                    6,
                    30)),

            new PeriodoDefinicion(
                PeriodicidadKpi.Semestral,
                anio,
                2,
                $"Semestre 2 - {anio}",
                new DateOnly(
                    anio,
                    7,
                    1),
                new DateOnly(
                    anio,
                    12,
                    31))
        };
    }

    private static string NombreMes(
        int mes)
    {
        return mes switch
        {
            1 => "Enero",
            2 => "Febrero",
            3 => "Marzo",
            4 => "Abril",
            5 => "Mayo",
            6 => "Junio",
            7 => "Julio",
            8 => "Agosto",
            9 => "Septiembre",
            10 => "Octubre",
            11 => "Noviembre",
            12 => "Diciembre",
            _ => mes.ToString()
        };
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

    private sealed record PeriodoDefinicion(
        PeriodicidadKpi Periodicidad,
        int Anio,
        int NumeroPeriodo,
        string Nombre,
        DateOnly FechaInicio,
        DateOnly FechaFin);
}
