using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.ViewModels.Seguridad;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class RolesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public RolesController(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Rol.Listar)]
    public async Task<IActionResult> Index(string? q, string estado = "activos", CancellationToken cancellationToken = default)
    {
        estado = NormalizarEstado(estado);
        var query = _context.Roles.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.Codigo.Contains(q) || x.Nombre.Contains(q) || (x.Descripcion != null && x.Descripcion.Contains(q)));
        }

        query = estado switch
        {
            "inactivos" => query.Where(x => !x.Activo),
            "todos" => query,
            _ => query.Where(x => x.Activo)
        };

        var items = await query
            .OrderByDescending(x => x.Activo)
            .ThenBy(x => x.Nombre)
            .Select(x => new RolIndexItemViewModel
            {
                RolId = x.RolId,
                Codigo = x.Codigo,
                Nombre = x.Nombre,
                Descripcion = x.Descripcion,
                EsSistema = x.EsSistema,
                Activo = x.Activo,
                TotalPermisos = _context.RolesPermisos.Count(rp => rp.RolId == x.RolId && rp.Activo),
                TotalUsuarios = _context.Usuarios.Count(u => u.RolId == x.RolId && u.Activo),
                RowVersion = Convert.ToBase64String(x.RowVersion)
            })
            .ToListAsync(cancellationToken);

        return View(new RolIndexViewModel { Items = items, Busqueda = q, Estado = estado });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Rol.Crear)]
    public IActionResult Create() => View(new RolFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Rol.Crear)]
    public async Task<IActionResult> Create(RolFormViewModel model, CancellationToken cancellationToken = default)
    {
        Normalizar(model);
        if (await _context.Roles.AnyAsync(x => x.Codigo == model.Codigo, cancellationToken))
            ModelState.AddModelError(nameof(model.Codigo), "Ya existe un rol con ese código.");

        if (!ModelState.IsValid) return View(model);

        var rol = new Rol
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            EsSistema = false,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = _currentUser.AuditUser
        };
        _context.Roles.Add(rol);
        await _context.SaveChangesAsync(cancellationToken);
        SetUiMessage("success", "Rol creado", $"El rol '{rol.Nombre}' fue creado correctamente.");
        return RedirectToAction(nameof(Permisos), new { id = rol.RolId });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Rol.Editar)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var rol = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(x => x.RolId == id, cancellationToken);
        if (rol is null) return NotFound();
        return View(new RolFormViewModel
        {
            RolId = rol.RolId, Codigo = rol.Codigo, Nombre = rol.Nombre, Descripcion = rol.Descripcion,
            RowVersion = Convert.ToBase64String(rol.RowVersion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Rol.Editar)]
    public async Task<IActionResult> Edit(int id, RolFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (id != model.RolId) return BadRequest();
        Normalizar(model);
        var rol = await _context.Roles.FirstOrDefaultAsync(x => x.RolId == id, cancellationToken);
        if (rol is null) return NotFound();

        if (await _context.Roles.AnyAsync(x => x.Codigo == model.Codigo && x.RolId != id, cancellationToken))
            ModelState.AddModelError(nameof(model.Codigo), "Ya existe un rol con ese código.");
        if (!ModelState.IsValid) return View(model);

        if (!string.IsNullOrWhiteSpace(model.RowVersion))
            _context.Entry(rol).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(model.RowVersion);

        rol.Codigo = model.Codigo;
        rol.Nombre = model.Nombre;
        rol.Descripcion = model.Descripcion;
        rol.FechaModificacion = DateTimeOffset.UtcNow;
        rol.UsuarioModificacion = _currentUser.AuditUser;

        await _context.SaveChangesAsync(cancellationToken);
        SetUiMessage("success", "Rol actualizado", $"El rol '{rol.Nombre}' fue actualizado correctamente.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Rol.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(int id, string? rowVersion, string? returnQ, string returnEstado = "activos", CancellationToken cancellationToken = default)
    {
        var rol = await _context.Roles.FirstOrDefaultAsync(x => x.RolId == id, cancellationToken);
        if (rol is null) return NotFound();
        if (rol.EsSistema && rol.Activo)
        {
            SetUiMessage("warning", "Rol protegido", "Los roles de sistema no pueden inactivarse.");
            return RedirectToAction(nameof(Index), new { q = returnQ, estado = returnEstado });
        }

        if (!string.IsNullOrWhiteSpace(rowVersion))
            _context.Entry(rol).Property(x => x.RowVersion).OriginalValue = Convert.FromBase64String(rowVersion);

        rol.Activo = !rol.Activo;
        rol.FechaModificacion = DateTimeOffset.UtcNow;
        rol.UsuarioModificacion = _currentUser.AuditUser;
        await _context.SaveChangesAsync(cancellationToken);

        SetUiMessage("success", rol.Activo ? "Rol restaurado" : "Rol inactivado", $"El rol '{rol.Nombre}' fue {(rol.Activo ? "restaurado" : "inactivado")} correctamente.");
        return RedirectToAction(nameof(Index), new { q = returnQ, estado = returnEstado });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Rol.Editar)]
    public async Task<IActionResult> Permisos(int id, CancellationToken cancellationToken = default)
    {
        var rol = await _context.Roles.AsNoTracking().FirstOrDefaultAsync(x => x.RolId == id, cancellationToken);
        if (rol is null) return NotFound();

        var permisos = await _context.Permisos.AsNoTracking().Where(x => x.Activo).OrderBy(x => x.Modulo).ThenBy(x => x.Orden).ThenBy(x => x.Nombre).ToListAsync(cancellationToken);
        var seleccionados = await _context.RolesPermisos.AsNoTracking().Where(x => x.RolId == id && x.Activo).Select(x => x.PermisoId).ToHashSetAsync(cancellationToken);

        return View(ConstruirMatriz(rol, permisos, seleccionados));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Rol.Editar)]
    public async Task<IActionResult> Permisos(RolPermisosPostViewModel model, CancellationToken cancellationToken = default)
    {
        var rol = await _context.Roles.FirstOrDefaultAsync(x => x.RolId == model.RolId, cancellationToken);
        if (rol is null) return NotFound();

        var validos = await _context.Permisos.Where(x => x.Activo).Select(x => x.PermisoId).ToHashSetAsync(cancellationToken);
        var deseados = (model.PermisoIds ?? new List<int>()).Where(validos.Contains).ToHashSet();
        var actuales = await _context.RolesPermisos.Where(x => x.RolId == rol.RolId).ToListAsync(cancellationToken);

        foreach (var rp in actuales) rp.Activo = deseados.Contains(rp.PermisoId);
        var existentes = actuales.Select(x => x.PermisoId).ToHashSet();
        foreach (var permisoId in deseados.Where(x => !existentes.Contains(x)))
        {
            _context.RolesPermisos.Add(new RolPermiso
            {
                RolId = rol.RolId, PermisoId = permisoId, Activo = true,
                FechaCreacion = DateTimeOffset.UtcNow, UsuarioCreacion = _currentUser.AuditUser
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
        SetUiMessage("success", "Permisos actualizados", $"La matriz de permisos del rol '{rol.Nombre}' fue actualizada correctamente.");
        return RedirectToAction(nameof(Permisos), new { id = rol.RolId });
    }

    private static RolPermisosViewModel ConstruirMatriz(Rol rol, IReadOnlyList<Permiso> permisos, HashSet<int> seleccionados)
    {
        static string Recurso(Permiso permiso)
        {
            var prefijo = permiso.Codigo.Split('.')[0];

            if (prefijo == "KPI")
            {
                return permiso.Modulo.Equals("Evaluación", StringComparison.OrdinalIgnoreCase)
                    ? "Asignar KPI"
                    : "KPI generales";
            }

            return prefijo switch
            {
                "GERENCIA" => "Direcciones",
                "AREA" => "Áreas",
                "EMPLEADO" => "Empleados",
                "NIVEL_ORG" => "Niveles organizacionales",
                "PERSPECTIVA" => "Perspectivas",
                "OBJETIVO_ORG" => "Objetivos estratégicos",
                "METODO" => "Métodos de medición",
                "META" => "Metas por KPI",
                "COMPONENTE" => "Componentes de evaluación",
                "ESQUEMA" => "Esquemas de evaluación",
                "PERFIL" => "Perfiles de evaluación",
                "PERIODO" => "Períodos de evaluación",
                "RESULTADO" => "Resultados",
                "EVIDENCIA" => "Evidencias",
                "ROL" => "Roles",
                "USUARIO" => "Usuarios",
                "PERMISO" => "Permisos",
                "AUDITORIA" => "Auditoría",
                "DASHBOARD" => "Inicio / Dashboard",
                _ => prefijo.Replace('_', ' ')
            };
        }
        static string Accion(string codigo) => codigo.Split('.').Last() switch
        {
            "LISTAR" or "VER" => "Ver", "CREAR" => "Crear", "EDITAR" => "Editar",
            "INACTIVAR_RESTAURAR" or "INACTIVAR" => "Eliminar / Restaurar",
            "CONFIGURAR" or "CONFIGURAR_SUJETOS" => "Configurar", "ASIGNAR" => "Asignar",
            "CAPTURAR" => "Capturar", "ENVIAR" => "Enviar a revisión", "APROBAR" => "Aprobar",
            "DEVOLVER" => "Devolver", "REABRIR" => "Reabrir", "ADMINISTRAR" => "Administrar",
            "SUBIR" => "Subir", "ALCANCES" => "Alcances", _ => codigo.Split('.').Last().Replace('_', ' ')
        };

        var accionOrden = new[] { "Ver", "Crear", "Editar", "Eliminar / Restaurar", "Configurar", "Asignar", "Capturar", "Enviar a revisión", "Aprobar", "Devolver", "Reabrir", "Administrar", "Subir", "Alcances" };
        var acciones = permisos.Select(x => Accion(x.Codigo)).Distinct().OrderBy(x => { var i = Array.IndexOf(accionOrden, x); return i < 0 ? 999 : i; }).ThenBy(x => x).ToArray();

        var modulos = permisos.GroupBy(x => x.Modulo).Select(g => new RolPermisosModuloViewModel
        {
            Modulo = g.Key,
            Recursos = g.GroupBy(Recurso).OrderBy(x => x.Key).Select(r => new RolPermisosRecursoViewModel
            {
                Recurso = r.Key,
                Celdas = r.ToDictionary(x => Accion(x.Codigo), x => new RolPermisoCeldaViewModel
                {
                    PermisoId = x.PermisoId, Codigo = x.Codigo, Nombre = x.Nombre, Descripcion = x.Descripcion, Seleccionado = seleccionados.Contains(x.PermisoId)
                })
            }).ToArray()
        }).ToArray();

        return new RolPermisosViewModel { RolId = rol.RolId, RolCodigo = rol.Codigo, RolNombre = rol.Nombre, Acciones = acciones, Modulos = modulos };
    }

    private static string NormalizarEstado(string? estado) => (estado ?? "activos").Trim().ToLowerInvariant() is "inactivos" or "todos" ? (estado ?? "activos").Trim().ToLowerInvariant() : "activos";
    private static void Normalizar(RolFormViewModel model)
    {
        model.Codigo = (model.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        model.Nombre = (model.Nombre ?? string.Empty).Trim();
        model.Descripcion = string.IsNullOrWhiteSpace(model.Descripcion) ? null : model.Descripcion.Trim();
    }
    private void SetUiMessage(string type, string title, string text)
    {
        TempData["UiMessage.Type"] = type; TempData["UiMessage.Title"] = title; TempData["UiMessage.Text"] = text;
    }
}
