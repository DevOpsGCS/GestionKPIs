using GestionKPIs.Web.Models.ViewModels.Resultados;

namespace GestionKPIs.Web.Models.ViewModels.ResultadoAreas;

public sealed class ResultadoAreaEsquemaOptionViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public sealed class ResultadoAreaListItemViewModel
{
    public int AreaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public int EmpleadosIncluidos { get; set; }
    public int EmpleadosExcluidos { get; set; }
    public int TotalPerfiles { get; set; }
    public int KpisArea { get; set; }
}

public sealed class ResultadoAreaIndexViewModel
{
    public int? EsquemaEvaluacionId { get; set; }
    public string EsquemaNombre { get; set; } = string.Empty;
    public string Busqueda { get; set; } = string.Empty;
    public List<ResultadoAreaEsquemaOptionViewModel> Esquemas { get; set; } = new();
    public List<ResultadoAreaListItemViewModel> Items { get; set; } = new();
    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }
    public int RegistroInicial => TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;
    public int RegistroFinal => TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class ResultadoAreaPerfilViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string NivelNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
}

public sealed class ResultadoAreaConfigureViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public int AreaId { get; set; }
    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public int TotalEmpleados { get; set; }
    public int EmpleadosIncluidos { get; set; }
    public int EmpleadosExcluidos { get; set; }
    public int? PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;
    public List<ResultadoPeriodoOpcionViewModel> Periodos { get; set; } = new();
    public List<ResultadoAreaPerfilViewModel> Perfiles { get; set; } = new();
    public List<ResultadoAreaComponenteViewModel> Componentes { get; set; } = new();
    public List<ResultadoAreaLineaViewModel> Lineas { get; set; } = new();
}

public sealed class ResultadoAreaComponenteViewModel
{
    public int ComponenteEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public List<int> IndicesLineas { get; set; } = new();
}

public sealed class ResultadoAreaLineaViewModel
{
    public int ComponenteEvaluacionId { get; set; }
    public int KpiId { get; set; }
    public int PeriodoId { get; set; }
    public int? KpiMetodoId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;
    public string InstruccionesCaptura { get; set; } = string.Empty;
    public string MetodoNombre { get; set; } = string.Empty;
    public string TipoMetodo { get; set; } = string.Empty;
    public string UnidadResultado { get; set; } = string.Empty;
    public int Decimales { get; set; } = 2;
    public string MetaTexto { get; set; } = string.Empty;

    public int EmpleadosObjetivo { get; set; }
    public int EmpleadosConAsignacion { get; set; }
    public int EmpleadosConMeta { get; set; }
    public int EvaluacionesExistentes { get; set; }
    public int EvaluacionesEnRevision { get; set; }
    public int EvaluacionesAprobadas { get; set; }
    public int EvaluacionesBloqueadas { get; set; }

    public string EstadoArea { get; set; } = "Pendiente";
    public decimal? ResultadoAreaActual { get; set; }
    public bool PuedeEditar { get; set; }
    public string MensajeBloqueo { get; set; } = string.Empty;

    public decimal? ResultadoIngresado { get; set; }
    public string? ComentarioResponsable { get; set; }
    public decimal? EscalaPorcentajeSeleccionado { get; set; }
    public List<ResultadoFormulaVariableViewModel> Variables { get; set; } = new();
    public List<ResultadoPreguntaViewModel> Preguntas { get; set; } = new();
    public List<ResultadoEscalaOpcionViewModel> EscalaOpciones { get; set; } = new();

    public bool EsFormula =>
        TipoMetodo.Contains("Formula", StringComparison.OrdinalIgnoreCase) ||
        TipoMetodo.Contains("Fórmula", StringComparison.OrdinalIgnoreCase) ||
        TipoMetodo.Contains("Calcul", StringComparison.OrdinalIgnoreCase);

    public bool EsEncuestaOChecklist =>
        TipoMetodo.Contains("Encuesta", StringComparison.OrdinalIgnoreCase) ||
        TipoMetodo.Contains("Checklist", StringComparison.OrdinalIgnoreCase) ||
        TipoMetodo.Contains("Pregunta", StringComparison.OrdinalIgnoreCase) ||
        TipoMetodo.Contains("Cuestionario", StringComparison.OrdinalIgnoreCase);

    public bool EsEscala =>
        TipoMetodo.Contains("Escala", StringComparison.OrdinalIgnoreCase) &&
        !EsEncuestaOChecklist;

    public bool EsManual => !EsFormula && !EsEncuestaOChecklist && !EsEscala;
}
