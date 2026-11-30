using System.Text.Json;
using System.Text.Json.Serialization;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Auditoria;
using GestionKPIs.Web.Security;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Services.Auditoria;

public sealed class AuditoriaService : IAuditoriaService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false,
            ReferenceHandler = ReferenceHandler.IgnoreCycles
        };

    public AuditoriaService(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _currentUser = currentUser;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task RegistrarAsync(
        string modulo,
        string accion,
        string entidad,
        string? entidadId = null,
        object? datosAnteriores = null,
        object? datosNuevos = null,
        string? detalle = null,
        string origen = "WEB",
        CancellationToken cancellationToken = default)
    {
        await AgregarAsync(
            modulo, accion, entidad, entidadId,
            datosAnteriores, datosNuevos, detalle, origen,
            cancellationToken);

        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task AgregarAsync(
        string modulo,
        string accion,
        string entidad,
        string? entidadId = null,
        object? datosAnteriores = null,
        object? datosNuevos = null,
        string? detalle = null,
        string origen = "WEB",
        CancellationToken cancellationToken = default)
    {
        ValidarTexto(modulo, nameof(modulo), 50);
        ValidarTexto(accion, nameof(accion), 100);
        ValidarTexto(entidad, nameof(entidad), 100);
        ValidarTexto(origen, nameof(origen), 50);

        if (!string.IsNullOrWhiteSpace(entidadId) &&
            entidadId.Trim().Length > 100)
        {
            throw new ArgumentException(
                "EntidadId no puede superar 100 caracteres.",
                nameof(entidadId));
        }

        var usuarioId = await ResolverUsuarioIdAsync(cancellationToken);

        var evento = new AuditoriaEvento
        {
            TraceId = ObtenerTraceId(),
            UsuarioId = usuarioId,
            Modulo = modulo.Trim(),
            Accion = accion.Trim(),
            Entidad = entidad.Trim(),
            EntidadId = NormalizarOpcional(entidadId),
            DatosAnteriores = Serializar(datosAnteriores),
            DatosNuevos = Serializar(datosNuevos),
            Detalle = NormalizarOpcional(detalle),
            Origen = origen.Trim(),
            FechaEvento = DateTimeOffset.UtcNow
        };

        _context.AuditoriaEventos.Add(evento);
    }

    private async Task<int?> ResolverUsuarioIdAsync(
        CancellationToken cancellationToken)
    {
        var objectId = NormalizarOpcional(_currentUser.EntraObjectId);
        var correo = NormalizarOpcional(_currentUser.Email);

        if (objectId is null && correo is null)
            return null;

        return await _context.Usuarios
            .AsNoTracking()
            .Where(x =>
                (objectId != null && x.EntraObjectId == objectId) ||
                (correo != null && x.Correo == correo))
            .Select(x => (int?)x.UsuarioId)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private Guid ObtenerTraceId()
    {
        var raw = _httpContextAccessor.HttpContext?.TraceIdentifier;

        return Guid.TryParse(raw, out var traceId)
            ? traceId
            : Guid.NewGuid();
    }

    private static string? Serializar(object? value)
    {
        if (value is null)
            return null;

        return JsonSerializer.Serialize(value, JsonOptions);
    }

    private static string? NormalizarOpcional(string? value)
    {
        value = value?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static void ValidarTexto(
        string value,
        string nombreParametro,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException(
                $"{nombreParametro} es obligatorio.",
                nombreParametro);

        if (value.Trim().Length > maxLength)
            throw new ArgumentException(
                $"{nombreParametro} no puede superar {maxLength} caracteres.",
                nombreParametro);
    }
}
