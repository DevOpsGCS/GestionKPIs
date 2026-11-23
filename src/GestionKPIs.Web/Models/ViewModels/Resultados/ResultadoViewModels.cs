namespace GestionKPIs.Web.Models.ViewModels.Resultados;

public sealed class ResultadoPerfilItemViewModel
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
    public int SujetosCapturados { get; set; }
    public int SujetosParciales { get; set; }
    public int SujetosPendientes =>
        Math.Max(0, TotalSujetos - SujetosCapturados - SujetosParciales);
}

public sealed class ResultadoPerfilesViewModel
{
    public IReadOnlyList<ResultadoPerfilItemViewModel> Items { get; set; }
        = Array.Empty<ResultadoPerfilItemViewModel>();
}

public sealed class ResultadoSujetoItemViewModel
{
    public int SujetoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    // Estado de avance: Capturado | Correccion | Parcial | Pendiente
    public string EstadoResultados { get; set; } = "Pendiente";

    // Estado operativo del flujo: PorHacer | Borrador | EnRevision | Correccion | Aprobado
    public string EstadoFlujo { get; set; } = "PorHacer";

    public int CapturasRealizadas { get; set; }
    public int CapturasEsperadas { get; set; }
    public int KpisDevueltos { get; set; }
}

public sealed class ResultadoSujetosViewModel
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
    public string EstadoFiltro { get; set; } = "Todos";

    public IReadOnlyList<ResultadoSujetoItemViewModel> Items { get; set; }
        = Array.Empty<ResultadoSujetoItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int TotalCapturados { get; set; }
    public int TotalParciales { get; set; }
    public int TotalPendientes { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class ResultadoConfigureViewModel
{
    public int PerfilEvaluacionId { get; set; }
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;
    public string TipoSujeto { get; set; } = string.Empty;
    public int SujetoId { get; set; }
    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string EsquemaCodigo { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public string VigenciaTexto =>
        VigenciaHasta.HasValue
            ? $"{VigenciaDesde:dd/MM/yyyy} - {VigenciaHasta.Value:dd/MM/yyyy}"
            : $"Desde {VigenciaDesde:dd/MM/yyyy}";

    public int? PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string EstadoPeriodo { get; set; } = string.Empty;

    public List<ResultadoPeriodoOpcionViewModel> Periodos { get; set; } = new();
    public List<ResultadoComponenteViewModel> Componentes { get; set; } = new();
    public List<ResultadoLineaViewModel> Lineas { get; set; } = new();
}

public sealed class ResultadoPeriodoOpcionViewModel
{
    public int PeriodoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
}

public sealed class ResultadoComponenteViewModel
{
    public int PerfilComponenteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public decimal PesoPct { get; set; }
    public List<int> IndicesLineas { get; set; } = new();
}

public sealed class ResultadoLineaViewModel
{
    public int? EvaluacionKpiId { get; set; }
    public int PerfilComponenteId { get; set; }
    public int KpiId { get; set; }
    public int? KpiSujetoMedicionId { get; set; }
    public int PeriodoId { get; set; }
    public int? KpiMetodoId { get; set; }
    public int? KpiMetaId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;
    public string InstruccionesCaptura { get; set; } = string.Empty;
    public string MetodoNombre { get; set; } = string.Empty;
    public string TipoMetodo { get; set; } = string.Empty;
    public string UnidadResultado { get; set; } = string.Empty;
    public int Decimales { get; set; } = 2;
    public string MetaTexto { get; set; } = string.Empty;
    public string EstadoEvaluacion { get; set; } = "Pendiente";
    public string MensajeBloqueo { get; set; } = string.Empty;

    public bool PuedeEditar { get; set; }

    public decimal? ResultadoIngresado { get; set; }
    public decimal? ResultadoCalculado { get; set; }
    public decimal? PorcentajeCumplimiento { get; set; }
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

public sealed class ResultadoFormulaVariableViewModel
{
    public int FormulaVariableId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string TipoDato { get; set; } = string.Empty;
    public decimal? ValorMinimo { get; set; }
    public decimal? ValorMaximo { get; set; }
    public decimal? Valor { get; set; }
}

public sealed class ResultadoPreguntaViewModel
{
    public int EncuestaPreguntaId { get; set; }
    public string Pregunta { get; set; } = string.Empty;
    public decimal? PesoPct { get; set; }
    public decimal? PorcentajeSeleccionado { get; set; }
}

public sealed class ResultadoEscalaOpcionViewModel
{
    public int KpiMetodoEscalaOpcionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public decimal PorcentajeCumplimiento { get; set; }
    public int Orden { get; set; }
}
