using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.NivelesOrganizacionales;

public sealed class NivelOrganizacionalFormViewModel
{
    public int NivelOrganizacionalId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(20, ErrorMessage = "El código no puede exceder 20 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(150, ErrorMessage = "El nombre no puede exceder 150 caracteres.")]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
    [Display(Name = "Descripción")]
    public string? Descripcion { get; set; }

    [Required(ErrorMessage = "El orden es obligatorio.")]
    [Range(1, 9999, ErrorMessage = "El orden debe ser mayor que cero.")]
    [Display(Name = "Orden")]
    public int? Orden { get; set; }

    public string? RowVersion { get; set; }
}

public sealed class NivelOrganizacionalListItemViewModel
{
    public int NivelOrganizacionalId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class NivelOrganizacionalIndexViewModel
{
    public IReadOnlyList<NivelOrganizacionalListItemViewModel> Items { get; set; }
        = Array.Empty<NivelOrganizacionalListItemViewModel>();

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

public sealed class NivelOrganizacionalDetailsViewModel
{
    public int NivelOrganizacionalId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
}
