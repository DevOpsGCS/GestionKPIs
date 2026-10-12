using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Seguridad;

namespace GestionKPIs.Web.Models.Documental;

public class Evidencia
{
    public int EvidenciaId { get; set; }

    public int EvaluacionKpiId { get; set; }

    public string NombreArchivo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? MimeType { get; set; }

    public long? TamanoBytes { get; set; }

    public string? SharePointSiteId { get; set; }
    public string? SharePointDriveId { get; set; }
    public string? SharePointItemId { get; set; }

    public string? SharePointWebUrl { get; set; }

    public string? HashSha256 { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCarga { get; set; }
        = DateTimeOffset.UtcNow;

    public int UsuarioCargaId { get; set; }

    public DateTimeOffset? FechaInactivacion { get; set; }
    public int? UsuarioInactivacionId { get; set; }


    public EvaluacionKpi EvaluacionKpi { get; set; } = null!;
    public Usuario UsuarioCarga { get; set; } = null!;
    public Usuario? UsuarioInactivacion { get; set; }
}