using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.KpiSujetos;

public sealed class KpiSujetoPerfilListItemViewModel
{
    public int PerfilEvaluacionId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string EsquemaNombre { get; set; }
        = string.Empty;

    public string TipoSujeto { get; set; }
        = string.Empty;

    public string? NivelNombre { get; set; }

    public int TotalComponentesEspecificos { get; set; }
}

public sealed class KpiSujetoPerfilesIndexViewModel
{
    public IReadOnlyList<KpiSujetoPerfilListItemViewModel>
        Items { get; set; }
            = Array.Empty<KpiSujetoPerfilListItemViewModel>();

    public string Busqueda { get; set; }
        = string.Empty;

    public int PaginaActual { get; set; }
        = 1;

    public int TamanoPagina { get; set; }
        = 10;

    public int TotalPaginas { get; set; }

    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0
            ? 0
            : ((PaginaActual - 1) *
               TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0
            ? 0
            : Math.Min(
                PaginaActual * TamanoPagina,
                TotalRegistros);
}


public sealed class KpiSujetoListItemViewModel
{
    public int SujetoId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string? Detalle { get; set; }

    public bool ConfiguracionCompleta { get; set; }

    public DateOnly? VigenciaDesde { get; set; }

    public int ComponentesConfigurados { get; set; }
}

public sealed class KpiSujetoIndexViewModel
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

    public bool PerfilActivo { get; set; }

    public int TotalComponentesEspecificos { get; set; }

    public string Busqueda { get; set; }
        = string.Empty;

    public IReadOnlyList<KpiSujetoListItemViewModel>
        Items { get; set; }
            = Array.Empty<KpiSujetoListItemViewModel>();

    public int PaginaActual { get; set; }
        = 1;

    public int TamanoPagina { get; set; }
        = 10;

    public int TotalPaginas { get; set; }

    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0
            ? 0
            : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0
            ? 0
            : Math.Min(
                PaginaActual * TamanoPagina,
                TotalRegistros);
}

public sealed class KpiSujetoKpiItemViewModel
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

public sealed class KpiSujetoComponenteViewModel
{
    public int PerfilComponenteId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public int Orden { get; set; }

    public decimal PesoComponentePct { get; set; }

    public List<KpiSujetoKpiItemViewModel>
        Kpis { get; set; }
            = new();
}

public sealed class KpiSujetoHistorialItemViewModel
{
    public string ComponenteNombre { get; set; }
        = string.Empty;

    public string KpiCodigo { get; set; }
        = string.Empty;

    public string KpiNombre { get; set; }
        = string.Empty;

    public decimal PesoPct { get; set; }

    public DateOnly VigenciaDesde { get; set; }

    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; }
}

public sealed class KpiSujetoConfigViewModel
{
    public int PerfilEvaluacionId { get; set; }

    public int SujetoId { get; set; }

    public string TipoSujeto { get; set; }
        = string.Empty;

    public string PerfilCodigo { get; set; }
        = string.Empty;

    public string PerfilNombre { get; set; }
        = string.Empty;

    public string EsquemaNombre { get; set; }
        = string.Empty;

    public string? NivelNombre { get; set; }

    public string SujetoCodigo { get; set; }
        = string.Empty;

    public string SujetoNombre { get; set; }
        = string.Empty;

    public string? SujetoDetalle { get; set; }

    [Required(
        ErrorMessage = "La vigencia desde es obligatoria.")]
    [Display(Name = "Vigencia desde")]
    [DataType(DataType.Date)]
    public DateOnly? VigenciaDesde { get; set; }

    public string PerfilRowVersion { get; set; }
        = string.Empty;

    public List<KpiSujetoComponenteViewModel>
        Componentes { get; set; }
            = new();

    public IReadOnlyList<KpiSujetoHistorialItemViewModel>
        Historial { get; set; }
            = Array.Empty<KpiSujetoHistorialItemViewModel>();
}
