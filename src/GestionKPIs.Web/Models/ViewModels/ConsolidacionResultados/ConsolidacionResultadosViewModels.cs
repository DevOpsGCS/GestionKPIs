namespace GestionKPIs.Web.Models.ViewModels.ConsolidacionResultados;

public sealed class ConsolidacionResultadosIndexViewModel
{
    public string? Busqueda { get; set; }
    public string EstadoFiltro { get; set; } = "Todos";

    public List<ConsolidacionResultadoItemViewModel> Items { get; set; } = [];

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int TotalPendientes { get; set; }
    public int TotalListos { get; set; }
    public int TotalCalculados { get; set; }
    public int TotalCerrados { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0
            ? 0
            : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class ConsolidacionResultadoItemViewModel
{
    public int EvaluacionKpiId { get; set; }

    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string PeriodoNombre { get; set; } = string.Empty;

    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }

    public string Estado { get; set; } = "Pendiente";
    public decimal? NotaFinal { get; set; }
}

public sealed class ConsolidacionResultadoDetalleViewModel
{
    public int EvaluacionKpiId { get; set; }

    // Identificadores internos para recalcular/persistir.
    public int PerfilEvaluacionId { get; set; }
    public int PeriodoId { get; set; }
    public int? EmpleadoId { get; set; }
    public int? AreaId { get; set; }
    public string TipoSujeto { get; set; } = string.Empty;

    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string PeriodoNombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;

    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }

    public decimal PesoComponentesTotal { get; set; }

    public string EstadoConsolidacion { get; set; } = "Pendiente";
    public decimal? NotaFinal { get; set; }
    public decimal? NotaProyectada { get; set; }

    public bool PuedeCalcular { get; set; }
    public string? MensajeBloqueo { get; set; }

    public List<ConsolidacionComponenteViewModel> Componentes { get; set; } = [];
}

public sealed class ConsolidacionComponenteViewModel
{
    public int PerfilComponenteId { get; set; }

    public string ComponenteCodigo { get; set; } = string.Empty;
    public string ComponenteNombre { get; set; } = string.Empty;

    public decimal PesoPct { get; set; }
    public string ModoPonderacion { get; set; } = string.Empty;

    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }

    public decimal? ResultadoComponente { get; set; }
    public decimal? AporteNotaFinal { get; set; }

    public bool Completo { get; set; }
    public string? Observacion { get; set; }

    public List<ConsolidacionKpiViewModel> Kpis { get; set; } = [];
}

public sealed class ConsolidacionKpiViewModel
{
    public int EvaluacionKpiId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;

    public decimal? Cumplimiento { get; set; }
    public decimal? PesoAplicado { get; set; }
    public string FuentePeso { get; set; } = string.Empty;

    public string Estado { get; set; } = string.Empty;
}
