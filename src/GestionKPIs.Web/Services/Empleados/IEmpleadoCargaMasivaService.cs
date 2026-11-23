using GestionKPIs.Web.Models.ViewModels.Empleados;
using Microsoft.AspNetCore.Http;

namespace GestionKPIs.Web.Services.Empleados;

public interface IEmpleadoCargaMasivaService
{
    Task<EmpleadoCargaMasivaResultado> ValidarAsync(
        IFormFile archivo,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);

    Task<EmpleadoCargaMasivaGuardarResultado> GuardarAsync(
        string tokenCarga,
        string usuarioAuditoria,
        CancellationToken cancellationToken = default);
}
