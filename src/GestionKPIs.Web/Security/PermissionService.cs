using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Security;

public sealed class PermissionService : IPermissionService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    private bool _permissionsLoaded;
    private HashSet<string> _permissions =
        new(StringComparer.OrdinalIgnoreCase);

    public PermissionService(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<bool> HasPermissionAsync(
        string permissionCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(permissionCode))
            return false;

        // En desarrollo utilizamos una identidad temporal con acceso administrativo.
        // Esta identidad NO se registra en producción.
        if (_currentUser.IsDevelopmentUser)
            return true;

        if (!_currentUser.IsAuthenticated)
            return false;

        await LoadPermissionsAsync(cancellationToken);

        return _permissions.Contains(permissionCode);
    }

    private async Task LoadPermissionsAsync(
        CancellationToken cancellationToken)
    {
        if (_permissionsLoaded)
            return;

        _permissionsLoaded = true;

        var entraObjectId = _currentUser.EntraObjectId?.Trim();
        var email = _currentUser.Email?.Trim();

        var usuarioQuery = _context.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo);

        if (!string.IsNullOrWhiteSpace(entraObjectId))
        {
            usuarioQuery = usuarioQuery.Where(
                x => x.EntraObjectId == entraObjectId);
        }
        else if (!string.IsNullOrWhiteSpace(email))
        {
            usuarioQuery = usuarioQuery.Where(
                x => x.Correo == email);
        }
        else
        {
            return;
        }

        var usuario = await usuarioQuery
            .Select(x => new
            {
                x.UsuarioId,
                x.RolId
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (usuario is null)
            return;

        var codigos = await (
            from rp in _context.RolesPermisos.AsNoTracking()
            join r in _context.Roles.AsNoTracking()
                on rp.RolId equals r.RolId
            join p in _context.Permisos.AsNoTracking()
                on rp.PermisoId equals p.PermisoId
            where rp.RolId == usuario.RolId
                  && rp.Activo
                  && r.Activo
                  && p.Activo
            select p.Codigo
        ).ToListAsync(cancellationToken);

        _permissions = new HashSet<string>(
            codigos,
            StringComparer.OrdinalIgnoreCase);
    }
}
