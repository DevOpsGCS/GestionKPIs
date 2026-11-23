namespace GestionKPIs.Web.Models.ViewModels.Resultados;

public sealed class ResultadoComunConfigureViewModel
{
    public int PerfilReferenciaId { get; set; }
    public int EsquemaEvaluacionId { get; set; }

    public string EsquemaCodigo { get; set; } = string.Empty;
    public string EsquemaNombre { get; set; } = string.Empty;

    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public int TotalPerfiles { get; set; }

    public int? PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;

    public List<ResultadoPeriodoOpcionViewModel> Periodos { get; set; } = new();
    public List<ResultadoComunComponenteViewModel> Componentes { get; set; } = new();
    public List<ResultadoComunLineaViewModel> Lineas { get; set; } = new();
}

public sealed class ResultadoComunComponenteViewModel
{
    public int ComponenteEvaluacionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<int> IndicesLineas { get; set; } = new();
}

public sealed class ResultadoComunLineaViewModel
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
    public int PerfilesImpactados { get; set; }
    public int SujetosObjetivo { get; set; }
    public int SujetosConMeta { get; set; }
    public int EvaluacionesBloqueadas { get; set; }
    public int EvaluacionesAprobadas { get; set; }
    public int EvaluacionesEnRevision { get; set; }
    public bool TieneResultadoComun { get; set; }
    public decimal? ResultadoComunActual { get; set; }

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

    public bool EsManual =>
        !EsFormula && !EsEncuestaOChecklist && !EsEscala;
}
