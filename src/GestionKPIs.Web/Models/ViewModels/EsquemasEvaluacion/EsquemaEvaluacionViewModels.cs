using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.EsquemasEvaluacion;

public sealed class EsquemaEvaluacionFormViewModel
{
    public int EsquemaEvaluacionId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(50, ErrorMessage = "El código no puede exceder 50 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede exceder 200 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La descripción no puede exceder 1000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "La vigencia desde es obligatoria.")]
    [Display(Name = "Vigencia desde")]
    [DataType(DataType.Date)]
    public DateOnly? VigenciaDesde { get; set; }

    [Display(Name = "Vigencia hasta")]
    [DataType(DataType.Date)]
    public DateOnly? VigenciaHasta { get; set; }

    public string? RowVersion { get; set; }
}

public sealed class EsquemaEvaluacionListItemViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }
    public int TotalPerfiles { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class EsquemaEvaluacionIndexViewModel
{
    public IReadOnlyList<EsquemaEvaluacionListItemViewModel> Items { get; set; }
        = Array.Empty<EsquemaEvaluacionListItemViewModel>();

    public string Busqueda { get; set; } = string.Empty;
    public string Estado { get; set; } = "activos";
    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public int RegistroInicial =>
        TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;

    public int RegistroFinal =>
        TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class EsquemaEvaluacionDetailsViewModel
{
    public int EsquemaEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }
    public int TotalPerfiles { get; set; }
    public int PerfilesActivos { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
}
