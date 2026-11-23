using System.Data;
using System.Data.Common;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.ViewModels.Perspectivas;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class PerspectivasController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public PerspectivasController(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Listar)]
    public async Task<IActionResult> Index(string? q, string estado = "activos", int page = 1, CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        estado = NormalizarEstado(estado);
        var rows = await LeerPerspectivasAsync(cancellationToken);
        IEnumerable<PerspectivaRow> query = rows;

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(x => x.Codigo.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                                     x.Nombre.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                                     (x.Descripcion?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        query = estado switch
        {
            "inactivos" => query.Where(x => !x.Activo),
            "todos" => query,
            _ => query.Where(x => x.Activo)
        };

        var filtered = query.OrderBy(x => x.Codigo).ThenBy(x => x.Nombre).ToList();
        var total = filtered.Count;
        var paginas = total == 0 ? 0 : (int)Math.Ceiling(total / (double)PageSize);
        if (paginas > 0 && page > paginas) page = paginas;

        return View(new PerspectivaIndexViewModel
        {
            Items = filtered.Skip((page - 1) * PageSize).Take(PageSize).Select(ToListItem).ToList(),
            Busqueda = q ?? string.Empty,
            Estado = estado,
            PaginaActual = page,
            TamanoPagina = PageSize,
            TotalPaginas = paginas,
            TotalRegistros = total
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Listar)]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var item = (await LeerPerspectivasAsync(cancellationToken)).FirstOrDefault(x => x.PerspectivaId == id);
        if (item is null) return NotFound();
        var totalObjetivos = await ScalarIntAsync("SELECT COUNT(1) FROM [kpi].[ObjetivosEstrategicos] WHERE [PerspectivaId] = @id", cancellationToken, ("@id", id));
        return View(new PerspectivaDetailsViewModel
        {
            PerspectivaId = item.PerspectivaId, Codigo = item.Codigo, Nombre = item.Nombre,
            Descripcion = item.Descripcion, Activo = item.Activo, TotalObjetivos = totalObjetivos,
            FechaCreacion = item.FechaCreacion, UsuarioCreacion = item.UsuarioCreacion,
            FechaModificacion = item.FechaModificacion, UsuarioModificacion = item.UsuarioModificacion
        });
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Crear)]
    public IActionResult Create() => View(new PerspectivaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Crear)]
    public async Task<IActionResult> Create(PerspectivaFormViewModel model, CancellationToken cancellationToken = default)
    {
        Normalize(model);
        await ValidarDuplicadosAsync(model, null, cancellationToken);
        if (!ModelState.IsValid) return View(model);

        await ExecuteAsync(@"INSERT INTO [kpi].[Perspectivas]
            ([Codigo],[Nombre],[Descripcion],[Activo],[FechaCreacion],[UsuarioCreacion])
            VALUES (@codigo,@nombre,@descripcion,1,@fecha,@usuario)", cancellationToken,
            ("@codigo", model.Codigo), ("@nombre", model.Nombre), ("@descripcion", model.Descripcion),
            ("@fecha", DateTimeOffset.UtcNow), ("@usuario", _currentUser.AuditUser));

        SetUiMessage("success", "Perspectiva creada", $"La perspectiva \"{model.Nombre}\" fue creada correctamente.");
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Editar)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var item = (await LeerPerspectivasAsync(cancellationToken)).FirstOrDefault(x => x.PerspectivaId == id);
        if (item is null) return NotFound();
        if (!item.Activo)
        {
            SetUiMessage("error", "Edición no permitida", $"La perspectiva \"{item.Nombre}\" está inactiva y no puede editarse.");
            return RedirectToAction(nameof(Index), new { estado = "inactivos" });
        }
        return View(new PerspectivaFormViewModel
        {
            PerspectivaId = item.PerspectivaId, Codigo = item.Codigo, Nombre = item.Nombre,
            Descripcion = item.Descripcion, RowVersion = Convert.ToBase64String(item.RowVersion)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perspectiva.Editar)]
    public async Task<IActionResult> Edit(int id, PerspectivaFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (id != model.PerspectivaId) return BadRequest();
        Normalize(model);
        if (string.IsNullOrWhiteSpace(model.RowVersion)) ModelState.AddModelError(string.Empty, "No se recibió la versión del registro. Vuelva a cargar la pantalla.");
        await ValidarDuplicadosAsync(model, id, cancellationToken);
        if (!ModelState.IsValid) return View(model);

        byte[] rowVersion;
        try { rowVersion = Convert.FromBase64String(model.RowVersion!); }
        catch { ModelState.AddModelError(string.Empty, "La versión del registro no es válida. Vuelva a cargar la pantalla."); return View(model); }

        var affected = await ExecuteAsync(@"UPDATE [kpi].[Perspectivas]
            SET [Codigo]=@codigo,[Nombre]=@nombre,[Descripcion]=@descripcion,
                [FechaModificacion]=@fecha,[UsuarioModificacion]=@usuario
            WHERE [PerspectivaId]=@id AND [RowVersion]=@rowVersion AND [Activo]=1", cancellationToken,
            ("@codigo", model.Codigo), ("@nombre", model.Nombre), ("@descripcion", model.Descripcion),
            ("@fecha", DateTimeOffset.UtcNow), ("@usuario", _currentUser.AuditUser), ("@id", id), ("@rowVersion", rowVersion));

        if (affected == 0)
        {
            ModelState.AddModelError(string.Empty, "La perspectiva fue modificada por otro usuario o ya no está activa. Vuelva a cargar la pantalla.");
            return View(model);
        }

        SetUiMessage("success", "Perspectiva actualizada", $"La perspectiva \"{model.Nombre}\" fue actualizada correctamente.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.Perspectiva.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(int id, string rowVersion, string? returnEstado, string? returnQ, int returnPage = 1, CancellationToken cancellationToken = default)
    {
        var item = (await LeerPerspectivasAsync(cancellationToken)).FirstOrDefault(x => x.PerspectivaId == id);
        if (item is null) return NotFound();

        if (item.Activo)
        {
            var dependencias = await ScalarIntAsync("SELECT COUNT(1) FROM [kpi].[ObjetivosEstrategicos] WHERE [PerspectivaId]=@id AND [Activo]=1", cancellationToken, ("@id", id));
            if (dependencias > 0)
            {
                SetUiMessage("error", "Inactivación no permitida", $"No se puede inactivar la perspectiva \"{item.Nombre}\" porque tiene objetivos estratégicos activos.");
                return RedirectToAction(nameof(Index), new { estado = returnEstado, q = returnQ, page = Math.Max(1, returnPage) });
            }
        }

        byte[] rv;
        try { rv = Convert.FromBase64String(rowVersion); }
        catch { SetUiMessage("error", "Acción no completada", "La versión del registro no es válida."); return RedirectToAction(nameof(Index)); }

        var affected = await ExecuteAsync(@"UPDATE [kpi].[Perspectivas]
            SET [Activo]=@activo,[FechaModificacion]=@fecha,[UsuarioModificacion]=@usuario
            WHERE [PerspectivaId]=@id AND [RowVersion]=@rowVersion", cancellationToken,
            ("@activo", !item.Activo), ("@fecha", DateTimeOffset.UtcNow), ("@usuario", _currentUser.AuditUser), ("@id", id), ("@rowVersion", rv));

        if (affected == 0) SetUiMessage("error", "Acción no completada", "La perspectiva fue modificada por otro usuario. Actualice la pantalla.");
        else SetUiMessage("success", item.Activo ? "Perspectiva inactivada" : "Perspectiva restaurada", $"La perspectiva \"{item.Nombre}\" fue {(item.Activo ? "inactivada" : "restaurada")} correctamente.");

        return RedirectToAction(nameof(Index), new { estado = returnEstado, q = returnQ, page = Math.Max(1, returnPage) });
    }

    private async Task ValidarDuplicadosAsync(PerspectivaFormViewModel model, int? excluirId, CancellationToken ct)
    {
        var items = await LeerPerspectivasAsync(ct);
        if (items.Any(x => x.PerspectivaId != excluirId && x.Codigo.Equals(model.Codigo, StringComparison.OrdinalIgnoreCase)))
            ModelState.AddModelError(nameof(model.Codigo), "Ya existe una perspectiva con ese código.");
        if (items.Any(x => x.PerspectivaId != excluirId && x.Nombre.Equals(model.Nombre, StringComparison.OrdinalIgnoreCase)))
            ModelState.AddModelError(nameof(model.Nombre), "Ya existe una perspectiva con ese nombre.");
    }

    private async Task<List<PerspectivaRow>> LeerPerspectivasAsync(CancellationToken ct)
    {
        const string sql = @"SELECT [PerspectivaId],[Codigo],[Nombre],[Descripcion],[Activo],[FechaCreacion],[UsuarioCreacion],[FechaModificacion],[UsuarioModificacion],[RowVersion] FROM [kpi].[Perspectivas]";
        return await QueryAsync(sql, ct, r => new PerspectivaRow
        {
            PerspectivaId = r.GetInt32(0), Codigo = r.GetString(1), Nombre = r.GetString(2),
            Descripcion = r.IsDBNull(3) ? null : r.GetString(3), Activo = r.GetBoolean(4),
            FechaCreacion = r.GetFieldValue<DateTimeOffset>(5), UsuarioCreacion = r.IsDBNull(6) ? null : r.GetString(6),
            FechaModificacion = r.IsDBNull(7) ? null : r.GetFieldValue<DateTimeOffset>(7),
            UsuarioModificacion = r.IsDBNull(8) ? null : r.GetString(8), RowVersion = (byte[])r.GetValue(9)
        });
    }

    private static PerspectivaListItemViewModel ToListItem(PerspectivaRow x) => new()
    { PerspectivaId=x.PerspectivaId, Codigo=x.Codigo, Nombre=x.Nombre, Descripcion=x.Descripcion, Activo=x.Activo, RowVersion=Convert.ToBase64String(x.RowVersion) };

    private static void Normalize(PerspectivaFormViewModel model)
    {
        model.Codigo=(model.Codigo??string.Empty).Trim().ToUpperInvariant();
        model.Nombre=(model.Nombre??string.Empty).Trim();
        model.Descripcion=string.IsNullOrWhiteSpace(model.Descripcion)?null:model.Descripcion.Trim();
    }

    private static string NormalizarEstado(string? estado)
    { var v=string.IsNullOrWhiteSpace(estado)?"activos":estado.Trim().ToLowerInvariant(); return v is "activos" or "inactivos" or "todos" ? v : "activos"; }

    private void SetUiMessage(string type,string title,string message)
    { TempData["UiMessage.Type"]=type; TempData["UiMessage.Title"]=title; TempData["UiMessage.Text"]=message; }

    private async Task<List<T>> QueryAsync<T>(string sql, CancellationToken ct, Func<DbDataReader,T> map, params (string Name, object? Value)[] parameters)
    {
        var connection=_context.Database.GetDbConnection(); var close=connection.State!=ConnectionState.Open;
        if(close) await connection.OpenAsync(ct);
        try { await using var cmd=connection.CreateCommand(); cmd.CommandText=sql; foreach(var p in parameters) AddParameter(cmd,p.Name,p.Value); await using var reader=await cmd.ExecuteReaderAsync(ct); var list=new List<T>(); while(await reader.ReadAsync(ct)) list.Add(map(reader)); return list; }
        finally { if(close) await connection.CloseAsync(); }
    }
    private async Task<int> ExecuteAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] parameters)
    { var connection=_context.Database.GetDbConnection(); var close=connection.State!=ConnectionState.Open; if(close) await connection.OpenAsync(ct); try { await using var cmd=connection.CreateCommand(); cmd.CommandText=sql; foreach(var p in parameters) AddParameter(cmd,p.Name,p.Value); return await cmd.ExecuteNonQueryAsync(ct);} finally {if(close) await connection.CloseAsync();} }
    private async Task<int> ScalarIntAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] parameters)
    { var connection=_context.Database.GetDbConnection(); var close=connection.State!=ConnectionState.Open; if(close) await connection.OpenAsync(ct); try { await using var cmd=connection.CreateCommand(); cmd.CommandText=sql; foreach(var p in parameters) AddParameter(cmd,p.Name,p.Value); var v=await cmd.ExecuteScalarAsync(ct); return Convert.ToInt32(v??0);} finally {if(close) await connection.CloseAsync();} }
    private static void AddParameter(DbCommand cmd,string name,object? value){var p=cmd.CreateParameter();p.ParameterName=name;p.Value=value??DBNull.Value;cmd.Parameters.Add(p);}

    private sealed class PerspectivaRow
    {
        public int PerspectivaId { get; set; } public string Codigo { get; set; }=string.Empty; public string Nombre { get; set; }=string.Empty;
        public string? Descripcion { get; set; } public bool Activo { get; set; } public DateTimeOffset FechaCreacion { get; set; }
        public string? UsuarioCreacion { get; set; } public DateTimeOffset? FechaModificacion { get; set; } public string? UsuarioModificacion { get; set; }
        public byte[] RowVersion { get; set; }=Array.Empty<byte>();
    }
}
