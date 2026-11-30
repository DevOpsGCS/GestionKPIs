using System.Text.Json;
using GestionKPIs.Web.Models.Auditoria;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Services.Auditoria;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace GestionKPIs.Web.Security;

/// <summary>
/// Auditoría automática de entidades sensibles de Seguridad.
/// No modifica controladores ni lógica funcional.
/// </summary>
public sealed class SeguridadAuditoriaSaveChangesInterceptor
    : SaveChangesInterceptor
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            WriteIndented = false
        };

    private static readonly HashSet<string> PropiedadesTecnicas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "RowVersion",
            "FechaCreacion",
            "UsuarioCreacion",
            "FechaModificacion",
            "UsuarioModificacion",
            "FechaUltimoAcceso"
        };

    public SeguridadAuditoriaSaveChangesInterceptor(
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
        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }

    private void AgregarEventos(
        DbContext? context)
    {
        if (context is null)
            return;

        // Evita auditar la propia tabla de auditoría.
        if (context.ChangeTracker
            .Entries<AuditoriaEvento>()
            .Any(x => x.State == EntityState.Added))
        {
            // No retornamos: puede existir un evento de auditoría junto a
            // otros cambios funcionales. Solo excluimos AuditoriaEvento abajo.
        }

        var traceId =
            ObtenerTraceId();

        var usuarioId =
            ObtenerUsuarioId();

        var nuevosEventos =
            new List<AuditoriaEvento>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditoriaEvento)
                continue;

            if (entry.State is not (
                    EntityState.Added or
                    EntityState.Modified or
                    EntityState.Deleted))
            {
                continue;
            }

            var evento =
                CrearEvento(
                    entry,
                    traceId,
                    usuarioId);

            if (evento is not null)
                nuevosEventos.Add(evento);
        }

        if (nuevosEventos.Count > 0)
        {
            context.Set<AuditoriaEvento>()
                .AddRange(nuevosEventos);
        }
    }

    private AuditoriaEvento? CrearEvento(
        EntityEntry entry,
        Guid traceId,
        int? usuarioId)
    {
        return entry.Entity switch
        {
            Usuario =>
                CrearUsuario(
                    entry,
                    traceId,
                    usuarioId),

            Rol =>
                CrearRol(
                    entry,
                    traceId,
                    usuarioId),

            RolPermiso =>
                CrearRolPermiso(
                    entry,
                    traceId,
                    usuarioId),

            UsuarioAlcance =>
                CrearUsuarioAlcance(
                    entry,
                    traceId,
                    usuarioId),

            _ =>
                null
        };
    }

    private AuditoriaEvento? CrearUsuario(
        EntityEntry entry,
        Guid traceId,
        int? usuarioId)
    {
        var cambios =
            ObtenerCambiosSignificativos(
                entry);

        if (entry.State == EntityState.Modified &&
            cambios.Count == 0)
        {
            // Evita registrar actualizaciones exclusivas de FechaUltimoAcceso
            // o campos técnicos.
            return null;
        }

        var accion =
            AuditoriaAcciones.Editar;

        if (entry.State == EntityState.Added)
        {
            accion =
                AuditoriaAcciones.Crear;
        }
        else if (CambioBooleano(
                     entry,
                     nameof(Usuario.Activo),
                     true,
                     false))
        {
            accion =
                AuditoriaAcciones.Inactivar;
        }
        else if (CambioBooleano(
                     entry,
                     nameof(Usuario.Activo),
                     false,
                     true))
        {
            accion =
                AuditoriaAcciones.Restaurar;
        }
        else if (cambios.Keys.All(x =>
                     x.Equals(
                         nameof(Usuario.AlcanceGlobal),
                         StringComparison.OrdinalIgnoreCase)))
        {
            accion =
                AuditoriaAcciones.CambiarAlcance;
        }

        return NuevoEvento(
            traceId,
            usuarioId,
            "SEGURIDAD",
            accion,
            "Usuarios",
            ObtenerClaveUsuario(entry),
            entry.State == EntityState.Added
                ? null
                : ObtenerValoresAnteriores(entry),
            entry.State == EntityState.Deleted
                ? null
                : ObtenerValoresActuales(entry),
            cambios.Count > 0
                ? Serializar(cambios)
                : null);
    }

    private AuditoriaEvento? CrearRol(
        EntityEntry entry,
        Guid traceId,
        int? usuarioId)
    {
        var cambios =
            ObtenerCambiosSignificativos(
                entry);

        if (entry.State == EntityState.Modified &&
            cambios.Count == 0)
        {
            return null;
        }

        var accion =
            entry.State == EntityState.Added
                ? AuditoriaAcciones.Crear
                : AuditoriaAcciones.Editar;

        if (CambioBooleano(
                entry,
                nameof(Rol.Activo),
                true,
                false))
        {
            accion =
                AuditoriaAcciones.Inactivar;
        }
        else if (CambioBooleano(
                     entry,
                     nameof(Rol.Activo),
                     false,
                     true))
        {
            accion =
                AuditoriaAcciones.Restaurar;
        }

        return NuevoEvento(
            traceId,
            usuarioId,
            "SEGURIDAD",
            accion,
            "Roles",
            ObtenerClaveRol(entry),
            entry.State == EntityState.Added
                ? null
                : ObtenerValoresAnteriores(entry),
            entry.State == EntityState.Deleted
                ? null
                : ObtenerValoresActuales(entry),
            cambios.Count > 0
                ? Serializar(cambios)
                : null);
    }

    private AuditoriaEvento? CrearRolPermiso(
        EntityEntry entry,
        Guid traceId,
        int? usuarioId)
    {
        if (entry.State == EntityState.Modified &&
            !entry.Property(nameof(RolPermiso.Activo)).IsModified)
        {
            return null;
        }

        return NuevoEvento(
            traceId,
            usuarioId,
            "SEGURIDAD",
            AuditoriaAcciones.CambiarPermisos,
            "RolesPermisos",
            $"{ValorActual(entry, nameof(RolPermiso.RolId))}:{ValorActual(entry, nameof(RolPermiso.PermisoId))}",
            entry.State == EntityState.Added
                ? null
                : ObtenerValoresAnteriores(entry),
            entry.State == EntityState.Deleted
                ? null
                : ObtenerValoresActuales(entry),
            "Cambio en la matriz de permisos.");
    }

    private AuditoriaEvento? CrearUsuarioAlcance(
        EntityEntry entry,
        Guid traceId,
        int? usuarioId)
    {
        var cambios =
            ObtenerCambiosSignificativos(
                entry);

        if (entry.State == EntityState.Modified &&
            cambios.Count == 0)
        {
            return null;
        }

        return NuevoEvento(
            traceId,
            usuarioId,
            "SEGURIDAD",
            AuditoriaAcciones.CambiarAlcance,
            "UsuariosAlcances",
            $"{ValorActual(entry, nameof(UsuarioAlcance.UsuarioId))}:{ValorActual(entry, nameof(UsuarioAlcance.DireccionId))}:{ValorActual(entry, nameof(UsuarioAlcance.AreaId))}",
            entry.State == EntityState.Added
                ? null
                : ObtenerValoresAnteriores(entry),
            entry.State == EntityState.Deleted
                ? null
                : ObtenerValoresActuales(entry),
            cambios.Count > 0
                ? Serializar(cambios)
                : "Cambio de alcance del usuario.");
    }

    private AuditoriaEvento NuevoEvento(
        Guid traceId,
        int? usuarioId,
        string modulo,
        string accion,
        string entidad,
        string? entidadId,
        object? anteriores,
        object? nuevos,
        string? detalle)
    {
        return new AuditoriaEvento
        {
            TraceId = traceId,
            UsuarioId = usuarioId,
            Modulo = modulo,
            Accion = accion,
            Entidad = entidad,
            EntidadId = entidadId,
            DatosAnteriores = Serializar(anteriores),
            DatosNuevos = Serializar(nuevos),
            Detalle = detalle,
            Origen = "WEB",
            FechaEvento = DateTimeOffset.UtcNow
        };
    }

    private Dictionary<string, object?> ObtenerValoresActuales(
        EntityEntry entry)
    {
        return entry.Properties
            .Where(x =>
                !PropiedadesTecnicas.Contains(
                    x.Metadata.Name))
            .ToDictionary(
                x => x.Metadata.Name,
                x => NormalizarValor(x.CurrentValue));
    }

    private Dictionary<string, object?> ObtenerValoresAnteriores(
        EntityEntry entry)
    {
        return entry.Properties
            .Where(x =>
                !PropiedadesTecnicas.Contains(
                    x.Metadata.Name))
            .ToDictionary(
                x => x.Metadata.Name,
                x => NormalizarValor(x.OriginalValue));
    }

    private Dictionary<string, object?> ObtenerCambiosSignificativos(
        EntityEntry entry)
    {
        var resultado =
            new Dictionary<string, object?>(
                StringComparer.OrdinalIgnoreCase);

        foreach (var property in entry.Properties)
        {
            var nombre =
                property.Metadata.Name;

            if (PropiedadesTecnicas.Contains(nombre))
                continue;

            if (entry.State == EntityState.Added)
            {
                resultado[nombre] =
                    new
                    {
                        anterior = (object?)null,
                        nuevo = NormalizarValor(property.CurrentValue)
                    };

                continue;
            }

            if (!property.IsModified)
                continue;

            if (Equals(
                    property.OriginalValue,
                    property.CurrentValue))
            {
                continue;
            }

            resultado[nombre] =
                new
                {
                    anterior =
                        NormalizarValor(
                            property.OriginalValue),

                    nuevo =
                        NormalizarValor(
                            property.CurrentValue)
                };
        }

        return resultado;
    }

    private static object? NormalizarValor(
        object? value)
    {
        return value switch
        {
            byte[] =>
                "[rowversion]",

            _ =>
                value
        };
    }

    private static bool CambioBooleano(
        EntityEntry entry,
        string propertyName,
        bool anterior,
        bool nuevo)
    {
        if (entry.State != EntityState.Modified)
            return false;

        var property =
            entry.Property(propertyName);

        return property.IsModified &&
               property.OriginalValue is bool oldValue &&
               property.CurrentValue is bool newValue &&
               oldValue == anterior &&
               newValue == nuevo;
    }

    private static object? ValorActual(
        EntityEntry entry,
        string propertyName)
    {
        return entry.Property(propertyName)
            .CurrentValue;
    }

    private static string? ObtenerClaveUsuario(
        EntityEntry entry)
    {
        var correo =
            ValorActual(
                entry,
                nameof(Usuario.Correo))?
                .ToString();

        return string.IsNullOrWhiteSpace(correo)
            ? ValorActual(
                    entry,
                    nameof(Usuario.UsuarioId))?
                .ToString()
            : correo;
    }

    private static string? ObtenerClaveRol(
        EntityEntry entry)
    {
        var codigo =
            ValorActual(
                entry,
                nameof(Rol.Codigo))?
                .ToString();

        return string.IsNullOrWhiteSpace(codigo)
            ? ValorActual(
                    entry,
                    nameof(Rol.RolId))?
                .ToString()
            : codigo;
    }

    private int? ObtenerUsuarioId()
    {
        var value =
            _httpContextAccessor
                .HttpContext?
                .Items["GestionKPIs.UsuarioId"];

        return value switch
        {
            int id => id,
            long id when id <= int.MaxValue => (int)id,
            _ => null
        };
    }

    private Guid ObtenerTraceId()
    {
        var raw =
            _httpContextAccessor
                .HttpContext?
                .TraceIdentifier;

        return Guid.TryParse(
            raw,
            out var traceId)
                ? traceId
                : Guid.NewGuid();
    }

    private static string? Serializar(
        object? value)
    {
        if (value is null)
            return null;

        return JsonSerializer.Serialize(
            value,
            JsonOptions);
    }
}
