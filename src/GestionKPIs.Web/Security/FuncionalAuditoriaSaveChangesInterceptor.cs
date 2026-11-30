using System.Text.Json;
using GestionKPIs.Web.Models.Auditoria;
using GestionKPIs.Web.Services.Auditoria;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GestionKPIs.Web.Security;

public sealed class FuncionalAuditoriaSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { WriteIndented = false };

    private static readonly HashSet<string> EntidadesAuditadas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Direccion","Area","Empleado","NivelOrganizacional","EmpleadoNivel",
            "ObjetivoOrganizacional","ComponenteEvaluacion","EsquemaEvaluacion",
            "PerfilEvaluacion","PerfilComponente","PerfilComponenteKpi",
            "KpiObjetivoOrganizacional","Kpi","KpiMetodo","FormulaVariable",
            "EncuestaPregunta","KpiSujetoMedicion","KpiAsignacion","KpiMeta",
            "Periodo","EvaluacionKpi","EncuestaRespuesta","FormulaValor",
            "Revision","Evidencia","EvaluacionConsolidada"
        };

    private static readonly HashSet<string> PropiedadesTecnicas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "RowVersion","FechaCreacion","UsuarioCreacion",
            "FechaModificacion","UsuarioModificacion",
            "FechaCalculo","FechaUltimoAcceso"
        };

    private static readonly string[] Sensibles =
    {
        "Contenido","ArchivoBytes","Bytes","Data","Hash",
        "Token","Secret","Password","Contrasena","Contraseña"
    };

    public FuncionalAuditoriaSaveChangesInterceptor(
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        AgregarEventos(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AgregarEventos(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AgregarEventos(DbContext? context)
    {
        if (context is null) return;

        var traceId = ObtenerTraceId();
        var usuarioId = ObtenerUsuarioId();
        var eventos = new List<AuditoriaEvento>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditoriaEvento) continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            var tipo = entry.Metadata.ClrType.Name;
            if (!EntidadesAuditadas.Contains(tipo)) continue;

            var cambios = ObtenerCambios(entry);
            if (entry.State == EntityState.Modified && cambios.Count == 0)
                continue;

            eventos.Add(new AuditoriaEvento
            {
                TraceId = traceId,
                UsuarioId = usuarioId,
                Modulo = ObtenerModulo(tipo),
                Accion = ObtenerAccion(entry, tipo, cambios),
                Entidad = tipo,
                EntidadId = ObtenerIdentificador(entry),
                DatosAnteriores = entry.State == EntityState.Added
                    ? null
                    : Serializar(ObtenerValores(entry, true)),
                DatosNuevos = entry.State == EntityState.Deleted
                    ? null
                    : Serializar(ObtenerValores(entry, false)),
                Detalle = cambios.Count > 0 ? Serializar(cambios) : null,
                Origen = "WEB",
                FechaEvento = DateTimeOffset.UtcNow
            });
        }

        if (eventos.Count > 0)
            context.Set<AuditoriaEvento>().AddRange(eventos);
    }

    private static string ObtenerAccion(
        EntityEntry entry,
        string tipo,
        IReadOnlyDictionary<string, object?> cambios)
    {
        if (CambioBool(entry, "Activo", true, false)) return AuditoriaAcciones.Inactivar;
        if (CambioBool(entry, "Activo", false, true)) return AuditoriaAcciones.Restaurar;

        if (tipo == "Evidencia")
        {
            if (entry.State == EntityState.Added) return AuditoriaAcciones.SubirEvidencia;
            if (entry.State == EntityState.Deleted) return AuditoriaAcciones.EliminarEvidencia;
            return AuditoriaAcciones.Editar;
        }

        if (tipo is "KpiSujetoMedicion" or "KpiAsignacion" or "PerfilComponenteKpi")
            return AuditoriaAcciones.Asignar;

        if (tipo == "KpiMeta")
            return AuditoriaAcciones.AsignarMeta;

        if (tipo == "EvaluacionKpi")
        {
            var estado = ValorTexto(entry, "Estado");
            var porEstado = AccionPorEstado(estado);
            if (porEstado is not null) return porEstado;

            if (entry.State == EntityState.Added || ContieneCambioResultado(cambios))
                return AuditoriaAcciones.CapturarResultado;

            return AuditoriaAcciones.Editar;
        }

        if (tipo is "EncuestaRespuesta" or "FormulaValor")
            return AuditoriaAcciones.CapturarResultado;

        if (tipo == "Revision")
        {
            var accion = ValorTexto(entry, "Accion");
            if (Contiene(accion, "Aprob")) return AuditoriaAcciones.Aprobar;
            if (Contiene(accion, "Devol") || Contiene(accion, "Corre"))
                return AuditoriaAcciones.Devolver;
            return AuditoriaAcciones.Editar;
        }

        if (tipo == "EvaluacionConsolidada")
            return AuditoriaAcciones.Consolidar;

        if (tipo == "Periodo")
        {
            var estado = ValorTexto(entry, "Estado");
            if (Contiene(estado, "Cerr")) return AuditoriaAcciones.CerrarPeriodo;
            if (Contiene(estado, "Abiert") || Contiene(estado, "Reab"))
                return AuditoriaAcciones.Reabrir;
        }

        if (tipo is "KpiMetodo" or "FormulaVariable" or "EncuestaPregunta" or "PerfilComponente")
            return entry.State == EntityState.Added
                ? AuditoriaAcciones.Crear
                : AuditoriaAcciones.Configurar;

        return entry.State switch
        {
            EntityState.Added => AuditoriaAcciones.Crear,
            EntityState.Deleted => AuditoriaAcciones.Inactivar,
            _ => AuditoriaAcciones.Editar
        };
    }

    private static string? AccionPorEstado(string? estado)
    {
        if (Contiene(estado, "Borrador")) return AuditoriaAcciones.GuardarBorrador;
        if (Contiene(estado, "Revision") || Contiene(estado, "Revisión"))
            return AuditoriaAcciones.EnviarRevision;
        if (Contiene(estado, "Aprob")) return AuditoriaAcciones.Aprobar;
        if (Contiene(estado, "Devuel") || Contiene(estado, "Correccion") || Contiene(estado, "Corrección"))
            return AuditoriaAcciones.Devolver;
        if (Contiene(estado, "Reab")) return AuditoriaAcciones.Reabrir;
        return null;
    }

    private static bool ContieneCambioResultado(IReadOnlyDictionary<string, object?> cambios)
    {
        var nombres = new[]
        {
            "Resultado","Valor","Cumplimiento","PorcentajeCumplimiento"
        };

        return cambios.Keys.Any(k =>
            nombres.Any(n => k.Contains(n, StringComparison.OrdinalIgnoreCase)));
    }

    private static string ObtenerModulo(string tipo)
    {
        if (tipo is "Direccion" or "Area" or "Empleado" or "NivelOrganizacional"
            or "EmpleadoNivel" or "ObjetivoOrganizacional" or "ComponenteEvaluacion" or "Kpi")
            return "CATALOGOS";

        if (tipo is "KpiMetodo" or "FormulaVariable" or "EncuestaPregunta"
            or "EsquemaEvaluacion" or "PerfilEvaluacion" or "PerfilComponente"
            or "PerfilComponenteKpi" or "KpiObjetivoOrganizacional"
            or "KpiSujetoMedicion" or "KpiAsignacion" or "KpiMeta" or "Periodo")
            return "EVALUACION";

        return "RESULTADOS";
    }

    private static string? ObtenerIdentificador(EntityEntry entry)
    {
        foreach (var nombre in new[]
        {
            "Codigo","Correo","Nombre","EvaluacionKpiId","KpiId",
            "PeriodoId","PerfilEvaluacionId","EmpleadoId","AreaId"
        })
        {
            var p = entry.Properties.FirstOrDefault(x =>
                x.Metadata.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));
            var v = p?.CurrentValue ?? p?.OriginalValue;
            if (v is not null && !EsDefault(v)) return v.ToString();
        }

        var key = entry.Metadata.FindPrimaryKey();
        if (key is null) return null;

        var valores = key.Properties
            .Select(p =>
            {
                var ep = entry.Property(p.Name);
                return (ep.CurrentValue ?? ep.OriginalValue)?.ToString();
            })
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        return valores.Length == 0 ? null : string.Join(":", valores);
    }

    private static Dictionary<string, object?> ObtenerValores(EntityEntry entry, bool original)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        foreach (var p in entry.Properties)
        {
            if (Excluir(p.Metadata.Name)) continue;
            d[p.Metadata.Name] = Normalizar(original ? p.OriginalValue : p.CurrentValue);
        }

        return d;
    }

    private static Dictionary<string, object?> ObtenerCambios(EntityEntry entry)
    {
        var d = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

        if (entry.State == EntityState.Added)
        {
            foreach (var p in entry.Properties)
            {
                if (Excluir(p.Metadata.Name)) continue;
                d[p.Metadata.Name] = new { anterior = (object?)null, nuevo = Normalizar(p.CurrentValue) };
            }
            return d;
        }

        if (entry.State == EntityState.Deleted) return d;

        foreach (var p in entry.Properties)
        {
            if (Excluir(p.Metadata.Name) || !p.IsModified) continue;
            if (Equals(p.OriginalValue, p.CurrentValue)) continue;

            d[p.Metadata.Name] = new
            {
                anterior = Normalizar(p.OriginalValue),
                nuevo = Normalizar(p.CurrentValue)
            };
        }

        return d;
    }

    private static bool Excluir(string nombre)
    {
        if (PropiedadesTecnicas.Contains(nombre)) return true;
        return Sensibles.Any(x => nombre.Contains(x, StringComparison.OrdinalIgnoreCase));
    }

    private static object? Normalizar(object? value) =>
        value is byte[] ? "[binario omitido]" : value;

    private static bool CambioBool(EntityEntry entry, string nombre, bool anterior, bool nuevo)
    {
        var p = entry.Properties.FirstOrDefault(x =>
            x.Metadata.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));

        return entry.State == EntityState.Modified &&
               p is not null &&
               p.IsModified &&
               p.OriginalValue is bool a &&
               p.CurrentValue is bool n &&
               a == anterior &&
               n == nuevo;
    }

    private static string? ValorTexto(EntityEntry entry, string nombre)
    {
        var p = entry.Properties.FirstOrDefault(x =>
            x.Metadata.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));
        return (p?.CurrentValue ?? p?.OriginalValue)?.ToString();
    }

    private static bool Contiene(string? value, string text) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Contains(text, StringComparison.OrdinalIgnoreCase);

    private int? ObtenerUsuarioId()
    {
        var value = _httpContextAccessor.HttpContext?.Items["GestionKPIs.UsuarioId"];

        return value switch
        {
            int id => id,
            long id when id <= int.MaxValue => (int)id,
            _ => null
        };
    }

    private Guid ObtenerTraceId()
    {
        var raw = _httpContextAccessor.HttpContext?.TraceIdentifier;
        return Guid.TryParse(raw, out var id) ? id : Guid.NewGuid();
    }

    private static bool EsDefault(object value) =>
        value switch
        {
            int i => i == 0,
            long l => l == 0,
            Guid g => g == Guid.Empty,
            string s => string.IsNullOrWhiteSpace(s),
            _ => false
        };

    private static string? Serializar(object? value) =>
        value is null ? null : JsonSerializer.Serialize(value, JsonOptions);
}
