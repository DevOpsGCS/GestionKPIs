using GestionKPIs.Web.Models.Seguridad;

namespace GestionKPIs.Web.Models.Auditoria;

public class AuditoriaEvento
{
    public long AuditoriaEventoId { get; set; }

    public Guid TraceId { get; set; } = Guid.NewGuid();

    public int? UsuarioId { get; set; }

    public string Modulo { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Entidad { get; set; } = string.Empty;

    public string? EntidadId { get; set; }

    public string? DatosAnteriores { get; set; }

    public string? DatosNuevos { get; set; }

    public string? Detalle { get; set; }

    public string Origen { get; set; } = "WEB";

    public DateTimeOffset FechaEvento { get; set; }
        = DateTimeOffset.UtcNow;


    public Usuario? Usuario { get; set; }
}