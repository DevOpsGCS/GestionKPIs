using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.ViewModels.Auditoria;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace GestionKPIs.Web.Controllers;

public sealed class AuditoriaController : Controller
{
    private const int PageSize = 25;

    private readonly ApplicationDbContext _context;
    private readonly IPermissionService _permissionService;

    public AuditoriaController(
        ApplicationDbContext context,
        IPermissionService permissionService)
    {
        _context = context;
        _permissionService = permissionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q,
        string? tipo,
        string? modulo,
        string? accion,
        int? usuarioId,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeVerAsync())
            return Forbid();

        page = Math.Max(1, page);

        var query =
            from a in _context.AuditoriaEventos.AsNoTracking()
            join u in _context.Usuarios.AsNoTracking()
                on a.UsuarioId equals u.UsuarioId into usuarios
            from u in usuarios.DefaultIfEmpty()
            select new
            {
                Evento = a,
                UsuarioNombre = u != null ? u.Nombre : null,
                UsuarioCorreo = u != null ? u.Correo : null
            };

        if (!string.IsNullOrWhiteSpace(q))
        {
            var texto = q.Trim();

            query = query.Where(x =>
                (x.UsuarioNombre != null && x.UsuarioNombre.Contains(texto)) ||
                (x.UsuarioCorreo != null && x.UsuarioCorreo.Contains(texto)) ||
                x.Evento.Modulo.Contains(texto) ||
                x.Evento.Accion.Contains(texto) ||
                x.Evento.Entidad.Contains(texto) ||
                (x.Evento.EntidadId != null && x.Evento.EntidadId.Contains(texto)) ||
                (x.Evento.Detalle != null && x.Evento.Detalle.Contains(texto)));
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            var valor = tipo.Trim();

            if (valor.Equals("SEGURIDAD", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(x => x.Evento.Modulo == "SEGURIDAD");
            }
            else if (valor.Equals("FUNCIONAL", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(x => x.Evento.Modulo != "SEGURIDAD");
            }
        }

        if (!string.IsNullOrWhiteSpace(modulo))
        {
            var valor = modulo.Trim();
            query = query.Where(x => x.Evento.Modulo == valor);
        }

        if (!string.IsNullOrWhiteSpace(accion))
        {
            var valor = accion.Trim();
            query = query.Where(x => x.Evento.Accion == valor);
        }

        if (usuarioId.HasValue)
        {
            query = query.Where(x => x.Evento.UsuarioId == usuarioId.Value);
        }

        // Las fechas de la UI se interpretan como horario de El Salvador (-06:00).
        if (fechaDesde.HasValue)
        {
            var desdeLocal = DateTime.SpecifyKind(
                fechaDesde.Value.Date,
                DateTimeKind.Unspecified);

            var desdeUtc = new DateTimeOffset(
                desdeLocal,
                TimeSpan.FromHours(-6)).ToUniversalTime();

            query = query.Where(x => x.Evento.FechaEvento >= desdeUtc);
        }

        if (fechaHasta.HasValue)
        {
            var hastaLocal = DateTime.SpecifyKind(
                fechaHasta.Value.Date.AddDays(1),
                DateTimeKind.Unspecified);

            var hastaUtc = new DateTimeOffset(
                hastaLocal,
                TimeSpan.FromHours(-6)).ToUniversalTime();

            query = query.Where(x => x.Evento.FechaEvento < hastaUtc);
        }

        var total = await query.CountAsync(cancellationToken);

        var filas = await query
            .OrderByDescending(x => x.Evento.AuditoriaEventoId)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(x => new AuditoriaFilaViewModel
            {
                AuditoriaEventoId = x.Evento.AuditoriaEventoId,
                TraceId = x.Evento.TraceId,
                FechaEvento = x.Evento.FechaEvento,
                Usuario = x.UsuarioNombre,
                Correo = x.UsuarioCorreo,
                Modulo = x.Evento.Modulo,
                Accion = x.Evento.Accion,
                Entidad = x.Evento.Entidad,
                EntidadId = x.Evento.EntidadId,
                Origen = x.Evento.Origen
            })
            .ToListAsync(cancellationToken);

        var modulos = await _context.AuditoriaEventos
            .AsNoTracking()
            .Select(x => x.Modulo)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        var acciones = await _context.AuditoriaEventos
            .AsNoTracking()
            .Select(x => x.Accion)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);

        var usuariosFiltro = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo)
            .OrderBy(x => x.Nombre)
            .Select(x => new AuditoriaUsuarioFiltroViewModel
            {
                UsuarioId = x.UsuarioId,
                Texto = x.Nombre + " | " + x.Correo
            })
            .ToListAsync(cancellationToken);

        var model = new AuditoriaIndexViewModel
        {
            Q = q,
            Tipo = tipo,
            Modulo = modulo,
            Accion = accion,
            UsuarioId = usuarioId,
            FechaDesde = fechaDesde,
            FechaHasta = fechaHasta,
            Page = page,
            PageSize = PageSize,
            Total = total,
            Filas = filas,
            Modulos = modulos,
            Acciones = acciones,
            Usuarios = usuariosFiltro
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        long id,
        CancellationToken cancellationToken = default)
    {
        if (!await PuedeVerAsync())
            return Forbid();

        var item = await (
            from a in _context.AuditoriaEventos.AsNoTracking()
            join u in _context.Usuarios.AsNoTracking()
                on a.UsuarioId equals u.UsuarioId into usuarios
            from u in usuarios.DefaultIfEmpty()
            where a.AuditoriaEventoId == id
            select new AuditoriaDetalleViewModel
            {
                AuditoriaEventoId = a.AuditoriaEventoId,
                TraceId = a.TraceId,
                UsuarioId = a.UsuarioId,
                Usuario = u != null ? u.Nombre : null,
                Correo = u != null ? u.Correo : null,
                Modulo = a.Modulo,
                Accion = a.Accion,
                Entidad = a.Entidad,
                EntidadId = a.EntidadId,
                DatosAnteriores = a.DatosAnteriores,
                DatosNuevos = a.DatosNuevos,
                Detalle = a.Detalle,
                Origen = a.Origen,
                FechaEvento = a.FechaEvento
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (item is null)
            return NotFound();

        item.DatosAnterioresFormateados = FormatearJson(item.DatosAnteriores);
        item.DatosNuevosFormateados = FormatearJson(item.DatosNuevos);
        item.DetalleFormateado = FormatearJson(item.Detalle);

        return View(item);
    }

    private Task<bool> PuedeVerAsync()
    {
        return _permissionService.HasPermissionAsync(
            PermissionCodes.Auditoria.Ver);
    }

    private static string? FormatearJson(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return null;

        try
        {
            using var documento = JsonDocument.Parse(valor);

            return JsonSerializer.Serialize(
                documento.RootElement,
                new JsonSerializerOptions
                {
                    WriteIndented = true
                });
        }
        catch
        {
            return valor;
        }
    }
}
