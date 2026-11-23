using System.Data;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.ViewModels.EvidenciasEvaluacion;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class EvidenciasEvaluacionController : Controller
{
    private const long MaxFileBytes = 15L * 1024L * 1024L;

    private static readonly HashSet<string> ExtensionesPermitidas =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".png", ".jpg", ".jpeg", ".webp",
            ".xlsx", ".xls", ".csv",
            ".docx", ".doc", ".pptx", ".ppt", ".txt"
        };

    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IUserScopeService _userScope;

    public EvidenciasEvaluacionController(
        ApplicationDbContext context,
        ICurrentUserService currentUser,
        IUserScopeService userScope)
    {
        _context = context;
        _currentUser = currentUser;
        _userScope = userScope;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Evidencia.Ver)]
    public async Task<IActionResult> Area(
        int areaId,
        int periodoId,
        bool soloLectura = false,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanAccessAreaAsync(areaId, cancellationToken)) return Forbid();

        var area = await _context.Areas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AreaId == areaId, cancellationToken);

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (area is null || periodo is null)
            return NotFound();

        return View("Manage", new EvidenciaEvaluacionManageViewModel
        {
            TipoAlcance = "Area",
            SujetoId = area.AreaId,
            SujetoCodigo = area.Codigo,
            SujetoNombre = area.Nombre,
            AreaNombre = area.Nombre,
            PeriodoId = periodo.PeriodoId,
            PeriodoNombre = periodo.Nombre,
            EstadoPeriodo = periodo.Estado.ToString(),
            SoloLectura = soloLectura,
            ReturnUrl = LocalReturnUrl(returnUrl),
            Evidencias = await CargarEvidenciasAsync(
                "Area", area.AreaId, periodo.PeriodoId, cancellationToken)
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Evidencia.Ver)]
    public async Task<IActionResult> Empleado(
        int empleadoId,
        int periodoId,
        bool soloLectura = false,
        string? returnUrl = null,
        CancellationToken cancellationToken = default)
    {
        if (!await _userScope.CanEvaluateEmployeeAsync(empleadoId, periodoId, cancellationToken)) return Forbid();

        var empleado = await _context.Empleados
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EmpleadoId == empleadoId, cancellationToken);

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        if (empleado is null || periodo is null)
            return NotFound();

        string? areaNombre = null;
        if (empleado.AreaId.HasValue)
        {
            areaNombre = await _context.Areas
                .AsNoTracking()
                .Where(x => x.AreaId == empleado.AreaId.Value)
                .Select(x => x.Nombre)
                .FirstOrDefaultAsync(cancellationToken);
        }

        return View("Manage", new EvidenciaEvaluacionManageViewModel
        {
            TipoAlcance = "Empleado",
            SujetoId = empleado.EmpleadoId,
            SujetoCodigo = empleado.Codigo,
            SujetoNombre = empleado.NombreCompleto,
            AreaNombre = areaNombre,
            PeriodoId = periodo.PeriodoId,
            PeriodoNombre = periodo.Nombre,
            EstadoPeriodo = periodo.Estado.ToString(),
            SoloLectura = soloLectura,
            ReturnUrl = LocalReturnUrl(returnUrl),
            Evidencias = await CargarEvidenciasAsync(
                "Empleado", empleado.EmpleadoId, periodo.PeriodoId, cancellationToken)
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Evidencia.Ver)]
    public async Task<IActionResult> Revision(
        int id,
        CancellationToken cancellationToken = default)
    {
        var evaluacion = await _context.EvaluacionesKPIs
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.EvaluacionKpiId == id, cancellationToken);

        if (evaluacion is null)
            return NotFound();

        if (evaluacion.EmpleadoId.HasValue && !await _userScope.CanEvaluateEmployeeAsync(evaluacion.EmpleadoId.Value, evaluacion.PeriodoId, cancellationToken)) return Forbid();
        if (evaluacion.AreaId.HasValue && !await _userScope.CanAccessAreaAsync(evaluacion.AreaId.Value, cancellationToken)) return Forbid();

        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == evaluacion.PeriodoId, cancellationToken);

        if (periodo is null)
            return NotFound();

        var model = new EvidenciaEvaluacionRevisionViewModel
        {
            EvaluacionKpiId = evaluacion.EvaluacionKpiId,
            PeriodoId = periodo.PeriodoId,
            PeriodoNombre = periodo.Nombre
        };

        if (evaluacion.EmpleadoId.HasValue)
        {
            var empleado = await _context.Empleados
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.EmpleadoId == evaluacion.EmpleadoId.Value,
                    cancellationToken);

            if (empleado is null)
                return NotFound();

            model.SujetoCodigo = empleado.Codigo;
            model.SujetoNombre = empleado.NombreCompleto;
            model.EvidenciasEmpleado = await CargarEvidenciasAsync(
                "Empleado", empleado.EmpleadoId, periodo.PeriodoId, cancellationToken);

            if (empleado.AreaId.HasValue)
            {
                var area = await _context.Areas
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.AreaId == empleado.AreaId.Value, cancellationToken);

                if (area is not null)
                {
                    model.AreaNombre = area.Nombre;
                    model.EvidenciasArea = await CargarEvidenciasAsync(
                        "Area", area.AreaId, periodo.PeriodoId, cancellationToken);
                }
            }
        }
        else if (evaluacion.AreaId.HasValue)
        {
            var area = await _context.Areas
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.AreaId == evaluacion.AreaId.Value, cancellationToken);

            if (area is null)
                return NotFound();

            model.SujetoCodigo = area.Codigo;
            model.SujetoNombre = area.Nombre;
            model.AreaNombre = area.Nombre;
            model.EvidenciasArea = await CargarEvidenciasAsync(
                "Area", area.AreaId, periodo.PeriodoId, cancellationToken);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Evidencia.Subir)]
    public Task<IActionResult> SubirArea(
        int areaId,
        int periodoId,
        IFormFile? archivo,
        string? descripcion,
        string? returnUrl,
        CancellationToken cancellationToken = default) =>
        SubirAsync("Area", areaId, periodoId, archivo, descripcion, returnUrl, cancellationToken);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Evidencia.Subir)]
    public Task<IActionResult> SubirEmpleado(
        int empleadoId,
        int periodoId,
        IFormFile? archivo,
        string? descripcion,
        string? returnUrl,
        CancellationToken cancellationToken = default) =>
        SubirAsync("Empleado", empleadoId, periodoId, archivo, descripcion, returnUrl, cancellationToken);

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Evidencia.Ver)]
    public async Task<IActionResult> Descargar(
        long id,
        CancellationToken cancellationToken = default)
    {
        var connection = _context.Database.GetDbConnection();
        var closeAfter = connection.State != ConnectionState.Open;

        if (closeAfter)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT NombreArchivo, MimeType, Contenido
                FROM kpi.EvidenciasEvaluacion
                WHERE EvidenciaEvaluacionId = @Id
                  AND Activo = 1;
                """;

            AddParameter(command, "@Id", id);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return NotFound();

            var nombre = reader.GetString(0);
            var mime = reader.GetString(1);
            var bytes = (byte[])reader.GetValue(2);

            return File(bytes, mime, nombre);
        }
        finally
        {
            if (closeAfter)
                await connection.CloseAsync();
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Evidencia.Inactivar)]
    public async Task<IActionResult> Eliminar(
        long id,
        string tipoAlcance,
        int sujetoId,
        int periodoId,
        string? returnUrl,
        CancellationToken cancellationToken = default)
    {
        if (!await PeriodoAbiertoAsync(periodoId, cancellationToken))
        {
            SetUiMessage("warning", "Período cerrado", "No es posible eliminar evidencias de un período cerrado.");
            return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
        }

        var connection = _context.Database.GetDbConnection();
        var closeAfter = connection.State != ConnectionState.Open;
        if (closeAfter)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = string.Equals(tipoAlcance, "Area", StringComparison.OrdinalIgnoreCase)
                ?
                """
                UPDATE kpi.EvidenciasEvaluacion
                SET Activo = 0,
                    FechaInactivacion = @Fecha,
                    UsuarioInactivacion = @Usuario
                WHERE EvidenciaEvaluacionId = @Id
                  AND PeriodoId = @PeriodoId
                  AND TipoAlcance = 'Area'
                  AND AreaId = @SujetoId
                  AND Activo = 1;
                """
                :
                """
                UPDATE kpi.EvidenciasEvaluacion
                SET Activo = 0,
                    FechaInactivacion = @Fecha,
                    UsuarioInactivacion = @Usuario
                WHERE EvidenciaEvaluacionId = @Id
                  AND PeriodoId = @PeriodoId
                  AND TipoAlcance = 'Empleado'
                  AND EmpleadoId = @SujetoId
                  AND Activo = 1;
                """;

            AddParameter(command, "@Fecha", DateTimeOffset.UtcNow);
            AddParameter(command, "@Usuario", _currentUser.AuditUser);
            AddParameter(command, "@Id", id);
            AddParameter(command, "@PeriodoId", periodoId);
            AddParameter(command, "@SujetoId", sujetoId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (closeAfter)
                await connection.CloseAsync();
        }

        SetUiMessage("success", "Evidencia eliminada", "La evidencia fue eliminada correctamente.");
        return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
    }

    private async Task<IActionResult> SubirAsync(
        string tipoAlcance,
        int sujetoId,
        int periodoId,
        IFormFile? archivo,
        string? descripcion,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var acceso = tipoAlcance == "Area"
            ? await _userScope.CanAccessAreaAsync(sujetoId, cancellationToken)
            : await _userScope.CanEvaluateEmployeeAsync(sujetoId, periodoId, cancellationToken);
        if (!acceso) return Forbid();

        if (!await PeriodoAbiertoAsync(periodoId, cancellationToken))
        {
            SetUiMessage("warning", "Período cerrado", "No es posible cargar evidencias en un período cerrado.");
            return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
        }

        if (archivo is null || archivo.Length <= 0)
        {
            SetUiMessage("warning", "Archivo requerido", "Seleccione un archivo de evidencia.");
            return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
        }

        if (archivo.Length > MaxFileBytes)
        {
            SetUiMessage("warning", "Archivo demasiado grande", "Cada evidencia puede tener un tamaño máximo de 15 MB.");
            return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
        }

        var nombre = Path.GetFileName(archivo.FileName);
        var extension = Path.GetExtension(nombre);
        if (!ExtensionesPermitidas.Contains(extension))
        {
            SetUiMessage("warning", "Formato no permitido", "Utilice PDF, imagen, Excel, Word, PowerPoint, CSV o TXT.");
            return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
        }

        if (tipoAlcance == "Area")
        {
            if (!await _context.Areas.AsNoTracking().AnyAsync(x => x.AreaId == sujetoId, cancellationToken))
                return NotFound();
        }
        else
        {
            if (!await _context.Empleados.AsNoTracking().AnyAsync(x => x.EmpleadoId == sujetoId, cancellationToken))
                return NotFound();
        }

        byte[] contenido;
        await using (var memory = new MemoryStream())
        {
            await archivo.CopyToAsync(memory, cancellationToken);
            contenido = memory.ToArray();
        }

        var connection = _context.Database.GetDbConnection();
        var closeAfter = connection.State != ConnectionState.Open;
        if (closeAfter)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                INSERT INTO kpi.EvidenciasEvaluacion
                (
                    PeriodoId, TipoAlcance, AreaId, EmpleadoId,
                    NombreArchivo, MimeType, TamanoBytes, Contenido,
                    Descripcion, Activo, FechaCreacion, UsuarioCreacion
                )
                VALUES
                (
                    @PeriodoId, @TipoAlcance, @AreaId, @EmpleadoId,
                    @NombreArchivo, @MimeType, @TamanoBytes, @Contenido,
                    @Descripcion, 1, @FechaCreacion, @UsuarioCreacion
                );
                """;

            AddParameter(command, "@PeriodoId", periodoId);
            AddParameter(command, "@TipoAlcance", tipoAlcance);
            AddParameter(command, "@AreaId", tipoAlcance == "Area" ? sujetoId : DBNull.Value);
            AddParameter(command, "@EmpleadoId", tipoAlcance == "Empleado" ? sujetoId : DBNull.Value);
            AddParameter(command, "@NombreArchivo", nombre);
            AddParameter(command, "@MimeType", string.IsNullOrWhiteSpace(archivo.ContentType) ? "application/octet-stream" : archivo.ContentType);
            AddParameter(command, "@TamanoBytes", archivo.Length);
            AddParameter(command, "@Contenido", contenido, DbType.Binary);
            AddParameter(command, "@Descripcion", string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion.Trim());
            AddParameter(command, "@FechaCreacion", DateTimeOffset.UtcNow);
            AddParameter(command, "@UsuarioCreacion", _currentUser.AuditUser);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (closeAfter)
                await connection.CloseAsync();
        }

        SetUiMessage("success", "Evidencia cargada", $"El archivo \"{nombre}\" fue agregado a la evaluación.");
        return RedirectManage(tipoAlcance, sujetoId, periodoId, returnUrl);
    }

    private async Task<List<EvidenciaEvaluacionItemViewModel>> CargarEvidenciasAsync(
        string tipoAlcance,
        int sujetoId,
        int periodoId,
        CancellationToken cancellationToken)
    {
        var result = new List<EvidenciaEvaluacionItemViewModel>();
        var connection = _context.Database.GetDbConnection();
        var closeAfter = connection.State != ConnectionState.Open;

        if (closeAfter)
            await connection.OpenAsync(cancellationToken);

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = tipoAlcance == "Area"
                ?
                """
                SELECT EvidenciaEvaluacionId, NombreArchivo, MimeType, TamanoBytes,
                       Descripcion, FechaCreacion, UsuarioCreacion
                FROM kpi.EvidenciasEvaluacion
                WHERE PeriodoId = @PeriodoId
                  AND TipoAlcance = 'Area'
                  AND AreaId = @SujetoId
                  AND Activo = 1
                ORDER BY FechaCreacion DESC, EvidenciaEvaluacionId DESC;
                """
                :
                """
                SELECT EvidenciaEvaluacionId, NombreArchivo, MimeType, TamanoBytes,
                       Descripcion, FechaCreacion, UsuarioCreacion
                FROM kpi.EvidenciasEvaluacion
                WHERE PeriodoId = @PeriodoId
                  AND TipoAlcance = 'Empleado'
                  AND EmpleadoId = @SujetoId
                  AND Activo = 1
                ORDER BY FechaCreacion DESC, EvidenciaEvaluacionId DESC;
                """;

            AddParameter(command, "@PeriodoId", periodoId);
            AddParameter(command, "@SujetoId", sujetoId);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                result.Add(new EvidenciaEvaluacionItemViewModel
                {
                    EvidenciaEvaluacionId = reader.GetInt64(0),
                    NombreArchivo = reader.GetString(1),
                    MimeType = reader.GetString(2),
                    TamanoBytes = reader.GetInt64(3),
                    Descripcion = reader.IsDBNull(4) ? null : reader.GetString(4),
                    FechaCreacion = reader.GetFieldValue<DateTimeOffset>(5),
                    UsuarioCreacion = reader.IsDBNull(6) ? null : reader.GetString(6)
                });
            }
        }
        finally
        {
            if (closeAfter)
                await connection.CloseAsync();
        }

        return result;
    }

    private async Task<bool> PeriodoAbiertoAsync(
        int periodoId,
        CancellationToken cancellationToken)
    {
        var periodo = await _context.Periodos
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PeriodoId == periodoId, cancellationToken);

        return periodo is not null &&
               string.Equals(
                   periodo.Estado.ToString(),
                   "Abierto",
                   StringComparison.OrdinalIgnoreCase);
    }

    private IActionResult RedirectManage(
        string tipoAlcance,
        int sujetoId,
        int periodoId,
        string? returnUrl)
    {
        var safeReturnUrl = LocalReturnUrl(returnUrl);

        if (string.Equals(tipoAlcance, "Area", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(Area), new
            {
                areaId = sujetoId,
                periodoId,
                returnUrl = safeReturnUrl
            });
        }

        return RedirectToAction(nameof(Empleado), new
        {
            empleadoId = sujetoId,
            periodoId,
            returnUrl = safeReturnUrl
        });
    }

    private string? LocalReturnUrl(string? returnUrl) =>
        !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : null;

    private static void AddParameter(
        System.Data.Common.DbCommand command,
        string name,
        object? value,
        DbType? dbType = null)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        if (dbType.HasValue)
            parameter.DbType = dbType.Value;
        command.Parameters.Add(parameter);
    }

    private void SetUiMessage(string type, string title, string text)
    {
        TempData["UiMessage.Type"] = type;
        TempData["UiMessage.Title"] = title;
        TempData["UiMessage.Text"] = text;
    }
}
