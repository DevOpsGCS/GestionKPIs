using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.PerfilesEvaluacion;

public sealed class PerfilCatalogoOptionViewModel
{
    public int Id { get; set; }

    public string Nombre { get; set; }
        = string.Empty;

    public bool Activo { get; set; }
}

public sealed class PerfilComponenteFormViewModel
{
    public int ComponenteEvaluacionId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public int Orden { get; set; }

    public bool ComponenteActivo { get; set; }

    [Display(Name = "Ponderación (%)")]
    public decimal? PesoPct { get; set; }
}

public sealed class PerfilEvaluacionFormViewModel
{
    public int PerfilEvaluacionId { get; set; }

    [Required(
        ErrorMessage = "Debe seleccionar un esquema de evaluación.")]
    [Display(Name = "Esquema de evaluación")]
    public int? EsquemaEvaluacionId { get; set; }

    [Required(
        ErrorMessage = "El código es obligatorio.")]
    [StringLength(
        50,
        ErrorMessage = "El código no puede exceder 50 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; }
        = string.Empty;

    [Required(
        ErrorMessage = "El nombre es obligatorio.")]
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

    [Required(
        ErrorMessage = "Debe seleccionar el sujeto de evaluación.")]
    [Display(Name = "Sujeto de evaluación")]
    public string? TipoSujeto { get; set; }

    [Display(Name = "Nivel organizacional")]
    public int? NivelOrganizacionalId { get; set; }

    public string? RowVersion { get; set; }

    public IReadOnlyList<PerfilCatalogoOptionViewModel>
        Esquemas { get; set; }
            = Array.Empty<PerfilCatalogoOptionViewModel>();

    public IReadOnlyList<PerfilCatalogoOptionViewModel>
        Niveles { get; set; }
            = Array.Empty<PerfilCatalogoOptionViewModel>();

    public List<PerfilComponenteFormViewModel>
        Componentes { get; set; }
            = new();
}

public sealed class PerfilEvaluacionListItemViewModel
{
    public int PerfilEvaluacionId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public int EsquemaEvaluacionId { get; set; }

    public string EsquemaNombre { get; set; }
        = string.Empty;

    public string TipoSujeto { get; set; }
        = string.Empty;

    public string? NivelNombre { get; set; }

    public decimal PonderacionTotal { get; set; }

    public bool Activo { get; set; }

    public string RowVersion { get; set; }
        = string.Empty;
}

public sealed class PerfilEvaluacionIndexViewModel
{
    public IReadOnlyList<PerfilEvaluacionListItemViewModel>
        Items { get; set; }
            = Array.Empty<PerfilEvaluacionListItemViewModel>();

    public IReadOnlyList<PerfilCatalogoOptionViewModel>
        Esquemas { get; set; }
            = Array.Empty<PerfilCatalogoOptionViewModel>();

    public string Busqueda { get; set; }
        = string.Empty;

    public int? EsquemaEvaluacionId { get; set; }

    public string TipoSujeto { get; set; }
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

public sealed class PerfilComponenteDetailsViewModel
{
    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public int Orden { get; set; }

    public decimal PesoPct { get; set; }
}

public sealed class PerfilEvaluacionDetailsViewModel
{
    public int PerfilEvaluacionId { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string Nombre { get; set; }
        = string.Empty;

    public string? Descripcion { get; set; }

    public string EsquemaNombre { get; set; }
        = string.Empty;

    public string TipoSujeto { get; set; }
        = string.Empty;

    public string? NivelNombre { get; set; }

    public bool Activo { get; set; }

    public decimal PonderacionTotal { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }

    public string? UsuarioCreacion { get; set; }

    public IReadOnlyList<PerfilComponenteDetailsViewModel>
        Componentes { get; set; }
            = Array.Empty<PerfilComponenteDetailsViewModel>();
}
