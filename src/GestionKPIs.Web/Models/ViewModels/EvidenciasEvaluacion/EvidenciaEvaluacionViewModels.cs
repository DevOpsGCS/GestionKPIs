namespace GestionKPIs.Web.Models.ViewModels.EvidenciasEvaluacion;

public sealed class EvidenciaEvaluacionItemViewModel
{
    public long EvidenciaEvaluacionId { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string MimeType { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public string? Descripcion { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }

    public string TamanoTexto => TamanoBytes switch
    {
        < 1024 => $"{TamanoBytes} B",
        < 1024 * 1024 => $"{TamanoBytes / 1024d:N1} KB",
        _ => $"{TamanoBytes / 1024d / 1024d:N2} MB"
    };
}

public sealed class EvidenciaEvaluacionManageViewModel
{
    public string TipoAlcance { get; set; } = string.Empty;
    public int SujetoId { get; set; }
    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;
    public string? AreaNombre { get; set; }
    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;
    public bool SoloLectura { get; set; }
    public string? ReturnUrl { get; set; }
    public List<EvidenciaEvaluacionItemViewModel> Evidencias { get; set; } = new();
}

public sealed class EvidenciaEvaluacionRevisionViewModel
{
    public int EvaluacionKpiId { get; set; }
    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;
    public string? AreaNombre { get; set; }
    public string? ReturnUrl { get; set; }
    public List<EvidenciaEvaluacionItemViewModel> EvidenciasArea { get; set; } = new();
    public List<EvidenciaEvaluacionItemViewModel> EvidenciasEmpleado { get; set; } = new();
}
