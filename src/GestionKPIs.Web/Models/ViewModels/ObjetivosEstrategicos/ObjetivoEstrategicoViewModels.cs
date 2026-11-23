using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.ObjetivosEstrategicos;

public sealed class ObjetivoPerspectivaOptionViewModel
{
    public int PerspectivaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class ObjetivoEstrategicoFormViewModel
{
    public int ObjetivoEstrategicoId { get; set; }

    [Display(Name = "Perspectiva")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una perspectiva.")]
    public int PerspectivaId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(30, ErrorMessage = "El código no puede exceder 30 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede exceder 200 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "La descripción no puede exceder 1000 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    public string? RowVersion { get; set; }
    public IReadOnlyList<ObjetivoPerspectivaOptionViewModel> Perspectivas { get; set; } = Array.Empty<ObjetivoPerspectivaOptionViewModel>();
}

public sealed class ObjetivoEstrategicoListItemViewModel
{
    public int ObjetivoEstrategicoId { get; set; }
    public int PerspectivaId { get; set; }
    public string PerspectivaCodigo { get; set; } = string.Empty;
    public string PerspectivaNombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class ObjetivoEstrategicoIndexViewModel
{
    public IReadOnlyList<ObjetivoEstrategicoListItemViewModel> Items { get; set; } = Array.Empty<ObjetivoEstrategicoListItemViewModel>();
    public IReadOnlyList<ObjetivoPerspectivaOptionViewModel> Perspectivas { get; set; } = Array.Empty<ObjetivoPerspectivaOptionViewModel>();
    public string Busqueda { get; set; } = string.Empty;
    public int? PerspectivaId { get; set; }
    public string Estado { get; set; } = "activos";
    public int PaginaActual { get; set; } = 1;
    public int TamanoPagina { get; set; } = 10;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }
    public int RegistroInicial => TotalRegistros == 0 ? 0 : ((PaginaActual - 1) * TamanoPagina) + 1;
    public int RegistroFinal => TotalRegistros == 0 ? 0 : Math.Min(PaginaActual * TamanoPagina, TotalRegistros);
}

public sealed class ObjetivoEstrategicoDetailsViewModel
{
    public int ObjetivoEstrategicoId { get; set; }
    public int PerspectivaId { get; set; }
    public string PerspectivaCodigo { get; set; } = string.Empty;
    public string PerspectivaNombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public int TotalKpis { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }
}
