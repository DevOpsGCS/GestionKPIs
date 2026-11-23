using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.MetaAreas;

public sealed class MetaAreaEsquemaOptionViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public sealed class MetaAreaListItemViewModel
{
    public int AreaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public int EmpleadosIncluidos { get; set; }
    public int EmpleadosExcluidos { get; set; }
    public int KpisAsignados { get; set; }
    public int KpisConCoberturaCompleta { get; set; }
}

public sealed class MetaAreaIndexViewModel
{
    public int? EsquemaEvaluacionId { get; set; }
    public string EsquemaNombre { get; set; } = string.Empty;
    public string Busqueda { get; set; } = string.Empty;

    public IReadOnlyList<MetaAreaEsquemaOptionViewModel> Esquemas { get; set; }
        = Array.Empty<MetaAreaEsquemaOptionViewModel>();

    public IReadOnlyList<MetaAreaListItemViewModel> Items { get; set; }
        = Array.Empty<MetaAreaListItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class MetaAreaPerfilViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string NivelNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
}

public sealed class MetaAreaKpiViewModel
{
    public int KpiId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public string ComponenteNombre { get; set; } = string.Empty;
    public int ComponenteOrden { get; set; }
    public int EmpleadosConKpi { get; set; }
    public int TotalEmpleados { get; set; }
    public bool CoberturaCompleta =>
        TotalEmpleados > 0 && EmpleadosConKpi == TotalEmpleados;
    public List<int> IndicesMetas { get; set; } = new();
}

public sealed class MetaAreaLineaViewModel
{
    public int KpiId { get; set; }
    public int PeriodoId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;
    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;

    // Pendiente | Parcial | Configurado | Diferente
    public string EstadoArea { get; set; } = "Pendiente";
    public int TotalEmpleados { get; set; }
    public int TotalConMeta { get; set; }
    public bool CoberturaCompleta { get; set; }

    public string TipoComparacion { get; set; } = string.Empty;

    [Display(Name = "Valor objetivo")]
    public decimal? ValorObjetivo { get; set; }

    [Display(Name = "Valor mínimo")]
    public decimal? ValorMinimo { get; set; }

    [Display(Name = "Valor máximo")]
    public decimal? ValorMaximo { get; set; }

    [StringLength(500)]
    public string? Descripcion { get; set; }

    public bool PuedeEditar { get; set; }
}

public sealed class MetaAreaConfigViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public int AreaId { get; set; }

    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;

    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public int EmpleadosIncluidos { get; set; }
    public int EmpleadosExcluidos { get; set; }

    public List<MetaAreaPerfilViewModel> Perfiles { get; set; } = new();
    public List<MetaAreaKpiViewModel> Kpis { get; set; } = new();
    public List<MetaAreaLineaViewModel> Metas { get; set; } = new();
}
