using System.ComponentModel.DataAnnotations;

namespace GestionKPIs.Web.Models.ViewModels.Seguridad;

public sealed class RolIndexItemViewModel
{
    public int RolId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool EsSistema { get; set; }
    public bool Activo { get; set; }
    public int TotalPermisos { get; set; }
    public int TotalUsuarios { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class RolIndexViewModel
{
    public IReadOnlyList<RolIndexItemViewModel> Items { get; set; } = Array.Empty<RolIndexItemViewModel>();
    public string? Busqueda { get; set; }
    public string Estado { get; set; } = "activos";
}

public sealed class RolFormViewModel
{
    public int RolId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(50)]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; set; }

    public string? RowVersion { get; set; }
}

public sealed class RolPermisosViewModel
{
    public int RolId { get; set; }
    public string RolCodigo { get; set; } = string.Empty;
    public string RolNombre { get; set; } = string.Empty;
    public IReadOnlyList<string> Acciones { get; set; } = Array.Empty<string>();
    public IReadOnlyList<RolPermisosModuloViewModel> Modulos { get; set; } = Array.Empty<RolPermisosModuloViewModel>();
}

public sealed class RolPermisosModuloViewModel
{
    public string Modulo { get; set; } = string.Empty;
    public IReadOnlyList<RolPermisosRecursoViewModel> Recursos { get; set; } = Array.Empty<RolPermisosRecursoViewModel>();
}

public sealed class RolPermisosRecursoViewModel
{
    public string Recurso { get; set; } = string.Empty;
    public IReadOnlyDictionary<string, RolPermisoCeldaViewModel> Celdas { get; set; }
        = new Dictionary<string, RolPermisoCeldaViewModel>();
}

public sealed class RolPermisoCeldaViewModel
{
    public int PermisoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public bool Seleccionado { get; set; }
}

public sealed class RolPermisosPostViewModel
{
    public int RolId { get; set; }
    public List<int> PermisoIds { get; set; } = new();
}
