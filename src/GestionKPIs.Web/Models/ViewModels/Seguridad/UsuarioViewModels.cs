using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace GestionKPIs.Web.Models.ViewModels.Seguridad;

public sealed class UsuarioIndexItemViewModel
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? EntraObjectId { get; set; }
    public string Rol { get; set; } = string.Empty;
    public string EmpleadoCodigo { get; set; } = string.Empty;
    public string EmpleadoNombre { get; set; } = string.Empty;
    public string? AreaCodigo { get; set; }
    public string? AreaNombre { get; set; }
    public bool AlcanceGlobal { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class UsuarioIndexViewModel
{
    public IReadOnlyList<UsuarioIndexItemViewModel> Items { get; set; }
        = Array.Empty<UsuarioIndexItemViewModel>();

    public string? Busqueda { get; set; }
    public string Estado { get; set; } = "activos";
}

public sealed class UsuarioFormViewModel
{
    public int UsuarioId { get; set; }

    [Required(ErrorMessage = "El empleado es obligatorio.")]
    [Display(Name = "Empleado")]
    public int? EmpleadoId { get; set; }

    [Required(ErrorMessage = "El rol es obligatorio.")]
    [Display(Name = "Rol")]
    public int RolId { get; set; }

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo válido.")]
    [StringLength(256)]
    [Display(Name = "Correo de acceso")]
    public string Correo { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Object ID de Microsoft Entra")]
    public string? EntraObjectId { get; set; }

    [Display(Name = "Alcance global")]
    public bool AlcanceGlobal { get; set; }

    public bool PuedeConfigurarAlcance { get; set; }
    public string? AreaDerivada { get; set; }
    public string? RowVersion { get; set; }

    public IReadOnlyList<SelectListItem> Empleados { get; set; }
        = Array.Empty<SelectListItem>();

    public IReadOnlyList<SelectListItem> Roles { get; set; }
        = Array.Empty<SelectListItem>();
}
