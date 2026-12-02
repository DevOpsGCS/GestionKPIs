using System.Net.Http.Json;
using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Services.Actitudinal;

/// <summary>
/// Avisa a la Evaluación de Desempeño Actitudinal las altas, cambios de nombre y bajas de empleados.
/// Este sistema es el dueño de los empleados; allá Talento Humano solo completa área, jefatura y cargo.
/// Nunca lanza excepciones: si el aviso falla, el empleado ya quedó guardado aquí y se puede reenviar
/// con "Sincronizar con Evaluación Actitudinal".
/// </summary>
public interface IAvisoActitudinalService
{
    /// <summary>False si faltan Actitudinal:Url o Actitudinal:Clave (no se avisa nada).</summary>
    bool Configurado { get; }

    /// <summary>True si la Evaluación Actitudinal recibió el aviso (o si no está configurado).</summary>
    Task<bool> AvisarAsync(string codigo, string nombreCompleto, bool activo, CancellationToken cancellationToken = default);

    /// <summary>Reenvía todos los empleados (activos e inactivos). Devuelve cuántos se enviaron y cuántos fallaron.</summary>
    Task<(int Enviados, int Fallidos)> SincronizarTodosAsync(CancellationToken cancellationToken = default);
}

public sealed class AvisoActitudinalService(
    HttpClient http,
    IConfiguration configuration,
    ApplicationDbContext context,
    ILogger<AvisoActitudinalService> logger) : IAvisoActitudinalService
{
    private readonly string? _url = configuration["Actitudinal:Url"]?.Trim().TrimEnd('/');
    private readonly string? _clave = configuration["Actitudinal:Clave"]?.Trim();

    public bool Configurado => !string.IsNullOrWhiteSpace(_url) && !string.IsNullOrWhiteSpace(_clave);

    public async Task<bool> AvisarAsync(string codigo, string nombreCompleto, bool activo, CancellationToken cancellationToken = default)
    {
        if (!Configurado)
            return true;

        try
        {
            using var solicitud = new HttpRequestMessage(
                HttpMethod.Put,
                $"{_url}/api/externo/colaboradores/{Uri.EscapeDataString(codigo.Trim())}")
            {
                Content = JsonContent.Create(new { nombreCompleto = nombreCompleto.Trim(), activo })
            };
            solicitud.Headers.Add("X-Api-Key", _clave);

            using var respuesta = await http.SendAsync(solicitud, cancellationToken);
            if (respuesta.IsSuccessStatusCode)
                return true;

            logger.LogWarning(
                "La Evaluación Actitudinal rechazó el aviso del empleado {Codigo}: {Estado}",
                codigo, (int)respuesta.StatusCode);
            return false;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(e, "No se pudo avisar a la Evaluación Actitudinal del empleado {Codigo}", codigo);
            return false;
        }
    }

    public async Task<(int Enviados, int Fallidos)> SincronizarTodosAsync(CancellationToken cancellationToken = default)
    {
        var empleados = await context.Empleados
            .IgnoreQueryFilters()
            .AsNoTracking()
            .OrderBy(x => x.Codigo)
            .Select(x => new { x.Codigo, x.NombreCompleto, x.Activo })
            .ToListAsync(cancellationToken);

        var fallidos = 0;
        foreach (var e in empleados)
        {
            if (!await AvisarAsync(e.Codigo, e.NombreCompleto, e.Activo, cancellationToken))
                fallidos++;
        }

        return (empleados.Count - fallidos, fallidos);
    }
}
