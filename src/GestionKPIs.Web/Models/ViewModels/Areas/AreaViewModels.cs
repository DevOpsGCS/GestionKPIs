using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.Areas;

public sealed class AreaDireccionOptionViewModel
{
    public int DireccionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class AreaFormViewModel
{
    public int AreaId { get; set; }

    [Display(Name = "Dirección")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una dirección.")]
    public int DireccionId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(30, ErrorMessage = "El código no puede exceder 30 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede exceder 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    public string? RowVersion { get; set; }

    public IReadOnlyList<AreaDireccionOptionViewModel> Direcciones { get; set; }
        = Array.Empty<AreaDireccionOptionViewModel>();
}

public sealed class AreaListItemViewModel
{
    public int AreaId { get; set; }
    public int DireccionId { get; set; }
    public string DireccionCodigo { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class AreaIndexViewModel
{
    public IReadOnlyList<AreaListItemViewModel> Items { get; set; }
        = Array.Empty<AreaListItemViewModel>();

    public IReadOnlyList<AreaDireccionOptionViewModel> Direcciones { get; set; }
        = Array.Empty<AreaDireccionOptionViewModel>();

    public string Busqueda { get; set; } = string.Empty;
    public int? DireccionId { get; set; }
    public string Estado { get; set; } = "activos";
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

public sealed class AreaDetailsViewModel
{
    public int AreaId { get; set; }
    public int DireccionId { get; set; }
    public string DireccionCodigo { get; set; } = string.Empty;
    public string DireccionNombre { get; set; } = string.Empty;
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }
}
