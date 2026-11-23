using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Security;

public sealed class UserScopeService : IUserScopeService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private CurrentUserScope? _cached;

    public UserScopeService(
        ApplicationDbContext context,
        ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task<CurrentUserScope> GetCurrentAsync(
        CancellationToken cancellationToken = default)
    {
        if (_cached is not null)
            return _cached;

        if (_currentUser.IsDevelopmentUser)
        {
            var dev = await BuscarUsuarioAsync(cancellationToken);

            _cached = new CurrentUserScope(
                IsAuthenticated: true,
                IsDevelopmentUser: true,
                UsuarioId: dev?.UsuarioId,
                EmpleadoId: dev?.EmpleadoId,
                AreaId: dev?.AreaId,
                AlcanceGlobal: true,
                Correo: _currentUser.Email);

            return _cached;
        }

        if (!_currentUser.IsAuthenticated)
        {
            _cached = new CurrentUserScope(
                false, false, null, null, null, false, _currentUser.Email);
            return _cached;
        }

        var usuario = await BuscarUsuarioAsync(cancellationToken);

        if (usuario is null)
        {
            _cached = new CurrentUserScope(
                true, false, null, null, null, false, _currentUser.Email);
            return _cached;
        }

        _cached = new CurrentUserScope(
            IsAuthenticated: true,
            IsDevelopmentUser: false,
            UsuarioId: usuario.UsuarioId,
            EmpleadoId: usuario.EmpleadoId,
            AreaId: usuario.AreaId,
            AlcanceGlobal: usuario.AlcanceGlobal,
            Correo: usuario.Correo);

        return _cached;
    }

    public async Task<bool> CanAccessAreaAsync(
        int areaId,
        CancellationToken cancellationToken = default)
    {
        var scope = await GetCurrentAsync(cancellationToken);

        if (!scope.IsAuthenticated || scope.UsuarioId is null && !scope.IsDevelopmentUser)
            return false;

        if (scope.AlcanceGlobal)
            return true;

        return scope.AreaId.HasValue && scope.AreaId.Value == areaId;
    }

    public async Task<bool> CanAccessEmployeeAsync(
        int empleadoId,
        CancellationToken cancellationToken = default)
    {
        var scope = await GetCurrentAsync(cancellationToken);

        if (!scope.IsAuthenticated || scope.UsuarioId is null && !scope.IsDevelopmentUser)
            return false;

        if (scope.AlcanceGlobal)
            return true;

        if (!scope.AreaId.HasValue)
            return false;

        return await _context.Empleados
            .AsNoTracking()
            .AnyAsync(
                x => x.EmpleadoId == empleadoId &&
                     x.AreaId == scope.AreaId.Value,
                cancellationToken);
    }

    public async Task<bool> CanEvaluateEmployeeAsync(
        int empleadoId,
        int periodoId,
        CancellationToken cancellationToken = default)
    {
        if (!await CanAccessEmployeeAsync(empleadoId, cancellationToken))
            return false;

        var scope = await GetCurrentAsync(cancellationToken);

        if (!scope.EmpleadoId.HasValue || scope.EmpleadoId.Value != empleadoId)
            return true;

        return await _context.Periodos
            .AsNoTracking()
            .Where(x => x.PeriodoId == periodoId)
            .Select(x => x.PermiteAutoevaluacion)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<UsuarioScopeRow?> BuscarUsuarioAsync(
        CancellationToken cancellationToken)
    {
        var entraObjectId = _currentUser.EntraObjectId?.Trim();
        var email = _currentUser.Email?.Trim();

        var query = _context.Usuarios
            .AsNoTracking()
            .Where(x => x.Activo);

        if (!string.IsNullOrWhiteSpace(entraObjectId))
        {
            query = query.Where(x => x.EntraObjectId == entraObjectId);
        }
        else if (!string.IsNullOrWhiteSpace(email))
        {
            query = query.Where(x => x.Correo == email);
        }
        else
        {
            return null;
        }

        return await query
            .Select(x => new UsuarioScopeRow
            {
                UsuarioId = x.UsuarioId,
                EmpleadoId = x.EmpleadoId,
                AreaId = x.Empleado != null ? x.Empleado.AreaId : null,
                AlcanceGlobal = x.AlcanceGlobal,
                Correo = x.Correo
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private sealed class UsuarioScopeRow
    {
        public int UsuarioId { get; set; }
        public int? EmpleadoId { get; set; }
        public int? AreaId { get; set; }
        public bool AlcanceGlobal { get; set; }
        public string Correo { get; set; } = string.Empty;
    }
}
