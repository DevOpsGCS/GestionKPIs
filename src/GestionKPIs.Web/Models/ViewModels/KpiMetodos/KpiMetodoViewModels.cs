using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.KpiMetodos;

public sealed class KpiMetodoIndexItemViewModel
{
    public int KpiId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public string Componente { get; set; } = string.Empty;
    public bool TieneMetodo { get; set; }
    public string? TipoMetodo { get; set; }
    public int? Version { get; set; }
    public DateOnly? VigenciaDesde { get; set; }
}

public sealed class KpiMetodoIndexViewModel
{
    public IReadOnlyList<KpiMetodoIndexItemViewModel> Items { get; set; }
        = Array.Empty<KpiMetodoIndexItemViewModel>();

    public string Busqueda { get; set; } = string.Empty;
    public string MetodoFiltro { get; set; } = string.Empty;
    public IReadOnlyList<string> MetodosDisponibles { get; set; }
        = Array.Empty<string>();
    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class KpiMetodoConfigViewModel
{
    public int KpiId { get; set; }
    public int? KpiMetodoId { get; set; }

    public string KpiCodigo { get; set; } = string.Empty;
    public string KpiNombre { get; set; } = string.Empty;
    public string Periodicidad { get; set; } = string.Empty;
    public string Componente { get; set; } = string.Empty;

    [Required(ErrorMessage = "El método de medición es obligatorio.")]
    [Display(Name = "Método de medición")]
    public string TipoMetodo { get; set; } = "Manual";

    [Required(ErrorMessage = "El nombre de la configuración es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede exceder 200 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La descripción no puede exceder 1000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Display(Name = "Vigencia desde")]
    public DateOnly VigenciaDesde { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    // Se genera automáticamente a partir del constructor visual.
    public string? FormulaExpresion { get; set; }

    public List<KpiMetodoPreguntaViewModel> Preguntas { get; set; } = new();
    public List<KpiMetodoVariableViewModel> Variables { get; set; } = new();
    public List<KpiMetodoFormulaTokenViewModel> FormulaTokens { get; set; } = new();
    public List<KpiMetodoEscalaOpcionViewModel> Escala { get; set; } = new();
    public List<KpiMetodoVersionViewModel> Historial { get; set; } = new();
}

public sealed class KpiMetodoPreguntaViewModel
{
    public int? EncuestaPreguntaId { get; set; }
    public int Orden { get; set; }
    public string Pregunta { get; set; } = string.Empty;
    public decimal PesoPct { get; set; }
}

public sealed class KpiMetodoVariableViewModel
{
    public int? FormulaVariableId { get; set; }
    public int Orden { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    // Valores válidos: Entero / Decimal.
    public string TipoDato { get; set; } = "Decimal";

    public string? Descripcion { get; set; }
}

public sealed class KpiMetodoFormulaTokenViewModel
{
    public int? KpiMetodoFormulaTokenId { get; set; }
    public int Orden { get; set; }

    // Variable / Operador / Constante
    public string TipoToken { get; set; } = "Variable";

    // Se usa cuando TipoToken = Variable.
    public string? VariableCodigo { get; set; }

    // + - * / ( )
    public string? Operador { get; set; }

    // Se usa cuando TipoToken = Constante.
    public decimal? ValorConstante { get; set; }

    // Numero / Porcentaje
    public string TipoConstante { get; set; } = "Numero";
}

public sealed class KpiMetodoEscalaOpcionViewModel
{
    public int? KpiMetodoEscalaOpcionId { get; set; }
    public int Orden { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;
    public decimal PorcentajeCumplimiento { get; set; }
}

public sealed class KpiMetodoVersionViewModel
{
    public int KpiMetodoId { get; set; }
    public int Version { get; set; }
    public string TipoMetodo { get; set; } = string.Empty;
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }
    public bool Activo { get; set; }
}
