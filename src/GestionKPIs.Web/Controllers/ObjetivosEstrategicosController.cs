using System.Data;
using System.Data.Common;
using GestionKPIs.Web.Data;
using GestionKPIs.Web.Models.ViewModels.ObjetivosEstrategicos;
using GestionKPIs.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Controllers;

public sealed class ObjetivosEstrategicosController : Controller
{
    private const int PageSize = 10;
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public ObjetivosEstrategicosController(ApplicationDbContext context, ICurrentUserService currentUser)
    { _context=context; _currentUser=currentUser; }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Listar)]
    public async Task<IActionResult> Index(string? q,int? perspectivaId,string estado="activos",int page=1,CancellationToken cancellationToken=default)
    {
        page=Math.Max(1,page); estado=NormalizarEstado(estado);
        var rows=await LeerObjetivosAsync(cancellationToken); IEnumerable<ObjetivoRow> query=rows;
        if(!string.IsNullOrWhiteSpace(q)){q=q.Trim();query=query.Where(x=>x.Codigo.Contains(q,StringComparison.OrdinalIgnoreCase)||x.Nombre.Contains(q,StringComparison.OrdinalIgnoreCase)||(x.Descripcion?.Contains(q,StringComparison.OrdinalIgnoreCase)??false)||x.PerspectivaCodigo.Contains(q,StringComparison.OrdinalIgnoreCase)||x.PerspectivaNombre.Contains(q,StringComparison.OrdinalIgnoreCase));}
        if(perspectivaId.HasValue&&perspectivaId>0) query=query.Where(x=>x.PerspectivaId==perspectivaId.Value);
        query=estado switch{"inactivos"=>query.Where(x=>!x.Activo),"todos"=>query,_=>query.Where(x=>x.Activo)};
        var filtered=query.OrderBy(x=>x.PerspectivaCodigo).ThenBy(x=>x.Codigo).ToList(); var total=filtered.Count; var paginas=total==0?0:(int)Math.Ceiling(total/(double)PageSize); if(paginas>0&&page>paginas) page=paginas;
        return View(new ObjetivoEstrategicoIndexViewModel{Items=filtered.Skip((page-1)*PageSize).Take(PageSize).Select(ToListItem).ToList(),Perspectivas=await LeerPerspectivasOptionsAsync(false,cancellationToken),Busqueda=q??string.Empty,PerspectivaId=perspectivaId,Estado=estado,PaginaActual=page,TamanoPagina=PageSize,TotalPaginas=paginas,TotalRegistros=total});
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Listar)]
    public async Task<IActionResult> Details(int id,CancellationToken cancellationToken=default)
    {
        var item=(await LeerObjetivosAsync(cancellationToken)).FirstOrDefault(x=>x.ObjetivoEstrategicoId==id); if(item is null)return NotFound();
        var totalKpis=await ScalarIntAsync("SELECT COUNT(1) FROM [kpi].[KPIs] WHERE [ObjetivoEstrategicoId]=@id",cancellationToken,("@id",id));
        return View(new ObjetivoEstrategicoDetailsViewModel{ObjetivoEstrategicoId=item.ObjetivoEstrategicoId,PerspectivaId=item.PerspectivaId,PerspectivaCodigo=item.PerspectivaCodigo,PerspectivaNombre=item.PerspectivaNombre,Codigo=item.Codigo,Nombre=item.Nombre,Descripcion=item.Descripcion,Activo=item.Activo,TotalKpis=totalKpis,FechaCreacion=item.FechaCreacion,UsuarioCreacion=item.UsuarioCreacion,FechaModificacion=item.FechaModificacion,UsuarioModificacion=item.UsuarioModificacion});
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Crear)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken=default)
    { var m=new ObjetivoEstrategicoFormViewModel(); m.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken); return View(m); }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Crear)]
    public async Task<IActionResult> Create(ObjetivoEstrategicoFormViewModel model,CancellationToken cancellationToken=default)
    {
        Normalize(model); await ValidarAsync(model,null,cancellationToken); if(!ModelState.IsValid){model.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken);return View(model);}
        await ExecuteAsync(@"INSERT INTO [kpi].[ObjetivosEstrategicos] ([PerspectivaId],[Codigo],[Nombre],[Descripcion],[Activo],[FechaCreacion],[UsuarioCreacion]) VALUES (@perspectiva,@codigo,@nombre,@descripcion,1,@fecha,@usuario)",cancellationToken,("@perspectiva",model.PerspectivaId),("@codigo",model.Codigo),("@nombre",model.Nombre),("@descripcion",model.Descripcion),("@fecha",DateTimeOffset.UtcNow),("@usuario",_currentUser.AuditUser));
        SetUiMessage("success","Objetivo estratégico creado",$"El objetivo estratégico \"{model.Nombre}\" fue creado correctamente."); return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Editar)]
    public async Task<IActionResult> Edit(int id,CancellationToken cancellationToken=default)
    {
        var item=(await LeerObjetivosAsync(cancellationToken)).FirstOrDefault(x=>x.ObjetivoEstrategicoId==id); if(item is null)return NotFound();
        if(!item.Activo){SetUiMessage("error","Edición no permitida",$"El objetivo estratégico \"{item.Nombre}\" está inactivo y no puede editarse.");return RedirectToAction(nameof(Index),new{estado="inactivos"});}
        var m=new ObjetivoEstrategicoFormViewModel{ObjetivoEstrategicoId=item.ObjetivoEstrategicoId,PerspectivaId=item.PerspectivaId,Codigo=item.Codigo,Nombre=item.Nombre,Descripcion=item.Descripcion,RowVersion=Convert.ToBase64String(item.RowVersion)}; m.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken,item.PerspectivaId); return View(m);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.Editar)]
    public async Task<IActionResult> Edit(int id,ObjetivoEstrategicoFormViewModel model,CancellationToken cancellationToken=default)
    {
        if(id!=model.ObjetivoEstrategicoId)return BadRequest(); Normalize(model); if(string.IsNullOrWhiteSpace(model.RowVersion))ModelState.AddModelError(string.Empty,"No se recibió la versión del registro. Vuelva a cargar la pantalla."); await ValidarAsync(model,id,cancellationToken);
        if(!ModelState.IsValid){model.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken,model.PerspectivaId);return View(model);} byte[] rv; try{rv=Convert.FromBase64String(model.RowVersion!);}catch{ModelState.AddModelError(string.Empty,"La versión del registro no es válida.");model.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken,model.PerspectivaId);return View(model);}
        var affected=await ExecuteAsync(@"UPDATE [kpi].[ObjetivosEstrategicos] SET [PerspectivaId]=@perspectiva,[Codigo]=@codigo,[Nombre]=@nombre,[Descripcion]=@descripcion,[FechaModificacion]=@fecha,[UsuarioModificacion]=@usuario WHERE [ObjetivoEstrategicoId]=@id AND [RowVersion]=@rowVersion AND [Activo]=1",cancellationToken,("@perspectiva",model.PerspectivaId),("@codigo",model.Codigo),("@nombre",model.Nombre),("@descripcion",model.Descripcion),("@fecha",DateTimeOffset.UtcNow),("@usuario",_currentUser.AuditUser),("@id",id),("@rowVersion",rv));
        if(affected==0){ModelState.AddModelError(string.Empty,"El objetivo estratégico fue modificado por otro usuario o ya no está activo.");model.Perspectivas=await LeerPerspectivasOptionsAsync(true,cancellationToken,model.PerspectivaId);return View(model);} SetUiMessage("success","Objetivo estratégico actualizado",$"El objetivo estratégico \"{model.Nombre}\" fue actualizado correctamente."); return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [PermissionAuthorize(PermissionCodes.ObjetivoEstrategico.InactivarRestaurar)]
    public async Task<IActionResult> ToggleEstado(int id,string rowVersion,string? returnEstado,string? returnQ,int? returnPerspectivaId,int returnPage=1,CancellationToken cancellationToken=default)
    {
        var item=(await LeerObjetivosAsync(cancellationToken)).FirstOrDefault(x=>x.ObjetivoEstrategicoId==id); if(item is null)return NotFound();
        if(item.Activo){var usados=await ScalarIntAsync("SELECT COUNT(1) FROM [kpi].[KPIs] WHERE [ObjetivoEstrategicoId]=@id AND [Activo]=1",cancellationToken,("@id",id));if(usados>0){SetUiMessage("error","Inactivación no permitida",$"No se puede inactivar el objetivo estratégico \"{item.Nombre}\" porque está asociado a KPI activos.");return RedirectToAction(nameof(Index),new{estado=returnEstado,q=returnQ,perspectivaId=returnPerspectivaId,page=Math.Max(1,returnPage)});}}
        else {var p=await ScalarIntAsync("SELECT COUNT(1) FROM [kpi].[Perspectivas] WHERE [PerspectivaId]=@id AND [Activo]=1",cancellationToken,("@id",item.PerspectivaId));if(p==0){SetUiMessage("error","Restauración no permitida","Primero debe restaurar la perspectiva asociada.");return RedirectToAction(nameof(Index),new{estado=returnEstado,q=returnQ,perspectivaId=returnPerspectivaId,page=Math.Max(1,returnPage)});}}
        byte[] rv;try{rv=Convert.FromBase64String(rowVersion);}catch{SetUiMessage("error","Acción no completada","La versión del registro no es válida.");return RedirectToAction(nameof(Index));}
        var affected=await ExecuteAsync(@"UPDATE [kpi].[ObjetivosEstrategicos] SET [Activo]=@activo,[FechaModificacion]=@fecha,[UsuarioModificacion]=@usuario WHERE [ObjetivoEstrategicoId]=@id AND [RowVersion]=@rowVersion",cancellationToken,("@activo",!item.Activo),("@fecha",DateTimeOffset.UtcNow),("@usuario",_currentUser.AuditUser),("@id",id),("@rowVersion",rv));
        if(affected==0)SetUiMessage("error","Acción no completada","El objetivo estratégico fue modificado por otro usuario.");else SetUiMessage("success",item.Activo?"Objetivo estratégico inactivado":"Objetivo estratégico restaurado",$"El objetivo estratégico \"{item.Nombre}\" fue {(item.Activo?"inactivado":"restaurado")} correctamente.");
        return RedirectToAction(nameof(Index),new{estado=returnEstado,q=returnQ,perspectivaId=returnPerspectivaId,page=Math.Max(1,returnPage)});
    }

    private async Task ValidarAsync(ObjetivoEstrategicoFormViewModel model,int? excluir,CancellationToken ct)
    {
        var perspectivas=await LeerPerspectivasOptionsAsync(true,ct,model.PerspectivaId); if(!perspectivas.Any(x=>x.PerspectivaId==model.PerspectivaId&&x.Activo))ModelState.AddModelError(nameof(model.PerspectivaId),"Seleccione una perspectiva activa.");
        var rows=await LeerObjetivosAsync(ct); if(rows.Any(x=>x.ObjetivoEstrategicoId!=excluir&&x.PerspectivaId==model.PerspectivaId&&x.Codigo.Equals(model.Codigo,StringComparison.OrdinalIgnoreCase)))ModelState.AddModelError(nameof(model.Codigo),"Ya existe un objetivo estratégico con ese código dentro de la perspectiva seleccionada."); if(rows.Any(x=>x.ObjetivoEstrategicoId!=excluir&&x.PerspectivaId==model.PerspectivaId&&x.Nombre.Equals(model.Nombre,StringComparison.OrdinalIgnoreCase)))ModelState.AddModelError(nameof(model.Nombre),"Ya existe un objetivo estratégico con ese nombre dentro de la perspectiva seleccionada.");
    }
    private static void Normalize(ObjetivoEstrategicoFormViewModel m){m.Codigo=(m.Codigo??string.Empty).Trim().ToUpperInvariant();m.Nombre=(m.Nombre??string.Empty).Trim();m.Descripcion=string.IsNullOrWhiteSpace(m.Descripcion)?null:m.Descripcion.Trim();}
    private static string NormalizarEstado(string? e){var v=string.IsNullOrWhiteSpace(e)?"activos":e.Trim().ToLowerInvariant();return v is "activos" or "inactivos" or "todos"?v:"activos";}
    private void SetUiMessage(string t,string title,string msg){TempData["UiMessage.Type"]=t;TempData["UiMessage.Title"]=title;TempData["UiMessage.Text"]=msg;}

    private async Task<List<ObjetivoRow>> LeerObjetivosAsync(CancellationToken ct)
    {
        const string sql=@"SELECT oe.[ObjetivoEstrategicoId],oe.[PerspectivaId],p.[Codigo],p.[Nombre],oe.[Codigo],oe.[Nombre],oe.[Descripcion],oe.[Activo],oe.[FechaCreacion],oe.[UsuarioCreacion],oe.[FechaModificacion],oe.[UsuarioModificacion],oe.[RowVersion] FROM [kpi].[ObjetivosEstrategicos] oe INNER JOIN [kpi].[Perspectivas] p ON p.[PerspectivaId]=oe.[PerspectivaId]";
        return await QueryAsync(sql,ct,r=>new ObjetivoRow{ObjetivoEstrategicoId=r.GetInt32(0),PerspectivaId=r.GetInt32(1),PerspectivaCodigo=r.GetString(2),PerspectivaNombre=r.GetString(3),Codigo=r.GetString(4),Nombre=r.GetString(5),Descripcion=r.IsDBNull(6)?null:r.GetString(6),Activo=r.GetBoolean(7),FechaCreacion=r.GetFieldValue<DateTimeOffset>(8),UsuarioCreacion=r.IsDBNull(9)?null:r.GetString(9),FechaModificacion=r.IsDBNull(10)?null:r.GetFieldValue<DateTimeOffset>(10),UsuarioModificacion=r.IsDBNull(11)?null:r.GetString(11),RowVersion=(byte[])r.GetValue(12)});
    }
    private async Task<IReadOnlyList<ObjetivoPerspectivaOptionViewModel>> LeerPerspectivasOptionsAsync(bool soloActivas,CancellationToken ct,int? incluirId=null)
    {var sql=@"SELECT [PerspectivaId],[Codigo],[Nombre],[Activo] FROM [kpi].[Perspectivas] ORDER BY [Codigo],[Nombre]";var rows=await QueryAsync(sql,ct,r=>new ObjetivoPerspectivaOptionViewModel{PerspectivaId=r.GetInt32(0),Codigo=r.GetString(1),Nombre=r.GetString(2),Activo=r.GetBoolean(3)});return rows.Where(x=>!soloActivas||x.Activo||x.PerspectivaId==incluirId).ToList();}
    private static ObjetivoEstrategicoListItemViewModel ToListItem(ObjetivoRow x)=>new(){ObjetivoEstrategicoId=x.ObjetivoEstrategicoId,PerspectivaId=x.PerspectivaId,PerspectivaCodigo=x.PerspectivaCodigo,PerspectivaNombre=x.PerspectivaNombre,Codigo=x.Codigo,Nombre=x.Nombre,Descripcion=x.Descripcion,Activo=x.Activo,RowVersion=Convert.ToBase64String(x.RowVersion)};
    private async Task<List<T>> QueryAsync<T>(string sql,CancellationToken ct,Func<DbDataReader,T> map,params (string Name,object? Value)[] ps){var c=_context.Database.GetDbConnection();var close=c.State!=ConnectionState.Open;if(close)await c.OpenAsync(ct);try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddParameter(cmd,p.Name,p.Value);await using var r=await cmd.ExecuteReaderAsync(ct);var l=new List<T>();while(await r.ReadAsync(ct))l.Add(map(r));return l;}finally{if(close)await c.CloseAsync();}}
    private async Task<int> ExecuteAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] ps){var c=_context.Database.GetDbConnection();var close=c.State!=ConnectionState.Open;if(close)await c.OpenAsync(ct);try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddParameter(cmd,p.Name,p.Value);return await cmd.ExecuteNonQueryAsync(ct);}finally{if(close)await c.CloseAsync();}}
    private async Task<int> ScalarIntAsync(string sql,CancellationToken ct,params (string Name,object? Value)[] ps){var c=_context.Database.GetDbConnection();var close=c.State!=ConnectionState.Open;if(close)await c.OpenAsync(ct);try{await using var cmd=c.CreateCommand();cmd.CommandText=sql;foreach(var p in ps)AddParameter(cmd,p.Name,p.Value);return Convert.ToInt32((await cmd.ExecuteScalarAsync(ct))??0);}finally{if(close)await c.CloseAsync();}}
    private static void AddParameter(DbCommand cmd,string n,object? v){var p=cmd.CreateParameter();p.ParameterName=n;p.Value=v??DBNull.Value;cmd.Parameters.Add(p);}
    private sealed class ObjetivoRow{public int ObjetivoEstrategicoId{get;set;}public int PerspectivaId{get;set;}public string PerspectivaCodigo{get;set;}=string.Empty;public string PerspectivaNombre{get;set;}=string.Empty;public string Codigo{get;set;}=string.Empty;public string Nombre{get;set;}=string.Empty;public string? Descripcion{get;set;}public bool Activo{get;set;}public DateTimeOffset FechaCreacion{get;set;}public string? UsuarioCreacion{get;set;}public DateTimeOffset? FechaModificacion{get;set;}public string? UsuarioModificacion{get;set;}public byte[] RowVersion{get;set;}=Array.Empty<byte>();}
}
