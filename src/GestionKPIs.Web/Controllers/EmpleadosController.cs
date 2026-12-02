using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.ViewModels.Empleados;
using GestionKPIs.Web.Security;
using GestionKPIs.Web.Services.Actitudinal;
using GestionKPIs.Web.Services.Empleados;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class EmpleadosController : Controller
{
    private const int PageSize = 10;

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IEmpleadoCargaMasivaService _cargaMasivaService;
    private readonly IWebHostEnvironment _environment;
    private readonly IAvisoActitudinalService _avisoActitudinal;

    private const string AvisoFallido =
        " No se pudo avisar a la Evaluación de Desempeño Actitudinal; use \"Sincronizar con Evaluación Actitudinal\".";

    public EmpleadosController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IEmpleadoCargaMasivaService cargaMasivaService,
        IWebHostEnvironment environment,
        IAvisoActitudinalService avisoActitudinal)
    {
        _context = context;
        _currentUser = currentUser;
        _cargaMasivaService = cargaMasivaService;
        _environment = environment;
        _avisoActitudinal = avisoActitudinal;
    }

    // =========================================================
    // SINCRONIZAR CON LA EVALUACIÓN DE DESEMPEÑO ACTITUDINAL
    // Reenvía todos los empleados (altas, nombres y bajas).
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.Editar)]
    public async Task<IActionResult> SincronizarActitudinal(
        CancellationToken cancellationToken = default)
    {
        if (!_avisoActitudinal.Configurado)
        {
            SetUiMessage(
                "error",
                "Sincronización no disponible",
                "La conexión con la Evaluación de Desempeño Actitudinal no está configurada.");

            return RedirectToAction(nameof(Index));
        }

        var (enviados, fallidos) =
            await _avisoActitudinal.SincronizarTodosAsync(cancellationToken);

        if (fallidos > 0)
        {
            SetUiMessage(
                "error",
                "Sincronización incompleta",
                $"Se enviaron {enviados} empleado(s); {fallidos} no se pudieron enviar. Intente nuevamente.");
        }
        else
        {
            SetUiMessage(
                "success",
                "Sincronización completada",
                $"Se enviaron {enviados} empleado(s) a la Evaluación de Desempeño Actitudinal.");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Listar)]
    public async Task<IActionResult> Index(
        string? q,
        int? direccionId,
        int? areaId,
        int? nivelOrganizacionalId,
        string estado = "activos",
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);

        var estadoNormalizado = string.IsNullOrWhiteSpace(estado)
            ? "activos"
            : estado.Trim().ToLowerInvariant();

        var query = _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();

            query = query.Where(x =>
                x.Codigo.Contains(q) ||
                x.NombreCompleto.Contains(q) ||
                (x.Cargo != null && x.Cargo.Contains(q)) ||
                (x.Correo != null && x.Correo.Contains(q)) ||
                x.Direccion.Nombre.Contains(q) ||
                (x.Area != null && x.Area.Nombre.Contains(q)) ||
                _context.EmpleadosNiveles.Any(n =>
                    n.EmpleadoId == x.EmpleadoId &&
                    n.Activo &&
                    n.VigenciaHasta == null &&
                    (n.NivelOrganizacional.Codigo.Contains(q) ||
                     n.NivelOrganizacional.Nombre.Contains(q))));
        }

        if (direccionId.HasValue && direccionId.Value > 0)
            query = query.Where(x => x.DireccionId == direccionId.Value);

        if (areaId.HasValue && areaId.Value > 0)
            query = query.Where(x => x.AreaId == areaId.Value);

        if (nivelOrganizacionalId.HasValue && nivelOrganizacionalId.Value > 0)
        {
            query = query.Where(x =>
                _context.EmpleadosNiveles.Any(n =>
                    n.EmpleadoId == x.EmpleadoId &&
                    n.NivelOrganizacionalId == nivelOrganizacionalId.Value &&
                    n.Activo &&
                    n.VigenciaHasta == null));
        }

        if (estadoNormalizado == "activos")
            query = query.Where(x => x.Activo);
        else if (estadoNormalizado == "inactivos")
            query = query.Where(x => !x.Activo);
        else if (estadoNormalizado != "todos")
        {
            estadoNormalizado = "activos";
            query = query.Where(x => x.Activo);
        }

        var totalRegistros = await query.CountAsync(cancellationToken);
        var totalPaginas = totalRegistros == 0
            ? 0
            : (int)Math.Ceiling(totalRegistros / (double)PageSize);

        if (totalPaginas > 0 && page > totalPaginas)
            page = totalPaginas;

        var items = await query
            .OrderBy(x => x.Codigo)
            .ThenBy(x => x.NombreCompleto)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new EmpleadoListItemViewModel
            {
                EmpleadoId = x.EmpleadoId,
                Codigo = x.Codigo,
                NombreCompleto = x.NombreCompleto,
                Cargo = x.Cargo,
                DireccionNombre = x.Direccion.Nombre,
                AreaNombre = x.Area != null ? x.Area.Nombre : null,
                NivelCodigo = _context.EmpleadosNiveles
                    .Where(n => n.EmpleadoId == x.EmpleadoId && n.Activo && n.VigenciaHasta == null)
                    .OrderByDescending(n => n.VigenciaDesde)
                    .Select(n => n.NivelOrganizacional.Codigo)
                    .FirstOrDefault(),
                NivelNombre = _context.EmpleadosNiveles
                    .Where(n => n.EmpleadoId == x.EmpleadoId && n.Activo && n.VigenciaHasta == null)
                    .OrderByDescending(n => n.VigenciaDesde)
                    .Select(n => n.NivelOrganizacional.Nombre)
                    .FirstOrDefault(),
                Activo = x.Activo,
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        var model = new EmpleadoIndexViewModel
        {
            Items = items,
            Direcciones = await CargarDireccionesOptionAsync(cancellationToken),
            Areas = await CargarAreasOptionAsync(cancellationToken),
            Niveles = await CargarNivelesOptionAsync(cancellationToken),
            Busqueda = q ?? string.Empty,
            DireccionId = direccionId,
            AreaId = areaId,
            NivelOrganizacionalId = nivelOrganizacionalId,
            Estado = estadoNormalizado,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = totalPaginas,
            TotalRegistros = totalRegistros
        };

        return View(model);
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Listar)]
    public async Task<IActionResult> Details(
        int id,
        CancellationToken cancellationToken = default)
    {
        var empleado = await _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.EmpleadoId == id)
            .Select(x => new EmpleadoDetailsViewModel
            {
                EmpleadoId = x.EmpleadoId,
                Codigo = x.Codigo,
                NombreCompleto = x.NombreCompleto,
                Cargo = x.Cargo,
                Correo = x.Correo,
                DireccionNombre = x.Direccion.Nombre,
                AreaNombre = x.Area != null ? x.Area.Nombre : null,
                FechaIngreso = x.FechaIngreso,
                NivelCodigo = _context.EmpleadosNiveles
                    .Where(n => n.EmpleadoId == x.EmpleadoId && n.Activo && n.VigenciaHasta == null)
                    .OrderByDescending(n => n.VigenciaDesde)
                    .Select(n => n.NivelOrganizacional.Codigo)
                    .FirstOrDefault(),
                NivelNombre = _context.EmpleadosNiveles
                    .Where(n => n.EmpleadoId == x.EmpleadoId && n.Activo && n.VigenciaHasta == null)
                    .OrderByDescending(n => n.VigenciaDesde)
                    .Select(n => n.NivelOrganizacional.Nombre)
                    .FirstOrDefault(),
                NivelVigenciaDesde = _context.EmpleadosNiveles
                    .Where(n => n.EmpleadoId == x.EmpleadoId && n.Activo && n.VigenciaHasta == null)
                    .OrderByDescending(n => n.VigenciaDesde)
                    .Select(n => (DateOnly?)n.VigenciaDesde)
                    .FirstOrDefault(),
                Activo = x.Activo,
                FechaCreacion = x.FechaCreacion,
                UsuarioCreacion = x.UsuarioCreacion,
                FechaModificacion = x.FechaModificacion,
                UsuarioModificacion = x.UsuarioModificacion
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (empleado is null)
            return NotFound();

        return View(empleado);
    }

    // =========================================================
    // DESCARGAR PLANTILLA DE CARGA MASIVA
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public IActionResult DescargarPlantilla()
    {
        var ruta = Path.Combine(
            _environment.WebRootPath,
            "templates",
            "Plantilla_Empleados.xlsx");

        if (!System.IO.File.Exists(ruta))
            return NotFound();

        return PhysicalFile(
            ruta,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "Plantilla_Empleados.xlsx");
    }

    // =========================================================
    // CARGA MASIVA - GET
    // =========================================================

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public IActionResult CargaMasiva()
    {
        return View(
            new EmpleadoCargaMasivaViewModel());
    }

    // =========================================================
    // CARGA MASIVA - VALIDAR Y CARGAR EN VISTA
    // NO GUARDA EN BASE DE DATOS.
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public async Task<IActionResult> CargaMasiva(
        EmpleadoCargaMasivaViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (model.Archivo is null)
        {
            ModelState.AddModelError(
                nameof(model.Archivo),
                "Debe seleccionar un archivo Excel.");

            return View(model);
        }

        var resultado =
            await _cargaMasivaService.ValidarAsync(
                model.Archivo,
                _currentUser.AuditUser,
                cancellationToken);

        model.NombreArchivo =
            resultado.NombreArchivo ??
            model.Archivo.FileName;

        model.TokenCarga =
            resultado.TokenCarga;

        model.FilasProcesadas =
            resultado.FilasProcesadas;

        model.RegistrosValidos =
            resultado.RegistrosValidos;

        model.RegistrosInvalidos =
            resultado.RegistrosInvalidos;

        model.Filas =
            resultado.Filas;

        model.ErroresGenerales =
            resultado.ErroresGenerales;

        return View(model);
    }

    // =========================================================
    // CARGA MASIVA - GUARDAR REGISTROS VÁLIDOS
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public async Task<IActionResult> GuardarCargaMasiva(
        string tokenCarga,
        CancellationToken cancellationToken = default)
    {
        var resultado =
            await _cargaMasivaService.GuardarAsync(
                tokenCarga,
                _currentUser.AuditUser,
                cancellationToken);

        if (!resultado.TokenValido)
        {
            SetUiMessage(
                "error",
                "Carga no disponible",
                resultado.Mensaje);

            return RedirectToAction(
                nameof(CargaMasiva));
        }

        if (resultado.RegistrosInsertados == 0)
        {
            SetUiMessage(
                "error",
                "No se guardaron empleados",
                resultado.Mensaje);

            return RedirectToAction(
                nameof(CargaMasiva));
        }

        var (_, fallidosAviso) =
            await _avisoActitudinal.SincronizarTodosAsync(cancellationToken);
        var notaAviso = fallidosAviso > 0 ? AvisoFallido : string.Empty;

        if (resultado.RegistrosOmitidos > 0)
        {
            SetUiMessage(
                "success",
                "Carga procesada con observaciones",
                $"Se guardaron {resultado.RegistrosInsertados} empleado(s). {resultado.RegistrosOmitidos} registro(s) no fueron procesados.{notaAviso}");
        }
        else
        {
            SetUiMessage(
                "success",
                "Carga masiva completada",
                $"Se registraron {resultado.RegistrosInsertados} empleado(s) correctamente.{notaAviso}");
        }

        return RedirectToAction(
            nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public async Task<IActionResult> Create(
        CancellationToken cancellationToken = default)
    {
        var model = new EmpleadoFormViewModel
        {
            NivelVigenciaDesde = DateOnly.FromDateTime(DateTime.Today)
        };

        await CargarCatalogosFormularioAsync(model, null, null, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.Crear)]
    public async Task<IActionResult> Create(
        EmpleadoFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarEstructuraAsync(model, cancellationToken);

        if (await CodigoExisteAsync(model.Codigo, null, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe un empleado con ese código.");
        }

        if (!ModelState.IsValid)
        {
            await CargarCatalogosFormularioAsync(
                model,
                model.DireccionId > 0 ? model.DireccionId : null,
                model.AreaId,
                cancellationToken);

            return View(model);
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var empleado = new Empleado
            {
                Codigo = model.Codigo,
                NombreCompleto = model.NombreCompleto,
                Cargo = model.Cargo,
                Correo = model.Correo,
                DireccionId = model.DireccionId,
                AreaId = model.AreaId,
                FechaIngreso = model.FechaIngreso,
                Activo = true,
                FechaCreacion = DateTimeOffset.UtcNow,
                UsuarioCreacion = _currentUser.AuditUser
            };

            _context.Empleados.Add(empleado);
            await _context.SaveChangesAsync(cancellationToken);

            _context.EmpleadosNiveles.Add(new EmpleadoNivel
            {
                EmpleadoId = empleado.EmpleadoId,
                NivelOrganizacionalId = model.NivelOrganizacionalId,
                VigenciaDesde = model.NivelVigenciaDesde,
                VigenciaHasta = null,
                Activo = true,
                FechaCreacion = DateTimeOffset.UtcNow,
                UsuarioCreacion = _currentUser.AuditUser
            });

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var avisado = await _avisoActitudinal.AvisarAsync(
                empleado.Codigo, empleado.NombreCompleto, empleado.Activo, cancellationToken);

            SetUiMessage(
                "success",
                "Empleado creado",
                $"El empleado \"{empleado.NombreCompleto}\" fue creado correctamente.{(avisado ? string.Empty : AvisoFallido)}");

            return RedirectToAction(nameof(Index));
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Empleado.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        CancellationToken cancellationToken = default)
    {
        var empleado = await _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EmpleadoId == id, cancellationToken);

        if (empleado is null)
            return NotFound();

        if (!empleado.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El empleado \"{empleado.NombreCompleto}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        var nivelActual = await _context.EmpleadosNiveles
            .AsNoTracking()
            .Include(x => x.NivelOrganizacional)
            .Where(x => x.EmpleadoId == id && x.Activo && x.VigenciaHasta == null)
            .OrderByDescending(x => x.VigenciaDesde)
            .FirstOrDefaultAsync(cancellationToken);

        var model = new EmpleadoFormViewModel
        {
            EmpleadoId = empleado.EmpleadoId,
            Codigo = empleado.Codigo,
            NombreCompleto = empleado.NombreCompleto,
            Cargo = empleado.Cargo,
            Correo = empleado.Correo,
            DireccionId = empleado.DireccionId,
            AreaId = empleado.AreaId,
            FechaIngreso = empleado.FechaIngreso,
            NivelOrganizacionalId = nivelActual?.NivelOrganizacionalId ?? 0,
            NivelVigenciaDesde = nivelActual?.VigenciaDesde ?? DateOnly.FromDateTime(DateTime.Today),
            NivelOrganizacionalOriginalId = nivelActual?.NivelOrganizacionalId ?? 0,
            NivelOrganizacionalOriginalTexto = nivelActual is null
                ? string.Empty
                : $"{nivelActual.NivelOrganizacional.Codigo} - {nivelActual.NivelOrganizacional.Nombre}",
            RowVersion = Convert.ToBase64String(empleado.RowVersion)
        };

        await CargarCatalogosFormularioAsync(
            model,
            empleado.DireccionId,
            empleado.AreaId,
            cancellationToken);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.Editar)]
    public async Task<IActionResult> Edit(
        int id,
        EmpleadoFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (id != model.EmpleadoId)
            return BadRequest();

        Normalize(model);

        if (string.IsNullOrWhiteSpace(model.RowVersion))
        {
            ModelState.AddModelError(
                string.Empty,
                "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        }

        await ValidarEstructuraAsync(model, cancellationToken);

        if (await CodigoExisteAsync(model.Codigo, model.EmpleadoId, cancellationToken))
        {
            ModelState.AddModelError(
                nameof(model.Codigo),
                "Ya existe otro empleado con ese código.");
        }

        var nivelActualValidacion = await _context.EmpleadosNiveles
            .AsNoTracking()
            .Include(x => x.NivelOrganizacional)
            .Where(x => x.EmpleadoId == id && x.Activo && x.VigenciaHasta == null)
            .OrderByDescending(x => x.VigenciaDesde)
            .FirstOrDefaultAsync(cancellationToken);

        // Reponer siempre los datos originales desde la base de datos.
        // No dependemos de los valores ocultos enviados por el navegador.
        model.NivelOrganizacionalOriginalId =
            nivelActualValidacion?.NivelOrganizacionalId ?? 0;

        model.NivelOrganizacionalOriginalTexto =
            nivelActualValidacion is null
                ? string.Empty
                : $"{nivelActualValidacion.NivelOrganizacional.Codigo} - {nivelActualValidacion.NivelOrganizacional.Nombre}";

        if (nivelActualValidacion != null &&
            nivelActualValidacion.NivelOrganizacionalId != model.NivelOrganizacionalId &&
            model.NivelVigenciaDesde <= nivelActualValidacion.VigenciaDesde)
        {
            ModelState.AddModelError(
                nameof(model.NivelVigenciaDesde),
                "La nueva vigencia del nivel debe ser posterior a la vigencia del nivel actual.");
        }

        if (!ModelState.IsValid)
        {
            await CargarCatalogosFormularioAsync(
                model,
                model.DireccionId > 0 ? model.DireccionId : null,
                model.AreaId,
                cancellationToken);

            return View(model);
        }

        var empleado = await _context.Empleados
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.EmpleadoId == id, cancellationToken);

        if (empleado is null)
            return NotFound();

        if (!empleado.Activo)
        {
            SetUiMessage(
                "error",
                "Edición no permitida",
                $"El empleado \"{empleado.NombreCompleto}\" está inactivo y no puede editarse.");

            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            _context.Entry(empleado)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(model.RowVersion!);

            var codigoAnterior = empleado.Codigo;
            empleado.Codigo = model.Codigo;
            empleado.NombreCompleto = model.NombreCompleto;
            empleado.Cargo = model.Cargo;
            empleado.Correo = model.Correo;
            empleado.DireccionId = model.DireccionId;
            empleado.AreaId = model.AreaId;
            empleado.FechaIngreso = model.FechaIngreso;
            empleado.FechaModificacion = DateTimeOffset.UtcNow;
            empleado.UsuarioModificacion = _currentUser.AuditUser;

            var nivelActual = await _context.EmpleadosNiveles
                .Where(x => x.EmpleadoId == id && x.Activo && x.VigenciaHasta == null)
                .OrderByDescending(x => x.VigenciaDesde)
                .FirstOrDefaultAsync(cancellationToken);

            if (nivelActual is null)
            {
                _context.EmpleadosNiveles.Add(new EmpleadoNivel
                {
                    EmpleadoId = empleado.EmpleadoId,
                    NivelOrganizacionalId = model.NivelOrganizacionalId,
                    VigenciaDesde = model.NivelVigenciaDesde,
                    VigenciaHasta = null,
                    Activo = true,
                    FechaCreacion = DateTimeOffset.UtcNow,
                    UsuarioCreacion = _currentUser.AuditUser
                });
            }
            else if (nivelActual.NivelOrganizacionalId != model.NivelOrganizacionalId)
            {
                nivelActual.VigenciaHasta = model.NivelVigenciaDesde.AddDays(-1);
                nivelActual.Activo = false;

                _context.EmpleadosNiveles.Add(new EmpleadoNivel
                {
                    EmpleadoId = empleado.EmpleadoId,
                    NivelOrganizacionalId = model.NivelOrganizacionalId,
                    VigenciaDesde = model.NivelVigenciaDesde,
                    VigenciaHasta = null,
                    Activo = true,
                    FechaCreacion = DateTimeOffset.UtcNow,
                    UsuarioCreacion = _currentUser.AuditUser
                });
            }

            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var avisado = await _avisoActitudinal.AvisarAsync(
                empleado.Codigo, empleado.NombreCompleto, empleado.Activo, cancellationToken);

            // El código es lo que une a los dos sistemas: si cambia, allá llega como un empleado nuevo.
            var notaCodigo = codigoAnterior != empleado.Codigo && _avisoActitudinal.Configurado
                ? $" El código cambió de {codigoAnterior} a {empleado.Codigo}: en la Evaluación Actitudinal llegará como un alta nueva; avise a Talento Humano."
                : string.Empty;

            SetUiMessage(
                "success",
                "Empleado actualizado",
                $"El empleado \"{empleado.NombreCompleto}\" fue actualizado correctamente.{(avisado ? string.Empty : AvisoFallido)}{notaCodigo}");

            return RedirectToAction(nameof(Index));
        }
        catch (FormatException)
        {
            await transaction.RollbackAsync(cancellationToken);

            ModelState.AddModelError(
                string.Empty,
                "La versión del registro no es válida. Vuelva a cargar la pantalla.");

            await CargarCatalogosFormularioAsync(model, model.DireccionId, model.AreaId, cancellationToken);
            return View(model);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);

            var actual = await _context.Empleados
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.EmpleadoId == id, cancellationToken);

            if (actual is null)
                return NotFound();

            model.RowVersion = Convert.ToBase64String(actual.RowVersion);

            ModelState.AddModelError(
                string.Empty,
                "El empleado fue modificado por otro usuario. Revise la información y vuelva a guardar.");

            await CargarCatalogosFormularioAsync(model, actual.DireccionId, actual.AreaId, cancellationToken);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Empleado.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(
        int id,
        string rowVersion,
        string? returnEstado,
        string? returnQ,
        int? returnDireccionId,
        int? returnAreaId,
        int? returnNivelOrganizacionalId,
        int returnPage = 1,
        CancellationToken cancellationToken = default)
    {
        var empleado = await _context.Empleados
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.EmpleadoId == id, cancellationToken);

        if (empleado is null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            SetUiMessage("error", "Acción no completada", "No fue posible validar la versión del registro.");
            return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnAreaId, returnNivelOrganizacionalId, returnPage);
        }

        if (!empleado.Activo)
        {
            var direccionActiva = await _context.Direcciones
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x => x.DireccionId == empleado.DireccionId && x.Activo, cancellationToken);

            if (!direccionActiva)
            {
                SetUiMessage(
                    "error",
                    "Restauración no permitida",
                    "No se puede restaurar el empleado porque su dirección está inactiva.");

                return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnAreaId, returnNivelOrganizacionalId, returnPage);
            }

            if (empleado.AreaId.HasValue)
            {
                var areaActiva = await _context.Areas
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .AnyAsync(x => x.AreaId == empleado.AreaId.Value && x.Activo, cancellationToken);

                if (!areaActiva)
                {
                    SetUiMessage(
                        "error",
                        "Restauración no permitida",
                        "No se puede restaurar el empleado porque su área está inactiva.");

                    return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnAreaId, returnNivelOrganizacionalId, returnPage);
                }
            }

            var ultimoNivel = await _context.EmpleadosNiveles
                .Include(x => x.NivelOrganizacional)
                .Where(x => x.EmpleadoId == empleado.EmpleadoId)
                .OrderByDescending(x => x.VigenciaDesde)
                .FirstOrDefaultAsync(cancellationToken);

            if (ultimoNivel is null || !ultimoNivel.NivelOrganizacional.Activo)
            {
                SetUiMessage(
                    "error",
                    "Restauración no permitida",
                    "No se puede restaurar el empleado porque no tiene un nivel organizacional activo disponible.");

                return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnAreaId, returnNivelOrganizacionalId, returnPage);
            }
        }

        try
        {
            _context.Entry(empleado)
                .Property(x => x.RowVersion)
                .OriginalValue = Convert.FromBase64String(rowVersion);

            var fechaHoy = DateOnly.FromDateTime(DateTime.Today);

            if (empleado.Activo)
            {
                empleado.Activo = false;

                var nivelesActivos = await _context.EmpleadosNiveles
                    .Where(x => x.EmpleadoId == empleado.EmpleadoId && x.Activo)
                    .ToListAsync(cancellationToken);

                foreach (var nivel in nivelesActivos)
                {
                    nivel.Activo = false;
                    if (!nivel.VigenciaHasta.HasValue)
                        nivel.VigenciaHasta = fechaHoy;
                }
            }
            else
            {
                empleado.Activo = true;

                var ultimoNivel = await _context.EmpleadosNiveles
                    .Where(x => x.EmpleadoId == empleado.EmpleadoId)
                    .OrderByDescending(x => x.VigenciaDesde)
                    .FirstOrDefaultAsync(cancellationToken);

                if (ultimoNivel != null)
                {
                    ultimoNivel.Activo = true;
                    ultimoNivel.VigenciaHasta = null;
                }
            }

            empleado.FechaModificacion = DateTimeOffset.UtcNow;
            empleado.UsuarioModificacion = _currentUser.AuditUser;

            await _context.SaveChangesAsync(cancellationToken);

            var avisado = await _avisoActitudinal.AvisarAsync(
                empleado.Codigo, empleado.NombreCompleto, empleado.Activo, cancellationToken);
            var notaAviso = avisado ? string.Empty : AvisoFallido;

            SetUiMessage(
                "success",
                empleado.Activo ? "Empleado restaurado" : "Empleado inactivado",
                empleado.Activo
                    ? $"El empleado \"{empleado.NombreCompleto}\" fue restaurado correctamente.{notaAviso}"
                    : $"El empleado \"{empleado.NombreCompleto}\" fue inactivado correctamente.{notaAviso}");
        }
        catch (FormatException)
        {
            SetUiMessage("error", "Acción no completada", "La versión del registro no es válida. Actualice la pantalla e intente nuevamente.");
        }
        catch (DbUpdateConcurrencyException)
        {
            SetUiMessage("error", "Acción no completada", "El empleado fue modificado por otro usuario. Actualice la pantalla e intente nuevamente.");
        }

        return RedirectToIndex(returnEstado, returnQ, returnDireccionId, returnAreaId, returnNivelOrganizacionalId, returnPage);
    }

    private async Task ValidarEstructuraAsync(
        EmpleadoFormViewModel model,
        CancellationToken cancellationToken)
    {
        var direccionActiva = model.DireccionId > 0 &&
            await _context.Direcciones
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x => x.DireccionId == model.DireccionId && x.Activo, cancellationToken);

        if (!direccionActiva)
        {
            ModelState.AddModelError(nameof(model.DireccionId), "La dirección seleccionada no existe o se encuentra inactiva.");
        }

        if (model.AreaId.HasValue)
        {
            var areaValida = await _context.Areas
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(x =>
                    x.AreaId == model.AreaId.Value &&
                    x.DireccionId == model.DireccionId &&
                    x.Activo,
                    cancellationToken);

            if (!areaValida)
            {
                ModelState.AddModelError(
                    nameof(model.AreaId),
                    "El área seleccionada no existe, está inactiva o no pertenece a la dirección seleccionada.");
            }
        }

        var nivelActivo = model.NivelOrganizacionalId > 0 &&
            await _context.NivelesOrganizacionales
                .AsNoTracking()
                .AnyAsync(x => x.NivelOrganizacionalId == model.NivelOrganizacionalId && x.Activo, cancellationToken);

        if (!nivelActivo)
        {
            ModelState.AddModelError(
                nameof(model.NivelOrganizacionalId),
                "El nivel organizacional seleccionado no existe o se encuentra inactivo.");
        }
    }

    private async Task<bool> CodigoExisteAsync(
        string codigo,
        int? excluirEmpleadoId,
        CancellationToken cancellationToken)
    {
        codigo = codigo.Trim().ToUpperInvariant();

        var query = _context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Codigo.ToUpper() == codigo);

        if (excluirEmpleadoId.HasValue)
            query = query.Where(x => x.EmpleadoId != excluirEmpleadoId.Value);

        return await query.AnyAsync(cancellationToken);
    }

    private async Task CargarCatalogosFormularioAsync(
        EmpleadoFormViewModel model,
        int? direccionActualId,
        int? areaActualId,
        CancellationToken cancellationToken)
    {
        model.Direcciones = await _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo || (direccionActualId.HasValue && x.DireccionId == direccionActualId.Value))
            .OrderBy(x => x.Nombre)
            .Select(x => new EmpleadoDireccionOptionViewModel
            {
                DireccionId = x.DireccionId,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);

        model.Areas = await _context.Areas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.Activo || (areaActualId.HasValue && x.AreaId == areaActualId.Value))
            .OrderBy(x => x.Nombre)
            .Select(x => new EmpleadoAreaOptionViewModel
            {
                AreaId = x.AreaId,
                DireccionId = x.DireccionId,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);

        model.Niveles = await CargarNivelesOptionAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<EmpleadoDireccionOptionViewModel>> CargarDireccionesOptionAsync(
        CancellationToken cancellationToken)
        => await _context.Direcciones
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .Select(x => new EmpleadoDireccionOptionViewModel
            {
                DireccionId = x.DireccionId,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyList<EmpleadoAreaOptionViewModel>> CargarAreasOptionAsync(
        CancellationToken cancellationToken)
        => await _context.Areas
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(x => x.Nombre)
            .Select(x => new EmpleadoAreaOptionViewModel
            {
                AreaId = x.AreaId,
                DireccionId = x.DireccionId,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);

    private async Task<IReadOnlyList<EmpleadoNivelOptionViewModel>> CargarNivelesOptionAsync(
        CancellationToken cancellationToken)
        => await _context.NivelesOrganizacionales
            .AsNoTracking()
            .OrderBy(x => x.Orden)
            .ThenBy(x => x.Codigo)
            .Select(x => new EmpleadoNivelOptionViewModel
            {
                NivelOrganizacionalId = x.NivelOrganizacionalId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Activo = x.Activo
            })
            .ToListAsync(cancellationToken);

    private static void Normalize(EmpleadoFormViewModel model)
    {
        model.Codigo = model.Codigo.Trim().ToUpperInvariant();
        model.NombreCompleto = model.NombreCompleto.Trim();
        model.Cargo = string.IsNullOrWhiteSpace(model.Cargo) ? null : model.Cargo.Trim();
        model.Correo = string.IsNullOrWhiteSpace(model.Correo) ? null : model.Correo.Trim().ToLowerInvariant();
    }

    private IActionResult RedirectToIndex(
        string? estado,
        string? q,
        int? direccionId,
        int? areaId,
        int? nivelOrganizacionalId,
        int page)
    {
        return RedirectToAction(nameof(Index), new
        {
            estado,
            q,
            direccionId,
            areaId,
            nivelOrganizacionalId,
            page = Math.Max(page, 1)
        });
    }

    private void SetUiMessage(string type, string title, string message)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = message;
    }
}
