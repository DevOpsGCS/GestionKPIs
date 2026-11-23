using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.KpiAreas;

public sealed class KpiAreaEsquemaOptionViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public sealed class KpiAreaListItemViewModel
{
    public int AreaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public int TotalPerfiles { get; set; }
    public int EmpleadosSinPerfil { get; set; }
}

public sealed class KpiAreaIndexViewModel
{
    public int? EsquemaEvaluacionId { get; set; }
    public string EsquemaNombre { get; set; } = string.Empty;
    public string Busqueda { get; set; } = string.Empty;

    public IReadOnlyList<KpiAreaEsquemaOptionViewModel> Esquemas { get; set; }
        = Array.Empty<KpiAreaEsquemaOptionViewModel>();

    public IReadOnlyList<KpiAreaListItemViewModel> Items { get; set; }
        = Array.Empty<KpiAreaListItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class KpiAreaPerfilViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string NivelNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
}

public sealed class KpiAreaPesoPerfilViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public int PerfilComponenteId { get; set; }
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public decimal? PesoPct { get; set; }
    public bool ConfiguracionMixta { get; set; }
}

public sealed class KpiAreaKpiItemViewModel
{
    public int KpiId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public bool Seleccionado { get; set; }
    public bool ConfiguracionMixta { get; set; }

    public List<KpiAreaPesoPerfilViewModel> Pesos { get; set; } = new();
}

public sealed class KpiAreaComponenteViewModel
{
    public int ComponenteEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Bloqueado { get; set; }
    public string? MotivoBloqueo { get; set; }

    public List<KpiAreaKpiItemViewModel> Kpis { get; set; } = new();
}

public sealed class KpiAreaConfigViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public int AreaId { get; set; }

    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;

    public int EmpleadosIncluidos { get; set; }
    public int EmpleadosExcluidos { get; set; }

    [Required(ErrorMessage = "La vigencia desde es obligatoria.")]
    [Display(Name = "Vigencia desde")]
    [DataType(DataType.Date)]
    public DateOnly? VigenciaDesde { get; set; }

    public List<KpiAreaPerfilViewModel> Perfiles { get; set; } = new();
    public List<KpiAreaComponenteViewModel> Componentes { get; set; } = new();
}
