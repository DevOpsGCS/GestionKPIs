namespace GestionKPIs.Web.Models.ViewModels.PerfilKpis;

public sealed class PerfilKpiItemViewModel
{
    public int KpiId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string Periodicidad { get; set; }
        = string.Empty;

    public bool Seleccionado { get; set; }

    public decimal? PesoPct { get; set; }
}

public sealed class PerfilComponenteKpiConfigViewModel
{
    public int PerfilComponenteId { get; set; }

    public int ComponenteEvaluacionId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public int Orden { get; set; }

    public decimal PesoComponentePct { get; set; }

    public List<PerfilKpiItemViewModel>
        Kpis { get; set; }
            = new();
}

public sealed class PerfilKpiConfigViewModel
{
    public int PerfilEvaluacionId { get; set; }

    public string PerfilCodigo { get; set; }
        = string.Empty;

    public string PerfilNombre { get; set; }
        = string.Empty;

    public string EsquemaNombre { get; set; }
        = string.Empty;

    public string TipoSujeto { get; set; }
        = string.Empty;

    public string? NivelNombre { get; set; }

    public string PerfilRowVersion { get; set; }
        = string.Empty;

    public List<PerfilComponenteKpiConfigViewModel>
        Componentes { get; set; }
            = new();
}
