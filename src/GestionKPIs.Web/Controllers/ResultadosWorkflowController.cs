using System.Reflection;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ResultadosWorkflowController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ResultadosWorkflowController(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Enviar)]
    public async Task<IActionResult> EnviarIndividual(
        int perfilId,
        int sujetoId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        var perfil =
            await _context.PerfilesEvaluacion
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x =>
                        x.PerfilEvaluacionId == perfilId,
                    cancellationToken);

        if (perfil is null)
            return NotFound();

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.PeriodoId == periodoId,
                cancellationToken);

        if (periodo is null)
            return NotFound();

        if (!periodo.Estado.ToString().Equals(
                "Abierto",
                StringComparison.OrdinalIgnoreCase))
        {
            SetUiMessage(
                "warning",
                "Período cerrado",
                $"El período '{periodo.Nombre}' está cerrado. No es posible enviar resultados a revisión hasta reabrirlo.");

            return RedirectToAction(
                "Configure",
                "Resultados",
                new
                {
                    perfilId,
                    sujetoId,
                    periodoId
                });
        }

        var componenteIds =
            await _context.PerfilesComponentes
                .AsNoTracking()
                .Where(x =>
                    x.PerfilEvaluacionId == perfilId &&
                    x.Activo)
                .Select(x => x.PerfilComponenteId)
                .ToArrayAsync(cancellationToken);

        var query =
            _context.EvaluacionesKPIs
                .Where(x =>
                    componenteIds.Contains(
                        x.PerfilComponenteId) &&
                    x.PeriodoId == periodoId &&
                    x.TipoSujeto ==
                        perfil.TipoSujeto);

        query =
            perfil.TipoSujeto.ToString()
                .Equals(
                    "Area",
                    StringComparison.OrdinalIgnoreCase)
                ? query.Where(
                    x => x.AreaId == sujetoId)
                : query.Where(
                    x => x.EmpleadoId == sujetoId);

        var evaluaciones =
            await query.ToListAsync(
                cancellationToken);

        var candidatas =
            evaluaciones
                .Where(x =>
                    EsEnviable(
                        x.Estado.ToString()))
                .ToList();

        if (candidatas.Count == 0)
        {
            SetUiMessage(
                "warning",
                "Sin resultados para enviar",
                "No hay resultados en Borrador o Devuelto para enviar a revisión.");

            return RedirectToAction(
                "Configure",
                "Resultados",
                new
                {
                    perfilId,
                    sujetoId,
                    periodoId
                });
        }

        var validacionEvidencia =
            await ValidarEvidenciasRequeridasAsync(
                candidatas,
                cancellationToken);

        if (!validacionEvidencia.Ok)
        {
            SetUiMessage(
                "warning",
                "Evidencia requerida",
                validacionEvidencia.Mensaje);

            return RedirectToAction(
                "Configure",
                "Resultados",
                new
                {
                    perfilId,
                    sujetoId,
                    periodoId
                });
        }

        var usuarioId =
            await ObtenerUsuarioActualIdAsync(
                cancellationToken);

        foreach (var evaluacion in candidatas)
        {
            var anterior =
                evaluacion.Estado.ToString();

            var nuevo =
                anterior.Equals(
                    "DevueltoCorreccion",
                    StringComparison.OrdinalIgnoreCase)
                    ||
                anterior.Equals(
                    "Devuelto",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Reenviado"
                    : "EnRevision";

            SetEnumProperty(
                evaluacion,
                "Estado",
                nuevo);

            evaluacion.EnviadoPorUsuarioId =
                usuarioId;

            SetDatePropertyIfExists(
                evaluacion,
                "FechaEnvio",
                DateTimeOffset.UtcNow);

            SetAuditModification(
                evaluacion);
        }

        await _context.SaveChangesAsync(
            cancellationToken);

        SetUiMessage(
            "success",
            "Enviado a revisión",
            $"{candidatas.Count} resultado(s) fueron enviados correctamente.");

        return RedirectToAction(
            "Configure",
            "Resultados",
            new
            {
                perfilId,
                sujetoId,
                periodoId
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Resultado.Enviar)]
    public IActionResult EnviarComunes(
        int perfilId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        SetUiMessage(
            "warning",
            "Envío común deshabilitado",
            "Los resultados comunes se guardan únicamente como borrador. Para enviar a revisión debe completarse la captura del sujeto y utilizar 'Guardar y enviar a revisión'.");

        return RedirectToAction(
            "Configure",
            "ResultadosComunes",
            new
            {
                perfilId,
                periodoId
            });
    }

    private Task<(bool Ok, string Mensaje)>
        ValidarEvidenciasRequeridasAsync(
            IReadOnlyCollection<GestionKPIs.Web.Models.Operacion.EvaluacionKpi> evaluaciones,
            CancellationToken cancellationToken)
    {
        // La evidencia se administra a nivel Área/Empleado + Período desde la Fase C.
        // Los flags históricos del KPI ya no bloquean el envío a revisión.
        return Task.FromResult((true, string.Empty));
    }

    private static bool EvidenciaActiva(
        object evidencia)
    {
        var property =
            evidencia.GetType()
                .GetProperty(
                    "Activo",
                    BindingFlags.Public |
                    BindingFlags.Instance);

        if (property is null)
            return true;

        return property.GetValue(
            evidencia) is not bool activo
            || activo;
    }

    private static bool EsEnviable(
        string estado)
    {
        return estado.Equals(
                   "Borrador",
                   StringComparison.OrdinalIgnoreCase)
               ||
               estado.Equals(
                   "DevueltoCorreccion",
                   StringComparison.OrdinalIgnoreCase)
               ||
               estado.Equals(
                   "Devuelto",
                   StringComparison.OrdinalIgnoreCase);
    }

    private async Task<int>
        ObtenerUsuarioActualIdAsync(
            CancellationToken cancellationToken)
    {
        var entraObjectId =
            _currentUser.EntraObjectId?.Trim();

        var email =
            _currentUser.Email?.Trim();

        var usuarioId =
            await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.Activo)
                .Where(x =>
                    (
                        !string.IsNullOrWhiteSpace(
                            entraObjectId)
                        &&
                        x.EntraObjectId ==
                            entraObjectId
                    )
                    ||
                    (
                        !string.IsNullOrWhiteSpace(
                            email)
                        &&
                        x.Correo ==
                            email
                    ))
                .Select(x =>
                    (int?)x.UsuarioId)
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (usuarioId.HasValue)
            return usuarioId.Value;

        if (!_currentUser.IsDevelopmentUser)
        {
            throw new InvalidOperationException(
                "El usuario autenticado no está registrado o activo en el catálogo de usuarios.");
        }

        var rolAdministrador =
            await _context.Roles
                .AsNoTracking()
                .Where(x =>
                    x.Activo &&
                    x.Codigo ==
                        "ADMINISTRADOR")
                .Select(x =>
                    new
                    {
                        x.RolId
                    })
                .FirstOrDefaultAsync(
                    cancellationToken);

        if (rolAdministrador is null)
        {
            throw new InvalidOperationException(
                "No existe el rol activo ADMINISTRADOR.");
        }

        var usuarioDesarrollo =
            new Usuario
            {
                EntraObjectId =
                    string.IsNullOrWhiteSpace(
                        entraObjectId)
                        ? "DEV-ADMIN"
                        : entraObjectId,

                Correo =
                    string.IsNullOrWhiteSpace(
                        email)
                        ? "dev.admin@localhost"
                        : email,

                Nombre =
                    string.IsNullOrWhiteSpace(
                        _currentUser.DisplayName)
                        ? "Administrador Desarrollo"
                        : _currentUser.DisplayName,

                RolId =
                    rolAdministrador.RolId,

                Activo =
                    true
            };

        SetDatePropertyIfExists(
            usuarioDesarrollo,
            "FechaCreacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            usuarioDesarrollo,
            "UsuarioCreacion",
            "DEV-BOOTSTRAP");

        _context.Usuarios.Add(
            usuarioDesarrollo);

        try
        {
            await _context.SaveChangesAsync(
                cancellationToken);

            return usuarioDesarrollo.UsuarioId;
        }
        catch (DbUpdateException)
        {
            _context.Entry(
                    usuarioDesarrollo)
                .State =
                EntityState.Detached;

            var existente =
                await _context.Usuarios
                    .AsNoTracking()
                    .Where(x =>
                        x.Activo &&
                        (
                            x.EntraObjectId ==
                                usuarioDesarrollo.EntraObjectId
                            ||
                            x.Correo ==
                                usuarioDesarrollo.Correo
                        ))
                    .Select(x =>
                        (int?)x.UsuarioId)
                    .FirstOrDefaultAsync(
                        cancellationToken);

            if (existente.HasValue)
                return existente.Value;

            throw;
        }
    }

    private void SetAuditModification(
        object entity)
    {
        SetDatePropertyIfExists(
            entity,
            "FechaModificacion",
            DateTimeOffset.UtcNow);

        SetPropertyIfExists(
            entity,
            "UsuarioModificacion",
            _currentUser.AuditUser);
    }

    private static void SetEnumProperty(
        object entity,
        string propertyName,
        string enumValue)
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

        var targetType =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (!targetType.IsEnum)
            return;

        var parsed =
            Enum.Parse(
                targetType,
                enumValue,
                ignoreCase: true);

        property.SetValue(
            entity,
            parsed);
    }

    private static void SetDatePropertyIfExists(
        object entity,
        string propertyName,
        DateTimeOffset value)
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

        var target =
            Nullable.GetUnderlyingType(
                property.PropertyType)
            ??
            property.PropertyType;

        if (target ==
            typeof(DateTimeOffset))
        {
            property.SetValue(
                entity,
                value);
        }
        else if (target ==
                 typeof(DateTime))
        {
            property.SetValue(
                entity,
                value.UtcDateTime);
        }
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

        property.SetValue(
            entity,
            value);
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
}
