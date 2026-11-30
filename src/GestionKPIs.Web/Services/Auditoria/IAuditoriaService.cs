namespace GestionKPIs.Web.Services.Auditoria;

public interface IAuditoriaService
{
    Task RegistrarAsync(
        string modulo,
        string accion,
        string entidad,
        string? entidadId = null,
        object? datosAnteriores = null,
        object? datosNuevos = null,
        string? detalle = null,
        string origen = "WEB",
        CancellationToken cancellationToken = default);

    Task AgregarAsync(
        string modulo,
        string accion,
        string entidad,
        string? entidadId = null,
        object? datosAnteriores = null,
        object? datosNuevos = null,
        string? detalle = null,
        string origen = "WEB",
        CancellationToken cancellationToken = default);
}
