using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.Metas;

public sealed class MetaPerfilItemViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string TipoSujeto { get; set; } = string.Empty;
    public string EsquemaCodigo { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public int TotalSujetos { get; set; }
    public int SujetosConfigurados { get; set; }
    public int SujetosParciales { get; set; }
    public bool TieneKpisComunes { get; set; }

    public int SujetosSinCompletar =>
        Math.Max(0, TotalSujetos - SujetosConfigurados);
}

public sealed class MetaPerfilesViewModel
{
    public IReadOnlyList<MetaPerfilItemViewModel> Items { get; set; }
        = Array.Empty<MetaPerfilItemViewModel>();
}

public sealed class MetaSujetoItemViewModel
{
    public int SujetoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    // Configurado | Parcial | Pendiente
    public string EstadoMetas { get; set; } = "Pendiente";

    public int MetasConfiguradas { get; set; }
    public int MetasEsperadas { get; set; }

    public bool EstaConfigurado =>
        EstadoMetas == "Configurado";
}

public sealed class MetaSujetosViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;
    public string TipoSujeto { get; set; } = string.Empty;
    public string EsquemaCodigo { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public string Busqueda { get; set; } = string.Empty;

    // Todos | Configurados | Pendientes
    public string EstadoFiltro { get; set; } = "Todos";

    public IReadOnlyList<MetaSujetoItemViewModel> Items { get; set; }
        = Array.Empty<MetaSujetoItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int TotalConfigurados { get; set; }
    public int TotalParciales { get; set; }
    public int TotalPendientes { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class MetaConfigureViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public string TipoSujeto { get; set; } = string.Empty;
    public int SujetoId { get; set; }
    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public List<MetaComponenteViewModel> Componentes { get; set; } = new();

    // Lista plana para facilitar model binding del POST.
    public List<MetaLineaViewModel> Metas { get; set; } = new();
}


public sealed class MetaCommonConfigureViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;
    public string TipoSujeto { get; set; } = string.Empty;

    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public int TotalSujetos { get; set; }

    public List<MetaComponenteViewModel> Componentes { get; set; } = new();
    public List<MetaLineaViewModel> Metas { get; set; } = new();
}

public sealed class MetaComponenteViewModel
{
    public int PerfilComponenteId { get; set; }
    public string ComponenteNombre { get; set; } = string.Empty;
    public decimal PesoComponentePct { get; set; }
    public List<MetaKpiViewModel> Kpis { get; set; } = new();
}

public sealed class MetaKpiViewModel
{
    public int PerfilComponenteId { get; set; }
    public int KpiId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public string Metodo { get; set; } = string.Empty;

    public bool Habilitado { get; set; }
    public List<int> IndicesMetas { get; set; } = new();
}

public sealed class MetaLineaViewModel
{
    public int? KpiMetaId { get; set; }

    public int PerfilComponenteId { get; set; }
    public int KpiId { get; set; }
    public int PeriodoId { get; set; }

    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;

    // Vacío significa "meta todavía no configurada".
    public string TipoComparacion { get; set; } = string.Empty;

    [Display(Name = "Valor objetivo")]
    public decimal? ValorObjetivo { get; set; }

    [Display(Name = "Valor mínimo")]
    public decimal? ValorMinimo { get; set; }

    [Display(Name = "Valor máximo")]
    public decimal? ValorMaximo { get; set; }

    [StringLength(500)]
    public string? Descripcion { get; set; }

    public bool TieneMeta { get; set; }

    // Solo se utiliza en la configuración masiva de metas comunes.
    // Configurado | Parcial | Diferente | Pendiente
    public string EstadoComun { get; set; } = "Pendiente";

    public int Version { get; set; }
    public bool PuedeEditar { get; set; }
}
