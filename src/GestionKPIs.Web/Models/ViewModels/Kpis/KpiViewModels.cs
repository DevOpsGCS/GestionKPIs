using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.Kpis;

public sealed class KpiObjetivoEstrategicoOptionViewModel
{
    public int ObjetivoEstrategicoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string PerspectivaCodigo { get; set; } = string.Empty;
    public string PerspectivaNombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}


public sealed class KpiComponenteOptionViewModel
{
    public int ComponenteEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class KpiFormViewModel
{
    public int KpiId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(
        50,
        ErrorMessage = "El código no puede exceder 50 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; }
        = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(
        200,
        ErrorMessage = "El nombre no puede exceder 200 caracteres.")]
    public string Nombre { get; set; }
        = string.Empty;

    [StringLength(
        1000,
        ErrorMessage = "La descripción no puede exceder 1000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "La periodicidad es obligatoria.")]
    [Display(Name = "Periodicidad")]
    public string? Periodicidad { get; set; }

    [StringLength(
        2000,
        ErrorMessage = "Las instrucciones de captura no pueden exceder 2000 caracteres.")]
    [Display(Name = "Instrucciones de captura")]
    public string? InstruccionesCaptura { get; set; }

    [Required(ErrorMessage = "El componente de evaluación es obligatorio.")]
    [Display(Name = "Componente de evaluación")]
    public int? ComponenteEvaluacionId { get; set; }

    public IReadOnlyList<KpiComponenteOptionViewModel> Componentes { get; set; }
        = Array.Empty<KpiComponenteOptionViewModel>();

    [Required(ErrorMessage = "El objetivo estratégico es obligatorio.")]
    [Display(Name = "Objetivo estratégico")]
    public int? ObjetivoEstrategicoId { get; set; }

    public IReadOnlyList<KpiObjetivoEstrategicoOptionViewModel> ObjetivosEstrategicos { get; set; }
        = Array.Empty<KpiObjetivoEstrategicoOptionViewModel>();

    public string? RowVersion { get; set; }
}

public sealed class KpiListItemViewModel
{
    public int KpiId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string Periodicidad { get; set; }
        = string.Empty;

    public int? ObjetivoEstrategicoId { get; set; }
    public string? ObjetivoEstrategicoCodigo { get; set; }
    public string? ObjetivoEstrategicoNombre { get; set; }
    public string? PerspectivaCodigo { get; set; }
    public string? PerspectivaNombre { get; set; }

    public bool Activo { get; set; }

    public string RowVersion { get; set; }
        = string.Empty;
}

public sealed class KpiIndexViewModel
{
    public IReadOnlyList<KpiListItemViewModel>
        Items { get; set; }
            = Array.Empty<KpiListItemViewModel>();

    public string Busqueda { get; set; }
        = string.Empty;

    public string Estado { get; set; }
        = "activos";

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

public sealed class KpiDetailsViewModel
{
    public int KpiId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string? Descripcion { get; set; }

    public string Periodicidad { get; set; }
        = string.Empty;

    public int? ObjetivoEstrategicoId { get; set; }
    public string? ObjetivoEstrategicoCodigo { get; set; }
    public string? ObjetivoEstrategicoNombre { get; set; }
    public string? PerspectivaCodigo { get; set; }
    public string? PerspectivaNombre { get; set; }

    public string? InstruccionesCaptura { get; set; }

    public bool Activo { get; set; }

    public int TotalPerfiles { get; set; }

    public int TotalSujetosMedicion { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }
}
