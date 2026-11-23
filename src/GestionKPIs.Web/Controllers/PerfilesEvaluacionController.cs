using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.ViewModels.PerfilesEvaluacion;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class PerfilesEvaluacionController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public PerfilesEvaluacionController(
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
    [PermissionAuthorize(PermissionCodes.Perfil.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        int? esquemaEvaluacionId,
        string? tipoSujeto,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);

        var estadoNormalizado =
            NormalizarEstado(estado);

        var tipoNormalizado =
            NormalizarTipoFiltro(tipoSujeto);

        var query =
            _context.PerfilesEvaluacion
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
                x.EsquemaEvaluacion.Nombre.Contains(q) ||
                (x.NivelOrganizacional != null &&
                 x.NivelOrganizacional.Nombre.Contains(q)));
        }

        if (esquemaEvaluacionId.HasValue &&
            esquemaEvaluacionId.Value > 0)
        {
            query = query.Where(x =>
                x.EsquemaEvaluacionId ==
                    esquemaEvaluacionId.Value);
        }

        if (tipoNormalizado == "Area")
        {
            query = query.Where(x =>
                x.TipoSujeto ==
                    TipoSujetoMedicion.Area);
        }
        else if (tipoNormalizado == "Empleado")
        {
            query = query.Where(x =>
                x.TipoSujeto ==
                    TipoSujetoMedicion.Empleado);
        }

        query = AplicarFiltroEstado(
            query,
            estadoNormalizado);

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

        var items = await query
            .OrderBy(x =>
                x.EsquemaEvaluacion.Nombre)
            .ThenBy(x => x.Codigo)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(x =>
                new PerfilEvaluacionListItemViewModel
                {
                    PerfilEvaluacionId =
                        x.PerfilEvaluacionId,

                    Codigo =
                        x.Codigo,

                    Nombre =
                        x.Nombre,

                    EsquemaEvaluacionId =
                        x.EsquemaEvaluacionId,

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

                    PonderacionTotal =
                        _context.PerfilesComponentes
                            .Where(pc =>
                                pc.PerfilEvaluacionId ==
                                    x.PerfilEvaluacionId &&
                                pc.Activo)
                            .Select(pc =>
                                (decimal?)pc.PesoPct)
                            .Sum() ?? 0m,

                    Activo =
                        x.Activo,

                    RowVersion =
                        Convert.ToBase64String(
                            x.RowVersion)
                })
            .ToListAsync(
                cancellationToken);

        var esquemas =
            await _context.EsquemasEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .OrderByDescending(x =>
                    x.VigenciaDesde)
                .ThenBy(x => x.Nombre)
                .Select(x =>
                    new PerfilCatalogoOptionViewModel
                    {
                        Id =
                            x.EsquemaEvaluacionId,
                        Nombre =
                            x.Nombre,
                        Activo =
                            x.Activo
                    })
                .ToListAsync(
                    cancellationToken);

        return View(
            new PerfilEvaluacionIndexViewModel
            {
                Items = items,
                Esquemas = esquemas,
                Busqueda =
                    q ?? string.Empty,
                EsquemaEvaluacionId =
                    esquemaEvaluacionId,
                TipoSujeto =
                    tipoNormalizado,
                Estado =
                    estadoNormalizado,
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
    [PermissionAuthorize(PermissionCodes.Perfil.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId == id)
                .Select(x =>
                    new PerfilEvaluacionDetailsViewModel
                    {
                        PerfilEvaluacionId =
                            x.PerfilEvaluacionId,

                        Codigo =
                            x.Codigo,

                        Nombre =
                            x.Nombre,

                        Descripcion =
                            x.Descripcion,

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

                        Activo =
                            x.Activo,

                        FechaCreacion =
                            x.FechaCreacion,

                        UsuarioCreacion =
                            x.UsuarioCreacion
                    })
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        var componentes =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId == id &&
                    x.Activo)
                .Join(
                    _context.ComponentesEvaluacion
                        .IgnoreQueryFilters()
                        .AsNoTracking(),
                    pc =>
                        pc.ComponenteEvaluacionId,
                    c =>
                        c.ComponenteEvaluacionId,
                    (pc, c) =>
                        new PerfilComponenteDetailsViewModel
                        {
                            Codigo =
                                c.Codigo,
                            Nombre =
                                c.Nombre,
                            Orden =
                                c.Orden,
                            PesoPct =
                                pc.PesoPct
                        })
                .OrderBy(x =>
                    x.Orden)
                .ThenBy(x =>
                    x.Codigo)
                .ToListAsync(
                    cancellationToken);

        perfil.Componentes =
            componentes;

        perfil.PonderacionTotal =
            componentes.Sum(x =>
                x.PesoPct);

        return View(perfil);
    }

    // =========================================================
    // CREATE
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perfil.Configurar)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var model =
            new PerfilEvaluacionFormViewModel
            {
                TipoSujeto =
                    "Empleado"
            };

        await CargarCatalogosAsync(
            model,
            null,
            null,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perfil.Configurar)]
    public async Task<IActionResult> Create(
        PerfilEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);

        var tipo =
            await ValidarFormularioAsync(
                model,
                null,
                cancellationToken);

        if (!ModelState.IsValid ||
            tipo is null)
        {
            await CargarCatalogosAsync(
                model,
                model.EsquemaEvaluacionId,
                model.NivelOrganizacionalId,
                cancellationToken);

            return View(model);
        }

        await using var transaction =
            await _context.Database
                .BeginTransactionAsync(
                    cancellationToken);

        var perfil =
            new PerfilEvaluacion
            {
                EsquemaEvaluacionId =
                    model.EsquemaEvaluacionId!.Value,

                Codigo =
                    model.Codigo,

                Nombre =
                    model.Nombre,

                Descripcion =
                    model.Descripcion,

                TipoSujeto =
                    tipo.Value,

                NivelOrganizacionalId =
                    tipo.Value ==
                        TipoSujetoMedicion.Empleado
                        ? model.NivelOrganizacionalId
                        : null,

                Activo = true,

                FechaCreacion =
                    DateTimeOffset.UtcNow,

                UsuarioCreacion =
                    _currentUser.AuditUser
            };

        _context.PerfilesEvaluacion.Add(
            perfil);

        await _context.SaveChangesAsync(
            cancellationToken);

        foreach (var item in
            model.Componentes
                .Where(x =>
                    (x.PesoPct ?? 0m) > 0m))
        {
            _context.PerfilesComponentes.Add(
                new PerfilComponente
                {
                    PerfilEvaluacionId =
                        perfil.PerfilEvaluacionId,

                    ComponenteEvaluacionId =
                        item.ComponenteEvaluacionId,

                    PesoPct =
                        item.PesoPct!.Value,

                    ModoPonderacionKpi =
                        ModoPonderacionKpi.Igual,

                    Orden =
                        item.Orden,

                    Activo = true,

                    FechaCreacion =
                        DateTimeOffset.UtcNow,

                    UsuarioCreacion =
                        _currentUser.AuditUser
                });
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Perfil creado",
            $"El perfil de evaluación \"{perfil.Nombre}\" fue creado correctamente con una ponderación total de 100%."
        );

        return RedirectToAction(
            nameof(Index));
    }

    // =========================================================
    // EDIT
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perfil.Configurar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId == id,
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        if (!perfil.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El perfil de evaluación \"{perfil.Nombre}\" está inactivo y no puede editarse."
            );

            return RedirectToAction(
                nameof(Index),
                new
                {
                    estado =
                        "inactivos"
                });
        }

        var componentesActuales =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId == id)
                .ToDictionaryAsync(
                    x =>
                        x.ComponenteEvaluacionId,
                    cancellationToken);

        var model =
            new PerfilEvaluacionFormViewModel
            {
                PerfilEvaluacionId =
                    perfil.PerfilEvaluacionId,

                EsquemaEvaluacionId =
                    perfil.EsquemaEvaluacionId,

                Codigo =
                    perfil.Codigo,

                Nombre =
                    perfil.Nombre,

                Descripcion =
                    perfil.Descripcion,

                TipoSujeto =
                    "Empleado",

                NivelOrganizacionalId =
                    perfil.NivelOrganizacionalId,

                RowVersion =
                    Convert.ToBase64String(
                        perfil.RowVersion)
            };

        await CargarCatalogosAsync(
            model,
            perfil.EsquemaEvaluacionId,
            perfil.NivelOrganizacionalId,
            cancellationToken,
            componentesActuales);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perfil.Configurar)]
    public async Task<IActionResult> Edit(
        int id,
        PerfilEvaluacionFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id !=
            model.PerfilEvaluacionId)
        {
            return BadRequest();
        }

        Normalize(model);

        if (string.IsNullOrWhiteSpace(
            model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        var tipo =
            await ValidarFormularioAsync(
                model,
                model.PerfilEvaluacionId,
                cancellationToken);

        if (!ModelState.IsValid ||
            tipo is null)
        {
            await CargarCatalogosAsync(
                model,
                model.EsquemaEvaluacionId,
                model.NivelOrganizacionalId,
                cancellationToken);

            return View(model);
        }

        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId == id,
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        if (!perfil.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El perfil de evaluación \"{perfil.Nombre}\" está inactivo y no puede editarse."
            );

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
            _context.Entry(perfil)
                .Property(x =>
                    x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        model.RowVersion!);

            perfil.EsquemaEvaluacionId =
                model.EsquemaEvaluacionId!.Value;

            perfil.Codigo =
                model.Codigo;

            perfil.Nombre =
                model.Nombre;

            perfil.Descripcion =
                model.Descripcion;

            perfil.TipoSujeto =
                tipo.Value;

            perfil.NivelOrganizacionalId =
                tipo.Value ==
                    TipoSujetoMedicion.Empleado
                    ? model.NivelOrganizacionalId
                    : null;

            var existentes =
                await _context.PerfilesComponentes
                    .Where(x =>
                        x.PerfilEvaluacionId == id)
                    .ToDictionaryAsync(
                        x =>
                            x.ComponenteEvaluacionId,
                        cancellationToken);

            foreach (var item in
                model.Componentes)
            {
                var peso =
                    item.PesoPct ?? 0m;

                if (existentes.TryGetValue(
                    item.ComponenteEvaluacionId,
                    out var existente))
                {
                    if (peso > 0m)
                    {
                        existente.PesoPct =
                            peso;

                        existente.Orden =
                            item.Orden;

                        existente.Activo =
                            true;
                    }
                    else
                    {
                        existente.Activo =
                            false;
                    }
                }
                else if (peso > 0m)
                {
                    _context.PerfilesComponentes.Add(
                        new PerfilComponente
                        {
                            PerfilEvaluacionId =
                                perfil.PerfilEvaluacionId,

                            ComponenteEvaluacionId =
                                item.ComponenteEvaluacionId,

                            PesoPct =
                                peso,

                            ModoPonderacionKpi =
                                ModoPonderacionKpi.Igual,

                            Orden =
                                item.Orden,

                            Activo =
                                true,

                            FechaCreacion =
                                DateTimeOffset.UtcNow,

                            UsuarioCreacion =
                                _currentUser.AuditUser
                        });
                }
            }

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                "Perfil actualizado",
                $"El perfil de evaluación \"{perfil.Nombre}\" fue actualizado correctamente."
            );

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
                await _context.PerfilesEvaluacion
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        x =>
                            x.PerfilEvaluacionId == id,
                        cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion =
                Convert.ToBase64String(
                    actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El perfil de evaluación fue modificado por otro usuario. Revise la información y vuelva a guardar.");
        }

        await CargarCatalogosAsync(
            model,
            model.EsquemaEvaluacionId,
            model.NivelOrganizacionalId,
            cancellationToken);

        return View(model);
    }

    // =========================================================
    // INACTIVAR / RESTAURAR
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perfil.Configurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int? returnEsquemaEvaluacionId,
        string? returnTipoSujeto,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var perfil =
            await _context.PerfilesEvaluacion
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId == id,
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(
            rowVersion))
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "No fue posible validar la versión del registro."
            );

            return RedirectToIndex(
                returnEstado,
                returnQ,
                returnEsquemaEvaluacionId,
                returnTipoSujeto,
                returnPage);
        }

        if (!perfil.Activo)
        {
            var esquemaActivo =
                await _context.EsquemasEvaluacion
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.EsquemaEvaluacionId ==
                                perfil.EsquemaEvaluacionId &&
                            x.Activo,
                        cancellationToken);

            if (!esquemaActivo)
            {
                SetUiMessage(
                    "error",
                    "Restauración no permitida",
                    "No se puede restaurar el perfil porque su esquema de evaluación está inactivo."
                );

                return RedirectToIndex(
                    returnEstado,
                    returnQ,
                    returnEsquemaEvaluacionId,
                    returnTipoSujeto,
                    returnPage);
            }

            if (perfil.TipoSujeto ==
                    TipoSujetoMedicion.Empleado &&
                perfil.NivelOrganizacionalId.HasValue)
            {
                var nivelActivo =
                    await _context.NivelesOrganizacionales
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.NivelOrganizacionalId ==
                                    perfil.NivelOrganizacionalId.Value &&
                                x.Activo,
                            cancellationToken);

                if (!nivelActivo)
                {
                    SetUiMessage(
                        "error",
                        "Restauración no permitida",
                        "No se puede restaurar el perfil porque su nivel organizacional está inactivo."
                    );

                    return RedirectToIndex(
                        returnEstado,
                        returnQ,
                        returnEsquemaEvaluacionId,
                        returnTipoSujeto,
                        returnPage);
                }
            }
        }

        try
        {
            _context.Entry(perfil)
                .Property(x =>
                    x.RowVersion)
                .OriginalValue =
                    Convert.FromBase64String(
                        rowVersion);

            perfil.Activo =
                !perfil.Activo;

            await _context.SaveChangesAsync(
                cancellationToken);

            SetUiMessage(
                "success",
                perfil.Activo
                    ? "Perfil restaurado"
                    : "Perfil inactivado",
                $"El perfil de evaluación \"{perfil.Nombre}\" fue {(perfil.Activo ? "restaurado" : "inactivado")} correctamente."
            );
        }
        catch (FormatException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "La versión del registro no es válida. Actualice la pantalla e intente nuevamente."
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage(
                "error",
                "Acción no completada",
                "El perfil de evaluación fue modificado por otro usuario. Actualice la pantalla e intente nuevamente."
            );
        }

        return RedirectToIndex(
            returnEstado,
            returnQ,
            returnEsquemaEvaluacionId,
            returnTipoSujeto,
            returnPage);
    }

    // =========================================================
    // VALIDACIÓN
    // =========================================================

    private async Task<TipoSujetoMedicion?>
        ValidarFormularioAsync(
            PerfilEvaluacionFormViewModel model,
            int? excluirPerfilId,
            CancellationToken cancellationToken)
    {
        if (!model.EsquemaEvaluacionId.HasValue ||
            model.EsquemaEvaluacionId.Value <= 0)
        {
            ModelState.AddModelError(
                nameof(model.EsquemaEvaluacionId),
                "Debe seleccionar un esquema de evaluación.");
        }
        else
        {
            var esquemaActivo =
                await _context.EsquemasEvaluacion
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(
                        x =>
                            x.EsquemaEvaluacionId ==
                                model.EsquemaEvaluacionId.Value &&
                            x.Activo,
                        cancellationToken);

            if (!esquemaActivo)
            {
                ModelState.AddModelError(
                    nameof(model.EsquemaEvaluacionId),
                    "El esquema seleccionado no existe o se encuentra inactivo.");
            }
        }

        // El modelo definitivo de perfiles es siempre por empleado.
        model.TipoSujeto = "Empleado";
        TipoSujetoMedicion? tipo = TipoSujetoMedicion.Empleado;

        {
            if (!model.NivelOrganizacionalId.HasValue ||
                model.NivelOrganizacionalId.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(model.NivelOrganizacionalId),
                    "Debe seleccionar un nivel organizacional para un perfil de empleado.");
            }
            else
            {
                var nivelActivo =
                    await _context.NivelesOrganizacionales
                        .IgnoreQueryFilters()
                        .AsNoTracking()
                        .AnyAsync(
                            x =>
                                x.NivelOrganizacionalId ==
                                    model.NivelOrganizacionalId.Value &&
                                x.Activo,
                            cancellationToken);

                if (!nivelActivo)
                {
                    ModelState.AddModelError(
                        nameof(model.NivelOrganizacionalId),
                        "El nivel organizacional seleccionado no existe o se encuentra inactivo.");
                }
            }
        }

        if (model.EsquemaEvaluacionId.HasValue)
        {
            var codigo =
                model.Codigo
                    .ToUpperInvariant();

            var query =
                _context.PerfilesEvaluacion
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Where(x =>
                        x.EsquemaEvaluacionId ==
                            model.EsquemaEvaluacionId.Value &&
                        x.Codigo.ToUpper() ==
                            codigo);

            if (excluirPerfilId.HasValue)
            {
                query = query.Where(x =>
                    x.PerfilEvaluacionId !=
                        excluirPerfilId.Value);
            }

            if (await query.AnyAsync(
                cancellationToken))
            {
                ModelState.AddModelError(
                    nameof(model.Codigo),
                    "Ya existe un perfil con ese código dentro del esquema seleccionado.");
            }
        }

        await ValidarComponentesAsync(
            model,
            cancellationToken);

        return tipo;
    }

    private async Task ValidarComponentesAsync(
        PerfilEvaluacionFormViewModel model,
        CancellationToken cancellationToken)
    {
        if (model.Componentes is null ||
            model.Componentes.Count == 0)
        {
            ModelState.AddModelError(
                string.Empty,
                "Debe configurar al menos un componente de evaluación.");

            return;
        }

        var ids =
            model.Componentes
                .Select(x =>
                    x.ComponenteEvaluacionId)
                .ToList();

        if (ids.Distinct().Count() !=
            ids.Count)
        {
            ModelState.AddModelError(
                string.Empty,
                "La configuración contiene componentes duplicados.");

            return;
        }

        var componentesValidos =
            await _context.ComponentesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    ids.Contains(
                        x.ComponenteEvaluacionId))
                .Select(x =>
                    new
                    {
                        x.ComponenteEvaluacionId,
                        x.Activo
                    })
                .ToListAsync(
                    cancellationToken);

        if (componentesValidos.Count !=
            ids.Count)
        {
            ModelState.AddModelError(
                string.Empty,
                "La configuración contiene un componente que ya no existe.");

            return;
        }

        foreach (var item in
            model.Componentes)
        {
            var peso =
                item.PesoPct ?? 0m;

            if (peso < 0m ||
                peso > 100m)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"La ponderación del componente \"{item.Nombre}\" debe estar entre 0% y 100%.");
            }

            if (decimal.Round(
                peso,
                2,
                MidpointRounding.AwayFromZero) != peso)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"La ponderación del componente \"{item.Nombre}\" admite como máximo dos decimales.");
            }

            var componente =
                componentesValidos.First(x =>
                    x.ComponenteEvaluacionId ==
                        item.ComponenteEvaluacionId);

            if (peso > 0m &&
                !componente.Activo)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"El componente \"{item.Nombre}\" está inactivo y no puede recibir ponderación.");
            }
        }

        var total =
            model.Componentes.Sum(x =>
                x.PesoPct ?? 0m);

        if (Math.Abs(
            total - 100m) > 0.0001m)
        {
            ModelState.AddModelError(
                string.Empty,
                $"La suma de las ponderaciones debe ser exactamente 100%. Actualmente suma {total:0.00}%.");
        }
    }

    // =========================================================
    // CATÁLOGOS
    // =========================================================

    private async Task CargarCatalogosAsync(
        PerfilEvaluacionFormViewModel model,
        int? esquemaActualId,
        int? nivelActualId,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<int, PerfilComponente>?
            componentesActuales = null)
    {
        model.Esquemas =
            await _context.EsquemasEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Activo ||
                    (esquemaActualId.HasValue &&
                     x.EsquemaEvaluacionId ==
                        esquemaActualId.Value))
                .OrderByDescending(x =>
                    x.VigenciaDesde)
                .ThenBy(x =>
                    x.Nombre)
                .Select(x =>
                    new PerfilCatalogoOptionViewModel
                    {
                        Id =
                            x.EsquemaEvaluacionId,
                        Nombre =
                            x.Nombre,
                        Activo =
                            x.Activo
                    })
                .ToListAsync(
                    cancellationToken);

        model.Niveles =
            await _context.NivelesOrganizacionales
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Activo ||
                    (nivelActualId.HasValue &&
                     x.NivelOrganizacionalId ==
                        nivelActualId.Value))
                .OrderBy(x =>
                    x.Orden)
                .ThenBy(x =>
                    x.Nombre)
                .Select(x =>
                    new PerfilCatalogoOptionViewModel
                    {
                        Id =
                            x.NivelOrganizacionalId,
                        Nombre =
                            x.Nombre,
                        Activo =
                            x.Activo
                    })
                .ToListAsync(
                    cancellationToken);

        if (componentesActuales is null)
        {
            componentesActuales =
                await _context.PerfilesComponentes
                    .AsNoTracking()
                    .Where(x =>
                        x.PerfilEvaluacionId ==
                            model.PerfilEvaluacionId)
                    .ToDictionaryAsync(
                        x =>
                            x.ComponenteEvaluacionId,
                        cancellationToken);
        }

        var idsActuales =
            componentesActuales.Keys
                .ToArray();

        var catalogo =
            await _context.ComponentesEvaluacion
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x =>
                    x.Activo ||
                    idsActuales.Contains(
                        x.ComponenteEvaluacionId))
                .OrderBy(x =>
                    x.Orden)
                .ThenBy(x =>
                    x.Nombre)
                .ToListAsync(
                    cancellationToken);

        var pesosPosteados =
            model.Componentes?
                .GroupBy(x =>
                    x.ComponenteEvaluacionId)
                .ToDictionary(
                    x => x.Key,
                    x => x.First().PesoPct);

        model.Componentes =
            catalogo
                .Select(x =>
                {
                    decimal? peso = null;

                    if (pesosPosteados is not null &&
                        pesosPosteados.TryGetValue(
                            x.ComponenteEvaluacionId,
                            out var pesoPosteado))
                    {
                        peso =
                            pesoPosteado;
                    }
                    else if (
                        componentesActuales.TryGetValue(
                            x.ComponenteEvaluacionId,
                            out var actual) &&
                        actual.Activo)
                    {
                        peso =
                            actual.PesoPct;
                    }

                    return new PerfilComponenteFormViewModel
                    {
                        ComponenteEvaluacionId =
                            x.ComponenteEvaluacionId,

                        Codigo =
                            x.Codigo,

                        Nombre =
                            x.Nombre,

                        Orden =
                            x.Orden,

                        ComponenteActivo =
                            x.Activo,

                        PesoPct =
                            peso
                    };
                })
                .ToList();
    }

    // =========================================================
    // UTILIDADES
    // =========================================================

    private static void Normalize(
        PerfilEvaluacionFormViewModel model)
    {
        model.Codigo =
            model.Codigo
                .Trim()
                .ToUpperInvariant();

        model.Nombre =
            model.Nombre.Trim();

        model.Descripcion =
            string.IsNullOrWhiteSpace(
                model.Descripcion)
                ? null
                : model.Descripcion.Trim();

        model.TipoSujeto =
            string.IsNullOrWhiteSpace(
                model.TipoSujeto)
                ? null
                : model.TipoSujeto.Trim();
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

    private static string NormalizarTipoFiltro(
        string? tipo)
    {
        if (string.IsNullOrWhiteSpace(
            tipo))
        {
            return string.Empty;
        }

        return tipo.Trim() switch
        {
            "Area" =>
                "Area",

            "Empleado" =>
                "Empleado",

            _ =>
                string.Empty
        };
    }

    private static IQueryable<PerfilEvaluacion>
        AplicarFiltroEstado(
            IQueryable<PerfilEvaluacion> query,
            string estado)
    {
        return estado switch
        {
            "inactivos" =>
                query.Where(x =>
                    !x.Activo),

            "todos" =>
                query,

            _ =>
                query.Where(x =>
                    x.Activo)
        };
    }

    private IActionResult RedirectToIndex(
        string? estado,
        string? q,
        int? esquemaEvaluacionId,
        string? tipoSujeto,
        int page)
    {
        return RedirectToAction(
            nameof(Index),
            new
            {
                estado,
                q,
                esquemaEvaluacionId,
                tipoSujeto,
                page =
                    Math.Max(1, page)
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
