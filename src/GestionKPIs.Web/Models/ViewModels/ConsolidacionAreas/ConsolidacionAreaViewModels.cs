namespace GestionKPIs.Web.Models.ViewModels.ConsolidacionAreas;

public sealed class ConsolidacionAreasIndexViewModel
{
    public string? Busqueda { get; set; }
    public string EstadoFiltro { get; set; } = "Todos";
    public string TipoVista { get; set; } = "Area";
    public List<ConsolidacionAreaItemViewModel> Items { get; set; } = [];
    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }
    public int TotalPendientes { get; set; }
    public int TotalCalculados { get; set; }
    public int TotalCerrados { get; set; }
    public int RegistroInicial => TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;
    public int RegistroFinal => Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class ConsolidacionAreaItemViewModel
{
    public int AreaId { get; set; }
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;
    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public int EmpleadosCalculados { get; set; }
    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public bool PeriodoCerrado { get; set; }
}

public sealed class ConsolidacionAreaDetalleViewModel
{
    public int AreaId { get; set; }
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;
    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public bool PeriodoCerrado { get; set; }
    public int TotalEmpleados { get; set; }
    public int EmpleadosCalculados { get; set; }
    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }
    public List<ConsolidacionAreaEmpleadoViewModel> Empleados { get; set; } = [];
}

public sealed class ConsolidacionAreaEmpleadoViewModel
{
    public int EvaluacionKpiId { get; set; }
    public int EmpleadoId { get; set; }
    public string EmpleadoCodigo { get; set; } = string.Empty;
    public string EmpleadoNombre { get; set; } = string.Empty;
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;
    public int TotalKpis { get; set; }
    public int KpisAprobados { get; set; }
    public string Estado { get; set; } = "Pendiente";
    public decimal? NotaFinal { get; set; }
}
