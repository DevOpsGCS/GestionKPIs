using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.ViewModels.KpiMetodos;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class KpiMetodosController : Controller
{
    private const int PageSize = 10;

    private static readonly string[] TiposPermitidos =
    {
        "Manual",
        "Formula",
        "Encuesta",
        "Checklist"
    };

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public KpiMetodosController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Metodo.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var query = _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x => x.ComponenteEvaluacion)
            .Where(x => x.Activo);

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.Nombre.Contains(q) ||
                (x.ComponenteEvaluacion != null &&
                 x.ComponenteEvaluacion.Nombre.Contains(q)));
        }

        var totalRegistros =
            await query.CountAsync(cancellationToken);

        var totalPaginas =
            totalRegistros == 0
                ? 0
                : (int)Math.Ceiling(
                    totalRegistros / (double)PageSize);

        if (totalPaginas > 0 &&
            page > totalPaginas)
        {
            page = totalPaginas;
        }

        var kpis = await query
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.Nombre)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        var ids = kpis
            .Select(x => x.KpiId)
            .ToArray();

        var metodos = await _context.KPIsMetodos
            .AsNoTracking()
            .Where(x =>
                ids.Contains(x.KpiId) &&
                x.Activo)
            .OrderByDescending(x => x.Version)
            .ToListAsync(cancellationToken);

        var items = kpis
            .Select(kpi =>
            {
                var metodo = metodos
                    .FirstOrDefault(x =>
                        x.KpiId == kpi.KpiId);

                return new KpiMetodoIndexItemViewModel
                {
                    KpiId = kpi.KpiId,
                    Codigo = kpi.Codigo,
                    Nombre = kpi.Nombre,
                    Periodicidad =
                        kpi.Periodicidad.ToString(),
                    Componente =
                        kpi.ComponenteEvaluacion?.Nombre
                        ?? "Sin componente",
                    TieneMetodo =
                        metodo is not null,
                    TipoMetodo =
                        metodo?.TipoMetodo.ToString(),
                    Version =
                        metodo?.Version,
                    VigenciaDesde =
                        metodo?.VigenciaDesde
                };
            })
            .ToList();

        return View(
            new KpiMetodoIndexViewModel
            {
                Items = items,
                Busqueda = q ?? string.Empty,
                PaginaActual = page,
                TamanoPagina = PageSize,
                TotalPaginas = totalPaginas,
                TotalRegistros = totalRegistros
            });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Metodo.Configurar)]
    public async Task<IActionResult> Configure(
        int kpiId,
        CancellationToken cancellationToken = default)
    {
        var model =
            await ConstruirModeloAsync(
                kpiId,
                null,
                cancellationToken);

        return model is null
            ? NotFound()
            : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Metodo.Configurar)]
    public async Task<IActionResult> Configure(
        KpiMetodoConfigViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalizar(model);

        await ValidarAsync(
            model,
            cancellationToken);

        if (!ModelState.IsValid)
        {
            var reconstruido =
                await ConstruirModeloAsync(
                    model.KpiId,
                    model,
                    cancellationToken);

            if (reconstruido is null)
                return NotFound();

            return View(reconstruido);
        }

        var kpi = await _context.KPIs
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.KpiId == model.KpiId,
                cancellationToken);

        if (kpi is null)
            return NotFound();

        if (!kpi.Activo)
        {
            SetUiMessage(
                "error",
                "Configuración no permitida",
                "El KPI está inactivo.");

            return RedirectToAction(nameof(Index));
        }

        var actual = await _context.KPIsMetodos
            .Where(x =>
                x.KpiId == model.KpiId &&
                x.Activo)
            .OrderByDescending(x => x.Version)
            .FirstOrDefaultAsync(cancellationToken);

        if (actual is not null &&
            model.VigenciaDesde <
                actual.VigenciaDesde)
        {
            ModelState.AddModelError(
                nameof(model.VigenciaDesde),
                $"La nueva vigencia no puede ser anterior a {actual.VigenciaDesde:dd/MM/yyyy}.");

            var reconstruido =
                await ConstruirModeloAsync(
                    model.KpiId,
                    model,
                    cancellationToken);

            return View(reconstruido!);
        }

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(
                    cancellationToken);

        try
        {
            KpiMetodo metodo;

            if (actual is not null &&
                model.VigenciaDesde ==
                    actual.VigenciaDesde)
            {
                if (await MetodoTieneUsoAsync(
                    actual.KpiMetodoId,
                    cancellationToken))
                {
                    ModelState.AddModelError(
                        nameof(model.VigenciaDesde),
                        "Esta versión del método ya tiene evaluaciones registradas. Para cambiar su configuración debe indicar una vigencia posterior y crear una nueva versión.");

                    await transaction.RollbackAsync(
                        cancellationToken);

                    var reconstruido =
                        await ConstruirModeloAsync(
                            model.KpiId,
                            model,
                            cancellationToken);

                    return View(reconstruido!);
                }

                metodo = actual;

                await LimpiarDetalleAsync(
                    metodo.KpiMetodoId,
                    cancellationToken);
            }
            else
            {
                var siguienteVersion =
                    await _context.KPIsMetodos
                        .Where(x =>
                            x.KpiId == model.KpiId)
                        .Select(x =>
                            (int?)x.Version)
                        .MaxAsync(cancellationToken)
                    ?? 0;

                if (actual is not null)
                {
                    actual.Activo = false;
                    actual.VigenciaHasta =
                        model.VigenciaDesde
                            .AddDays(-1);

                    SetPropertyIfExists(
                        actual,
                        "FechaModificacion",
                        DateTimeOffset.UtcNow);

                    SetPropertyIfExists(
                        actual,
                        "UsuarioModificacion",
                        _currentUser.AuditUser);
                }

                metodo = new KpiMetodo
                {
                    KpiId =
                        model.KpiId,

                    Version =
                        siguienteVersion + 1,

                    VigenciaDesde =
                        model.VigenciaDesde,

                    VigenciaHasta =
                        null,

                    Activo =
                        true
                };

                SetPropertyIfExists(
                    metodo,
                    "FechaCreacion",
                    DateTimeOffset.UtcNow);

                SetPropertyIfExists(
                    metodo,
                    "UsuarioCreacion",
                    _currentUser.AuditUser);

                _context.KPIsMetodos.Add(
                    metodo);
            }

            metodo.Nombre =
                model.Nombre;

            metodo.Descripcion =
                model.Descripcion;

            metodo.FormulaExpresion =
                model.TipoMetodo == "Formula"
                    ? ConstruirExpresionFormula(model.FormulaTokens)
                    : null;

            // Todas las modalidades entregan una nota porcentual.
            // 100.00 = cumplimiento exacto; se permite sobrecumplimiento.
            metodo.EscalaMinima = 0m;
            metodo.EscalaMaxima = 999.99m;
            metodo.UnidadResultado = "%";
            metodo.Decimales = 2;

            if (!TrySetEnumProperty(
                metodo,
                nameof(KpiMetodo.TipoMetodo),
                model.TipoMetodo))
            {
                ModelState.AddModelError(
                    nameof(model.TipoMetodo),
                    $"El enum utilizado por KpiMetodo no contiene el valor '{model.TipoMetodo}'.");

                await transaction.RollbackAsync(
                    cancellationToken);

                var reconstruido =
                    await ConstruirModeloAsync(
                        model.KpiId,
                        model,
                        cancellationToken);

                return View(reconstruido!);
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            if (model.TipoMetodo == "Formula")
            {
                var variablesCreadas =
                    new Dictionary<string, FormulaVariable>(
                        StringComparer.OrdinalIgnoreCase);

                var orden = 1;

                foreach (var item in model.Variables)
                {
                    var variable =
                        new FormulaVariable
                        {
                            KpiMetodoId =
                                metodo.KpiMetodoId,

                            Codigo =
                                item.Codigo,

                            Nombre =
                                item.Nombre,

                            Descripcion =
                                item.Descripcion,

                            Orden =
                                orden
                        };

                    if (!TrySetEnumProperty(
                        variable,
                        nameof(FormulaVariable.TipoDato),
                        item.TipoDato))
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"El tipo de dato '{item.TipoDato}' no es válido para la variable {item.Codigo}.");

                        await transaction.RollbackAsync(
                            cancellationToken);

                        var reconstruido =
                            await ConstruirModeloAsync(
                                model.KpiId,
                                model,
                                cancellationToken);

                        return View(reconstruido!);
                    }

                    SetPropertyIfExists(
                        variable,
                        "Activo",
                        true);

                    _context.FormulaVariables.Add(
                        variable);

                    variablesCreadas[item.Codigo] =
                        variable;

                    orden++;
                }

                // Guardar primero para obtener los FormulaVariableId.
                await _context.SaveChangesAsync(
                    cancellationToken);

                var ordenToken = 1;

                foreach (var item in model.FormulaTokens)
                {
                    var token =
                        new KpiMetodoFormulaToken
                        {
                            KpiMetodoId =
                                metodo.KpiMetodoId,

                            Orden =
                                ordenToken,

                            TipoToken =
                                item.TipoToken
                        };

                    if (item.TipoToken == "Variable")
                    {
                        token.FormulaVariableId =
                            variablesCreadas[item.VariableCodigo!]
                                .FormulaVariableId;
                    }
                    else if (item.TipoToken == "Operador")
                    {
                        token.Operador =
                            item.Operador;
                    }
                    else if (item.TipoToken == "Constante")
                    {
                        token.ValorConstante =
                            item.ValorConstante;

                        token.TipoConstante =
                            item.TipoConstante;
                    }

                    _context.KPIsMetodosFormulaTokens.Add(
                        token);

                    ordenToken++;
                }
            }

            if (model.TipoMetodo is
                "Encuesta" or "Checklist")
            {
                var ordenPregunta = 1;

                foreach (var item in model.Preguntas)
                {
                    var pregunta =
                        new EncuestaPregunta
                        {
                            KpiMetodoId =
                                metodo.KpiMetodoId,

                            Pregunta =
                                item.Pregunta,

                            PesoPct =
                                item.PesoPct,

                            Orden =
                                ordenPregunta
                        };

                    SetPropertyIfExists(
                        pregunta,
                        "Activo",
                        true);

                    _context.EncuestaPreguntas.Add(
                        pregunta);

                    ordenPregunta++;
                }

                var ordenOpcion = 1;

                foreach (var item in model.Escala)
                {
                    _context.KPIsMetodosEscalaOpciones.Add(
                        new KpiMetodoEscalaOpcion
                        {
                            KpiMetodoId =
                                metodo.KpiMetodoId,

                            Codigo =
                                item.Codigo,

                            Etiqueta =
                                item.Etiqueta,

                            PorcentajeCumplimiento =
                                item.PorcentajeCumplimiento,

                            Orden =
                                ordenOpcion,

                            Activo =
                                true,

                            FechaCreacion =
                                DateTimeOffset.UtcNow,

                            UsuarioCreacion =
                                _currentUser.AuditUser
                        });

                    ordenOpcion++;
                }
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Método guardado",
                $"El método de medición del KPI \"{kpi.Nombre}\" fue guardado correctamente.");

            return RedirectToAction(
                nameof(Index));
        }
        catch
        {
            await transaction.RollbackAsync(
                cancellationToken);

            throw;
        }
    }

    private async Task ValidarAsync(
        KpiMetodoConfigViewModel model,
        CancellationToken cancellationToken)
    {
        if (!TiposPermitidos.Contains(
            model.TipoMetodo,
            StringComparer.Ordinal))
        {
            ModelState.AddModelError(
                nameof(model.TipoMetodo),
                "Seleccione un método de medición válido.");
        }

        var existeKpi =
            await _context.KPIs
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        x.KpiId == model.KpiId &&
                        x.Activo,
                    cancellationToken);

        if (!existeKpi)
        {
            ModelState.AddModelError(
                string.Empty,
                "El KPI no existe o está inactivo.");
        }

        if (model.TipoMetodo == "Formula")
        {
            if (model.Variables.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "El método Fórmula debe tener al menos una variable.");
            }

            foreach (var variable in model.Variables)
            {
                if (string.IsNullOrWhiteSpace(variable.Codigo) ||
                    string.IsNullOrWhiteSpace(variable.Nombre))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Todas las variables deben tener código y nombre.");
                }

                if (variable.TipoDato is not ("Entero" or "Decimal"))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"El tipo de dato de la variable {variable.Codigo} debe ser Entero o Decimal.");
                }
            }

            var codigosDuplicados =
                model.Variables
                    .GroupBy(
                        x => x.Codigo,
                        StringComparer.OrdinalIgnoreCase)
                    .Any(g => g.Count() > 1);

            if (codigosDuplicados)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No pueden existir variables con el mismo código.");
            }

            ValidarFormulaVisual(model);
        }

        if (model.TipoMetodo is
            "Encuesta" or "Checklist")
        {
            if (model.Preguntas.Count == 0)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"El método {model.TipoMetodo} debe tener al menos una pregunta cerrada.");
            }

            foreach (var pregunta in
                model.Preguntas)
            {
                if (string.IsNullOrWhiteSpace(
                    pregunta.Pregunta))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Todas las preguntas deben tener texto.");
                }

                if (pregunta.PesoPct <= 0m ||
                    pregunta.PesoPct > 100m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "El peso de cada pregunta debe ser mayor que 0.00% y menor o igual que 100.00%.");
                }
            }

            var totalPreguntas =
                model.Preguntas.Sum(x =>
                    x.PesoPct);

            if (Math.Abs(
                totalPreguntas - 100m) > 0.005m)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Los pesos de las preguntas deben sumar exactamente 100.00%. Actualmente suman {totalPreguntas:0.00}%.");
            }

            if (model.Escala.Count < 2)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La escala de respuestas debe tener al menos dos opciones.");
            }

            if (!model.Escala.Any(x =>
                Math.Abs(
                    x.PorcentajeCumplimiento -
                    100m) < 0.005m))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "La escala debe contener una opción equivalente exactamente a 100.00% de cumplimiento.");
            }

            foreach (var opcion in
                model.Escala)
            {
                if (string.IsNullOrWhiteSpace(
                    opcion.Codigo) ||
                    string.IsNullOrWhiteSpace(
                    opcion.Etiqueta))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Todas las opciones de respuesta deben tener código y descripción.");
                }

                if (opcion.PorcentajeCumplimiento < 0m ||
                    opcion.PorcentajeCumplimiento > 999.99m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "La equivalencia de una respuesta debe estar entre 0.00% y 999.99%.");
                }
            }

            if (model.Escala
                .GroupBy(x =>
                    x.Codigo,
                    StringComparer.OrdinalIgnoreCase)
                .Any(g => g.Count() > 1))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No pueden existir opciones de respuesta con el mismo código.");
            }
        }
    }

    private async Task<KpiMetodoConfigViewModel?>
        ConstruirModeloAsync(
            int kpiId,
            KpiMetodoConfigViewModel? posted,
            CancellationToken cancellationToken)
    {
        var kpi = await _context.KPIs
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(x =>
                x.ComponenteEvaluacion)
            .FirstOrDefaultAsync(
                x => x.KpiId == kpiId,
                cancellationToken);

        if (kpi is null)
            return null;

        var actual = await _context.KPIsMetodos
            .AsNoTracking()
            .Where(x =>
                x.KpiId == kpiId &&
                x.Activo)
            .OrderByDescending(x =>
                x.Version)
            .FirstOrDefaultAsync(
                cancellationToken);

        var historial = await _context.KPIsMetodos
            .AsNoTracking()
            .Where(x =>
                x.KpiId == kpiId)
            .OrderByDescending(x =>
                x.Version)
            .Select(x =>
                new KpiMetodoVersionViewModel
                {
                    KpiMetodoId =
                        x.KpiMetodoId,
                    Version =
                        x.Version,
                    TipoMetodo =
                        x.TipoMetodo.ToString(),
                    VigenciaDesde =
                        x.VigenciaDesde,
                    VigenciaHasta =
                        x.VigenciaHasta,
                    Activo =
                        x.Activo
                })
            .ToListAsync(
                cancellationToken);

        var model = posted ??
            new KpiMetodoConfigViewModel
            {
                KpiId =
                    kpiId,

                KpiMetodoId =
                    actual?.KpiMetodoId,

                TipoMetodo =
                    actual?.TipoMetodo.ToString()
                    ?? "Manual",

                Nombre =
                    actual?.Nombre
                    ?? $"Medición - {kpi.Nombre}",

                Descripcion =
                    actual?.Descripcion,

                VigenciaDesde =
                    actual?.VigenciaDesde
                    ?? DateOnly.FromDateTime(
                        DateTime.Today),

                FormulaExpresion =
                    actual?.FormulaExpresion
            };

        model.KpiCodigo =
            kpi.Codigo;

        model.KpiNombre =
            kpi.Nombre;

        model.Periodicidad =
            kpi.Periodicidad.ToString();

        model.Componente =
            kpi.ComponenteEvaluacion?.Nombre
            ?? "Sin componente";

        model.Historial =
            historial;

        if (posted is null &&
            actual is not null)
        {
            model.Preguntas =
                await _context.EncuestaPreguntas
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiMetodoId ==
                            actual.KpiMetodoId)
                    .OrderBy(x =>
                        x.Orden)
                    .Select(x =>
                        new KpiMetodoPreguntaViewModel
                        {
                            EncuestaPreguntaId =
                                x.EncuestaPreguntaId,
                            Orden =
                                x.Orden,
                            Pregunta =
                                x.Pregunta,
                            PesoPct =
                                x.PesoPct ?? 0m
                        })
                    .ToListAsync(
                        cancellationToken);

            var variables =
                await _context.FormulaVariables
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiMetodoId ==
                            actual.KpiMetodoId)
                    .OrderBy(x =>
                        x.Orden)
                    .ToListAsync(
                        cancellationToken);

            model.Variables =
                variables
                    .Select(x =>
                        new KpiMetodoVariableViewModel
                        {
                            FormulaVariableId =
                                x.FormulaVariableId,
                            Orden =
                                x.Orden,
                            Codigo =
                                x.Codigo,
                            Nombre =
                                x.Nombre,
                            TipoDato =
                                x.TipoDato.ToString(),
                            Descripcion =
                                x.Descripcion
                        })
                    .ToList();

            model.FormulaTokens =
                await _context.KPIsMetodosFormulaTokens
                    .AsNoTracking()
                    .Include(x => x.FormulaVariable)
                    .Where(x =>
                        x.KpiMetodoId ==
                            actual.KpiMetodoId)
                    .OrderBy(x => x.Orden)
                    .Select(x =>
                        new KpiMetodoFormulaTokenViewModel
                        {
                            KpiMetodoFormulaTokenId =
                                x.KpiMetodoFormulaTokenId,
                            Orden =
                                x.Orden,
                            TipoToken =
                                x.TipoToken,
                            VariableCodigo =
                                x.FormulaVariable != null
                                    ? x.FormulaVariable.Codigo
                                    : null,
                            Operador =
                                x.Operador,
                            ValorConstante =
                                x.ValorConstante,
                            TipoConstante =
                                x.TipoConstante
                                ?? "Numero"
                        })
                    .ToListAsync(
                        cancellationToken);

            model.Escala =
                await _context.KPIsMetodosEscalaOpciones
                    .AsNoTracking()
                    .Where(x =>
                        x.KpiMetodoId ==
                            actual.KpiMetodoId &&
                        x.Activo)
                    .OrderBy(x =>
                        x.Orden)
                    .Select(x =>
                        new KpiMetodoEscalaOpcionViewModel
                        {
                            KpiMetodoEscalaOpcionId =
                                x.KpiMetodoEscalaOpcionId,
                            Orden =
                                x.Orden,
                            Codigo =
                                x.Codigo,
                            Etiqueta =
                                x.Etiqueta,
                            PorcentajeCumplimiento =
                                x.PorcentajeCumplimiento
                        })
                    .ToListAsync(
                        cancellationToken);
        }

        if (model.TipoMetodo ==
                "Encuesta" &&
            model.Escala.Count == 0)
        {
            model.Escala =
                EscalaEncuestaPredeterminada();
        }

        if (model.TipoMetodo ==
                "Checklist" &&
            model.Escala.Count == 0)
        {
            model.Escala =
                EscalaChecklistPredeterminada();
        }

        return model;
    }

    private async Task<bool> MetodoTieneUsoAsync(
        int metodoId,
        CancellationToken cancellationToken)
    {
        var preguntaIds =
            await _context.EncuestaPreguntas
                .AsNoTracking()
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .Select(x =>
                    x.EncuestaPreguntaId)
                .ToListAsync(
                    cancellationToken);

        if (preguntaIds.Count > 0 &&
            await _context.EncuestaRespuestas
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        preguntaIds.Contains(
                            x.EncuestaPreguntaId),
                    cancellationToken))
        {
            return true;
        }

        var variableIds =
            await _context.FormulaVariables
                .AsNoTracking()
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .Select(x =>
                    x.FormulaVariableId)
                .ToListAsync(
                    cancellationToken);

        return variableIds.Count > 0 &&
            await _context.FormulaValores
                .AsNoTracking()
                .AnyAsync(
                    x =>
                        variableIds.Contains(
                            x.FormulaVariableId),
                    cancellationToken);
    }

    private async Task LimpiarDetalleAsync(
        int metodoId,
        CancellationToken cancellationToken)
    {
        var formulaTokens =
            await _context.KPIsMetodosFormulaTokens
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .ToListAsync(
                    cancellationToken);

        var preguntas =
            await _context.EncuestaPreguntas
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .ToListAsync(
                    cancellationToken);

        var variables =
            await _context.FormulaVariables
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .ToListAsync(
                    cancellationToken);

        var opciones =
            await _context.KPIsMetodosEscalaOpciones
                .Where(x =>
                    x.KpiMetodoId == metodoId)
                .ToListAsync(
                    cancellationToken);

        _context.KPIsMetodosFormulaTokens
            .RemoveRange(formulaTokens);

        _context.EncuestaPreguntas
            .RemoveRange(preguntas);

        _context.FormulaVariables
            .RemoveRange(variables);

        _context.KPIsMetodosEscalaOpciones
            .RemoveRange(opciones);
    }

    private static List<KpiMetodoEscalaOpcionViewModel>
        EscalaEncuestaPredeterminada()
    {
        return new()
        {
            new()
            {
                Orden = 1,
                Codigo = "EXCEDE",
                Etiqueta = "Excede las expectativas",
                PorcentajeCumplimiento = 120m
            },
            new()
            {
                Orden = 2,
                Codigo = "CUMPLE",
                Etiqueta = "Cumple con las expectativas",
                PorcentajeCumplimiento = 100m
            },
            new()
            {
                Orden = 3,
                Codigo = "PARCIAL",
                Etiqueta = "Cumple parcialmente",
                PorcentajeCumplimiento = 80m
            },
            new()
            {
                Orden = 4,
                Codigo = "BAJO",
                Etiqueta = "Por debajo de las expectativas",
                PorcentajeCumplimiento = 60m
            },
            new()
            {
                Orden = 5,
                Codigo = "NO_CUMPLE",
                Etiqueta = "No cumple",
                PorcentajeCumplimiento = 0m
            }
        };
    }

    private static List<KpiMetodoEscalaOpcionViewModel>
        EscalaChecklistPredeterminada()
    {
        return new()
        {
            new()
            {
                Orden = 1,
                Codigo = "CUMPLE",
                Etiqueta = "Cumple totalmente",
                PorcentajeCumplimiento = 100m
            },
            new()
            {
                Orden = 2,
                Codigo = "PARCIAL",
                Etiqueta = "Cumple parcialmente",
                PorcentajeCumplimiento = 50m
            },
            new()
            {
                Orden = 3,
                Codigo = "NO_CUMPLE",
                Etiqueta = "No cumple",
                PorcentajeCumplimiento = 0m
            }
        };
    }

    private static void Normalizar(
        KpiMetodoConfigViewModel model)
    {
        model.Nombre =
            (model.Nombre ?? string.Empty)
                .Trim();

        model.Descripcion =
            string.IsNullOrWhiteSpace(
                model.Descripcion)
                ? null
                : model.Descripcion.Trim();

        model.Preguntas =
            (model.Preguntas ?? new())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        x.Pregunta))
                .Select((x, i) =>
                {
                    x.Orden = i + 1;
                    x.Pregunta =
                        x.Pregunta.Trim();
                    return x;
                })
                .ToList();

        model.Variables =
            (model.Variables ?? new())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        x.Codigo) ||
                    !string.IsNullOrWhiteSpace(
                        x.Nombre))
                .Select((x, i) =>
                {
                    x.Orden = i + 1;
                    x.Codigo =
                        (x.Codigo ??
                         string.Empty)
                            .Trim()
                            .ToUpperInvariant();
                    x.Nombre =
                        (x.Nombre ??
                         string.Empty)
                            .Trim();
                    x.TipoDato =
                        string.IsNullOrWhiteSpace(
                            x.TipoDato)
                            ? "Decimal"
                            : x.TipoDato.Trim();
                    x.Descripcion =
                        string.IsNullOrWhiteSpace(
                            x.Descripcion)
                            ? null
                            : x.Descripcion.Trim();
                    return x;
                })
                .ToList();

        model.FormulaTokens =
            (model.FormulaTokens ?? new())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        x.TipoToken))
                .Select((x, i) =>
                {
                    x.Orden = i + 1;
                    x.TipoToken =
                        x.TipoToken.Trim();

                    x.VariableCodigo =
                        string.IsNullOrWhiteSpace(
                            x.VariableCodigo)
                            ? null
                            : x.VariableCodigo
                                .Trim()
                                .ToUpperInvariant();

                    x.Operador =
                        string.IsNullOrWhiteSpace(
                            x.Operador)
                            ? null
                            : x.Operador.Trim();

                    x.TipoConstante =
                        string.IsNullOrWhiteSpace(
                            x.TipoConstante)
                            ? "Numero"
                            : x.TipoConstante.Trim();

                    if (x.ValorConstante.HasValue)
                    {
                        x.ValorConstante =
                            Math.Round(
                                x.ValorConstante.Value,
                                6);
                    }

                    return x;
                })
                .ToList();

        model.Escala =
            (model.Escala ?? new())
                .Where(x =>
                    !string.IsNullOrWhiteSpace(
                        x.Codigo) ||
                    !string.IsNullOrWhiteSpace(
                        x.Etiqueta))
                .Select((x, i) =>
                {
                    x.Orden = i + 1;
                    x.Codigo =
                        (x.Codigo ??
                         string.Empty)
                            .Trim()
                            .ToUpperInvariant();
                    x.Etiqueta =
                        (x.Etiqueta ??
                         string.Empty)
                            .Trim();
                    x.PorcentajeCumplimiento =
                        Math.Round(
                            x.PorcentajeCumplimiento,
                            2);
                    return x;
                })
                .ToList();
    }


    private void ValidarFormulaVisual(
        KpiMetodoConfigViewModel model)
    {
        var codigosVariables =
            model.Variables
                .Select(x => x.Codigo)
                .ToHashSet(
                    StringComparer.OrdinalIgnoreCase);

        foreach (var variable in model.Variables)
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(
                variable.Codigo,
                "^[A-Z][A-Z0-9_]*$"))
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"El código '{variable.Codigo}' no es válido. Use letras mayúsculas, números y guion bajo; debe iniciar con una letra.");
            }
        }

        if (model.FormulaTokens.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Debe construir la fórmula utilizando variables, operadores y/o constantes.");

            return;
        }

        var esperaOperando = true;
        var parentesisAbiertos = 0;
        var estructuraValida = true;

        foreach (var token in model.FormulaTokens)
        {
            if (token.TipoToken == "Variable")
            {
                if (string.IsNullOrWhiteSpace(
                    token.VariableCodigo) ||
                    !codigosVariables.Contains(
                        token.VariableCodigo))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        $"La variable '{token.VariableCodigo ?? "(sin seleccionar)"}' utilizada en la fórmula no existe.");

                    estructuraValida = false;
                    continue;
                }

                if (!esperaOperando)
                {
                    estructuraValida = false;
                    break;
                }

                esperaOperando = false;
                continue;
            }

            if (token.TipoToken == "Constante")
            {
                if (!token.ValorConstante.HasValue)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Todas las constantes de la fórmula deben tener un valor.");

                    estructuraValida = false;
                    continue;
                }

                if (token.ValorConstante.Value < 0m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Las constantes no pueden ser negativas. Para restar utilice el operador '-'.");

                    estructuraValida = false;
                }

                if (token.TipoConstante is not ("Numero" or "Porcentaje"))
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "El tipo de una constante debe ser Número o Porcentaje.");

                    estructuraValida = false;
                }

                if (token.TipoConstante == "Porcentaje" &&
                    token.ValorConstante.Value > 999.99m)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Una constante porcentual debe estar entre 0.00% y 999.99%.");

                    estructuraValida = false;
                }

                if (!esperaOperando)
                {
                    estructuraValida = false;
                    break;
                }

                esperaOperando = false;
                continue;
            }

            if (token.TipoToken == "Operador")
            {
                if (token.Operador == "(")
                {
                    if (!esperaOperando)
                    {
                        estructuraValida = false;
                        break;
                    }

                    parentesisAbiertos++;
                    esperaOperando = true;
                    continue;
                }

                if (token.Operador == ")")
                {
                    if (esperaOperando ||
                        parentesisAbiertos <= 0)
                    {
                        estructuraValida = false;
                        break;
                    }

                    parentesisAbiertos--;
                    esperaOperando = false;
                    continue;
                }

                if (token.Operador is
                    "+" or "-" or "*" or "/")
                {
                    if (esperaOperando)
                    {
                        estructuraValida = false;
                        break;
                    }

                    esperaOperando = true;
                    continue;
                }

                ModelState.AddModelError(
                    string.Empty,
                    $"El operador '{token.Operador}' no es válido.");

                estructuraValida = false;
                continue;
            }

            ModelState.AddModelError(
                string.Empty,
                $"El tipo de elemento '{token.TipoToken}' no es válido.");

            estructuraValida = false;
        }

        if (parentesisAbiertos != 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Los paréntesis de la fórmula no están balanceados.");

            estructuraValida = false;
        }

        if (esperaOperando)
        {
            estructuraValida = false;
        }

        if (!estructuraValida)
        {
            ModelState.AddModelError(
                string.Empty,
                "La secuencia de la fórmula no es válida. Revise variables, constantes, operadores y paréntesis.");
        }
    }

    private static string ConstruirExpresionFormula(
        IReadOnlyList<KpiMetodoFormulaTokenViewModel> tokens)
    {
        var partes = new List<string>();

        foreach (var token in tokens
            .OrderBy(x => x.Orden))
        {
            if (token.TipoToken == "Variable")
            {
                partes.Add(
                    token.VariableCodigo
                    ?? string.Empty);

                continue;
            }

            if (token.TipoToken == "Operador")
            {
                partes.Add(
                    token.Operador
                    ?? string.Empty);

                continue;
            }

            if (token.TipoToken == "Constante" &&
                token.ValorConstante.HasValue)
            {
                var valor =
                    token.ValorConstante.Value
                        .ToString(
                            "0.######",
                            System.Globalization.CultureInfo.InvariantCulture);

                if (token.TipoConstante ==
                    "Porcentaje")
                {
                    partes.Add(
                        $"({valor} / 100)");
                }
                else
                {
                    partes.Add(valor);
                }
            }
        }

        return string.Join(
            " ",
            partes);
    }

    private static bool TrySetEnumProperty(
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
            return false;

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ?? property.PropertyType;

        if (!targetType.IsEnum)
            return false;

        if (!Enum.TryParse(
            targetType,
            value,
            ignoreCase: true,
            out var enumValue))
        {
            return false;
        }

        property.SetValue(
            entity,
            enumValue);

        return true;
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
