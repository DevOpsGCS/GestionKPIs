using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionKPIs.Web.Models.ViewModels.Periodos;

public sealed class PeriodoIndexItemViewModel
{
    public int PeriodoId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public int EsquemaEvaluacionId { get; set; }

    public string EsquemaCodigo { get; set; } = string.Empty;

    public string EsquemaNombre { get; set; } = string.Empty;

    public string Periodicidad { get; set; } = string.Empty;

    public int Anio { get; set; }

    public int NumeroPeriodo { get; set; }

    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaFin { get; set; }

    public string Estado { get; set; } = string.Empty;

    public bool PermiteAutoevaluacion { get; set; }

    public int TotalEvaluaciones { get; set; }
}

public sealed class PeriodoIndexViewModel
{
    public IReadOnlyList<PeriodoIndexItemViewModel> Items { get; set; }
        = Array.Empty<PeriodoIndexItemViewModel>();

    public int? Anio { get; set; }

    public string Periodicidad { get; set; } = "todas";

    public string Estado { get; set; } = "todos";

    public int PaginaActual { get; set; } = 1;

    public int TamanoPagina { get; set; } = 10;

    public int TotalPaginas { get; set; }

    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0
            ? 0
            : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0
            ? 0
            : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class PeriodoGenerarViewModel
{
    [Required(ErrorMessage = "El esquema de evaluación es obligatorio.")]
    [Display(Name = "Esquema de evaluación")]
    public int? EsquemaEvaluacionId { get; set; }

    public IReadOnlyList<SelectListItem> Esquemas { get; set; }
        = Array.Empty<SelectListItem>();

    [Required(ErrorMessage = "El año es obligatorio.")]
    [Range(2020, 2100, ErrorMessage = "El año debe estar entre 2020 y 2100.")]
    [Display(Name = "Año")]
    public int? Anio { get; set; }

    [Required(ErrorMessage = "La periodicidad es obligatoria.")]
    [Display(Name = "Periodicidad")]
    public string Periodicidad { get; set; } = "Todas";

    [Display(Name = "Permitir autoevaluación")]
    public bool PermiteAutoevaluacion { get; set; }
}
