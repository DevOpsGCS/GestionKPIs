using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class PeriodoCierreResumenController : Controller
{
    private readonly ApplicationDbContext _context;

    public PeriodoCierreResumenController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Resumen(
        int id,
        CancellationToken cancellationToken = default)
    {
        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == id, cancellationToken);

        if (periodo is null)
            return NotFound(new { message = "No se encontró el período indicado." });

        var evaluacionesDb = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .Where(x => x.PeriodoId == id)
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.EmpleadoId,
                x.AreaId,
                x.Estado
            })
            .ToListAsync(cancellationToken);

        var evaluaciones = evaluacionesDb
            .Select(x => new
            {
                x.PerfilComponenteId,
                x.EmpleadoId,
                x.AreaId,
                Estado = x.Estado.ToString()
            })
            .ToList();

        var perfilComponenteIds = evaluaciones
            .Select(x => x.PerfilComponenteId)
            .Distinct()
            .ToArray();

        var perfilPorComponente = perfilComponenteIds.Length == 0
            ? new Dictionary<int, int>()
            : await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x => perfilComponenteIds.Contains(x.PerfilComponenteId))
                .ToDictionaryAsync(
                    x => x.PerfilComponenteId,
                    x => x.PerfilEvaluacionId,
                    cancellationToken);

        static string ClaveSujeto(
            int perfilEvaluacionId,
            int? empleadoId,
            int? areaId)
            => empleadoId.HasValue
                ? $"{perfilEvaluacionId}|E|{empleadoId.Value}"
                : $"{perfilEvaluacionId}|A|{areaId.GetValueOrDefault()}";

        var filas = evaluaciones
            .Where(x =>
                perfilPorComponente.ContainsKey(x.PerfilComponenteId) &&
                (x.EmpleadoId.HasValue || x.AreaId.HasValue))
            .Select(x => new
            {
                PerfilEvaluacionId = perfilPorComponente[x.PerfilComponenteId],
                x.EmpleadoId,
                x.AreaId,
                x.Estado
            })
            .ToList();

        var grupos = filas
            .GroupBy(x => ClaveSujeto(
                x.PerfilEvaluacionId,
                x.EmpleadoId,
                x.AreaId))
            .ToList();

        var consolidadas = await _context.EvaluacionesConsolidadas
            .AsNoTracking()
            .Where(x => x.PeriodoId == id)
            .Select(x => new
            {
                x.PerfilEvaluacionId,
                x.EmpleadoId,
                x.AreaId
            })
            .ToListAsync(cancellationToken);

        var clavesCalculadas = consolidadas
            .Select(x => ClaveSujeto(
                x.PerfilEvaluacionId,
                x.EmpleadoId,
                x.AreaId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        static bool EstadoEs(string? actual, params string[] esperados)
            => esperados.Any(x =>
                string.Equals(actual, x, StringComparison.OrdinalIgnoreCase));

        var calculadas = grupos.Count(g => clavesCalculadas.Contains(g.Key));

        var enRevision = grupos.Count(g =>
            !clavesCalculadas.Contains(g.Key) &&
            g.Any(x => EstadoEs(
                x.Estado,
                "EnRevision",
                "Reenviado",
                "Aprobado")));

        var enBorrador = grupos.Count(g =>
            !clavesCalculadas.Contains(g.Key) &&
            !g.Any(x => EstadoEs(
                x.Estado,
                "EnRevision",
                "Reenviado",
                "Aprobado")) &&
            g.Any(x => EstadoEs(
                x.Estado,
                "Borrador",
                "DevueltoCorreccion",
                "Devuelto")));

        // Determina los sujetos que deberían participar en el período según
        // los perfiles vigentes y su nivel organizacional. Con esto podemos
        // mostrar cuántos todavía no tienen ninguna captura.
        var esquemaIds = await _context.EsquemasEvaluacion
            .AsNoTracking()
            .Where(x =>
                x.Activo &&
                x.VigenciaDesde <= periodo.FechaFin &&
                (x.VigenciaHasta == null || x.VigenciaHasta >= periodo.FechaInicio))
            .Select(x => x.EsquemaEvaluacionId)
            .ToListAsync(cancellationToken);

        var perfilesDb = esquemaIds.Count == 0
            ? new List<PerfilResumenDb>()
            : await _context.PerfilesEvaluacion
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    esquemaIds.Contains(x.EsquemaEvaluacionId))
                .Select(x => new PerfilResumenDb
                {
                    PerfilEvaluacionId = x.PerfilEvaluacionId,
                    TipoSujeto = x.TipoSujeto,
                    NivelOrganizacionalId = x.NivelOrganizacionalId
                })
                .ToListAsync(cancellationToken);

        var perfiles = perfilesDb
            .Select(x => new PerfilResumen
            {
                PerfilEvaluacionId = x.PerfilEvaluacionId,
                TipoSujeto = x.TipoSujeto.ToString(),
                NivelOrganizacionalId = x.NivelOrganizacionalId
            })
            .ToList();

        var esperados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var perfilesArea = perfiles
            .Where(x => EstadoEs(x.TipoSujeto, "Area"))
            .ToList();

        if (perfilesArea.Count > 0)
        {
            var areas = await _context.Areas
                .AsNoTracking()
                .Where(x => x.Activo)
                .Select(x => x.AreaId)
                .ToListAsync(cancellationToken);

            foreach (var perfil in perfilesArea)
            foreach (var areaId in areas)
                esperados.Add(ClaveSujeto(
                    perfil.PerfilEvaluacionId,
                    null,
                    areaId));
        }

        foreach (var perfil in perfiles.Where(x =>
                     EstadoEs(x.TipoSujeto, "Empleado", "Usuario") &&
                     x.NivelOrganizacionalId.HasValue))
        {
            var nivelId = perfil.NivelOrganizacionalId!.Value;

            var empleados = await _context.EmpleadosNiveles
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.NivelOrganizacionalId == nivelId &&
                    x.VigenciaDesde <= periodo.FechaFin &&
                    (x.VigenciaHasta == null || x.VigenciaHasta >= periodo.FechaInicio))
                .Select(x => x.EmpleadoId)
                .Distinct()
                .ToListAsync(cancellationToken);

            foreach (var empleadoId in empleados)
            {
                esperados.Add(ClaveSujeto(
                    perfil.PerfilEvaluacionId,
                    empleadoId,
                    null));
            }
        }

        var conCaptura = grupos
            .Select(x => x.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var sinCaptura = esperados.Count(x => !conCaptura.Contains(x));

        return Json(new
        {
            periodoId = periodo.PeriodoId,
            nombre = periodo.Nombre,
            anio = periodo.Anio,
            calculadas,
            enRevision,
            enBorrador,
            sinCaptura,
            totalEsperadas = esperados.Count
        });
    }

    private sealed class PerfilResumenDb
    {
        public int PerfilEvaluacionId { get; init; }
        public TipoSujetoMedicion TipoSujeto { get; init; }
        public int? NivelOrganizacionalId { get; init; }
    }

    private sealed class PerfilResumen
    {
        public int PerfilEvaluacionId { get; init; }
        public string TipoSujeto { get; init; } = string.Empty;
        public int? NivelOrganizacionalId { get; init; }
    }
}
