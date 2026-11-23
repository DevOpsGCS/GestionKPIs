using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.RevisionResultados;

public sealed class RevisionResultadosIndexViewModel
{
    public string Busqueda { get; set; } = string.Empty;
    public string EstadoFiltro { get; set; } = "Pendientes";

    public IReadOnlyList<RevisionResultadoItemViewModel> Items { get; set; }
        = Array.Empty<RevisionResultadoItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int TotalEnRevision { get; set; }
    public int TotalReenviados { get; set; }
    public int TotalAprobados { get; set; }
    public int TotalDevueltos { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0
            ? 0
            : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0
            ? 0
            : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

// Una fila en el Index representa un sujeto dentro de un perfil y período.
public sealed class RevisionResultadoItemViewModel
{
    // Se utiliza un KPI representativo para abrir el detalle completo del sujeto.
    public int EvaluacionKpiId { get; set; }

    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string PeriodoNombre { get; set; } = string.Empty;

    public int TotalKpis { get; set; }
    public int KpisPendientes { get; set; }
}

// Detalle consolidado de un sujeto: cabecera + todos sus KPI.
public sealed class RevisionResultadoDetalleViewModel
{
    public int EvaluacionKpiId { get; set; }

    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public string SujetoCodigo { get; set; } = string.Empty;
    public string SujetoNombre { get; set; } = string.Empty;

    public string PeriodoNombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;

    public List<RevisionResultadoKpiViewModel> Kpis { get; set; } = new();
}

public sealed class RevisionResultadoKpiViewModel
{
    public int EvaluacionKpiId { get; set; }

    public string ComponenteNombre { get; set; } = string.Empty;
    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;

    public string MetodoNombre { get; set; } = string.Empty;
    public string TipoMetodo { get; set; } = string.Empty;
    public string UnidadResultado { get; set; } = string.Empty;
    public string MetaTexto { get; set; } = string.Empty;
    public decimal ResultadoCalculado { get; set; }
    public decimal PorcentajeCumplimiento { get; set; }
    public string? FormulaExpresion { get; set; }
    public decimal? ResultadoCapturado { get; set; }
    public decimal? EscalaSeleccionada { get; set; }

    public string Estado { get; set; } = string.Empty;
    public string? ComentarioResponsable { get; set; }

    public bool PuedeRevisar =>
        Estado.Equals("EnRevision", StringComparison.OrdinalIgnoreCase)
        || Estado.Equals("Reenviado", StringComparison.OrdinalIgnoreCase);

    public bool TieneDetalleCaptura =>
        Variables.Count > 0
        || Preguntas.Count > 0
        || ResultadoCapturado.HasValue
        || EscalaSeleccionada.HasValue
        || !string.IsNullOrWhiteSpace(FormulaExpresion);

    public bool EsFormula =>
        TipoMetodo.Contains("Formula", StringComparison.OrdinalIgnoreCase)
        || TipoMetodo.Contains("Fórmula", StringComparison.OrdinalIgnoreCase)
        || TipoMetodo.Contains("Calcul", StringComparison.OrdinalIgnoreCase);

    public bool EsEncuestaOChecklist =>
        TipoMetodo.Contains("Encuesta", StringComparison.OrdinalIgnoreCase)
        || TipoMetodo.Contains("Checklist", StringComparison.OrdinalIgnoreCase)
        || TipoMetodo.Contains("Pregunta", StringComparison.OrdinalIgnoreCase)
        || TipoMetodo.Contains("Cuestionario", StringComparison.OrdinalIgnoreCase);

    public bool EsEscala =>
        TipoMetodo.Contains("Escala", StringComparison.OrdinalIgnoreCase)
        && !EsEncuestaOChecklist;

    public bool EsManual =>
        !EsFormula && !EsEncuestaOChecklist && !EsEscala;

    public List<RevisionFormulaVariableViewModel> Variables { get; set; } = new();
    public List<RevisionPreguntaRespuestaViewModel> Preguntas { get; set; } = new();
    public List<RevisionHistorialViewModel> Historial { get; set; } = new();
}

public sealed class RevisionFormulaVariableViewModel
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public decimal? Valor { get; set; }
}

public sealed class RevisionPreguntaRespuestaViewModel
{
    public string Pregunta { get; set; } = string.Empty;
    public decimal? PesoPct { get; set; }
    public decimal? ValorRespuesta { get; set; }
    public decimal? AportePonderado { get; set; }
}

public sealed class RevisionHistorialViewModel
{
    public int CicloRevision { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string EstadoAnterior { get; set; } = string.Empty;
    public string EstadoNuevo { get; set; } = string.Empty;
    public string? Comentario { get; set; }
    public string Revisor { get; set; } = string.Empty;
    public DateTimeOffset? FechaRevision { get; set; }
}

public sealed class RevisionDecisionViewModel
{
    [Required]
    public int EvaluacionKpiId { get; set; }

    [StringLength(2000)]
    public string? Comentario { get; set; }
}

public sealed class RevisionAprobacionSeleccionViewModel
{
    [Required]
    public int ReferenciaEvaluacionKpiId { get; set; }

    public List<int> EvaluacionKpiIds { get; set; } = new();
}

// Revisión masiva por área: la aprobación es por lote, pero la evaluación y
// consolidación continúan siendo individuales por empleado.
public sealed class RevisionAreasIndexViewModel
{
    public string Busqueda { get; set; } = string.Empty;
    public string EstadoFiltro { get; set; } = "Pendientes";

    public IReadOnlyList<RevisionAreaItemViewModel> Items { get; set; }
        = Array.Empty<RevisionAreaItemViewModel>();

    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int TotalAreasPendientes { get; set; }
    public int TotalEmpleados { get; set; }
    public int TotalKpisPendientes { get; set; }
    public int TotalKpisDevueltos { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class RevisionAreaItemViewModel
{
    public int AreaId { get; set; }
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;

    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;

    public int TotalEmpleados { get; set; }
    public int TotalKpis { get; set; }
    public int KpisPendientes { get; set; }
    public int KpisAprobados { get; set; }
    public int KpisDevueltos { get; set; }

    public bool TienePendientes => KpisPendientes > 0;
    public bool TieneDevueltos => KpisDevueltos > 0;
    public bool EstaCompleta => TotalKpis > 0 && KpisAprobados == TotalKpis;
}

public sealed class RevisionAreaDetalleViewModel
{
    public int AreaId { get; set; }
    public string AreaCodigo { get; set; } = string.Empty;
    public string AreaNombre { get; set; } = string.Empty;

    public int PeriodoId { get; set; }
    public string PeriodoNombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public bool PeriodoCerrado { get; set; }

    public int TotalEmpleados => Empleados.Count;
    public int TotalKpis => Empleados.Sum(x => x.TotalKpis);
    public int KpisPendientes => Empleados.Sum(x => x.KpisPendientes);
    public int KpisAprobados => Empleados.Sum(x => x.KpisAprobados);
    public int KpisDevueltos => Empleados.Sum(x => x.KpisDevueltos);

    public List<RevisionAreaEmpleadoViewModel> Empleados { get; set; } = new();
}

public sealed class RevisionAreaEmpleadoViewModel
{
    public int EmpleadoId { get; set; }
    public string EmpleadoCodigo { get; set; } = string.Empty;
    public string EmpleadoNombre { get; set; } = string.Empty;
    public string PerfilCodigo { get; set; } = string.Empty;
    public string PerfilNombre { get; set; } = string.Empty;

    public int ReferenciaEvaluacionKpiId { get; set; }
    public int TotalKpis { get; set; }
    public int KpisPendientes { get; set; }
    public int KpisAprobados { get; set; }
    public int KpisDevueltos { get; set; }
    public int KpisOtros { get; set; }

    public string EstadoResumen
    {
        get
        {
            if (KpisDevueltos > 0) return "CorreccionPendiente";
            if (KpisPendientes > 0) return "EnRevision";
            if (TotalKpis > 0 && KpisAprobados == TotalKpis) return "Aprobado";
            return "Pendiente";
        }
    }
}

public sealed class RevisionAprobacionAreaViewModel
{
    [Required]
    public int AreaId { get; set; }

    [Required]
    public int PeriodoId { get; set; }
}

