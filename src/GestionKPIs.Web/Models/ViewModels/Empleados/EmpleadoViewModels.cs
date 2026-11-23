using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace GestionKPIs.Web.Models.ViewModels.Empleados;

public sealed class EmpleadoDireccionOptionViewModel
{
    public int DireccionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class EmpleadoAreaOptionViewModel
{
    public int AreaId { get; set; }
    public int DireccionId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
}

public sealed class EmpleadoNivelOptionViewModel
{
    public int NivelOrganizacionalId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }

    public string Texto => $"{Codigo} - {Nombre}";
}

public sealed class EmpleadoFormViewModel
{
    public int EmpleadoId { get; set; }

    [Required(ErrorMessage = "El código es obligatorio.")]
    [StringLength(30, ErrorMessage = "El código no puede exceder 30 caracteres.")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(200, ErrorMessage = "El nombre no puede exceder 200 caracteres.")]
    [Display(Name = "Nombre completo")]
    public string NombreCompleto { get; set; } = string.Empty;

    [StringLength(150, ErrorMessage = "El cargo no puede exceder 150 caracteres.")]
    public string? Cargo { get; set; }

    [StringLength(200, ErrorMessage = "El correo no puede exceder 200 caracteres.")]
    [EmailAddress(ErrorMessage = "Ingrese un correo electrónico válido.")]
    [Display(Name = "Correo electrónico")]
    public string? Correo { get; set; }

    [Required(ErrorMessage = "Debe seleccionar una dirección.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una dirección.")]
    [Display(Name = "Dirección")]
    public int DireccionId { get; set; }

    [Display(Name = "Área")]
    public int? AreaId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fecha de ingreso")]
    public DateOnly? FechaIngreso { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un nivel organizacional.")]
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un nivel organizacional.")]
    [Display(Name = "Nivel organizacional")]
    public int NivelOrganizacionalId { get; set; }

    [Required(ErrorMessage = "La fecha de vigencia del nivel es obligatoria.")]
    [DataType(DataType.Date)]
    [Display(Name = "Vigencia del nivel desde")]
    public DateOnly NivelVigenciaDesde { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public string? RowVersion { get; set; }

    // Datos del nivel vigente al abrir Editar.
    // Se usan para la confirmación visual del cambio de nivel.
    public int NivelOrganizacionalOriginalId { get; set; }

    public string NivelOrganizacionalOriginalTexto { get; set; }
        = string.Empty;

    public IReadOnlyList<EmpleadoDireccionOptionViewModel> Direcciones { get; set; }
        = Array.Empty<EmpleadoDireccionOptionViewModel>();

    public IReadOnlyList<EmpleadoAreaOptionViewModel> Areas { get; set; }
        = Array.Empty<EmpleadoAreaOptionViewModel>();

    public IReadOnlyList<EmpleadoNivelOptionViewModel> Niveles { get; set; }
        = Array.Empty<EmpleadoNivelOptionViewModel>();
}

public sealed class EmpleadoListItemViewModel
{
    public int EmpleadoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Cargo { get; set; }
    public string DireccionNombre { get; set; } = string.Empty;
    public string? AreaNombre { get; set; }
    public string? NivelCodigo { get; set; }
    public string? NivelNombre { get; set; }
    public bool Activo { get; set; }
    public string RowVersion { get; set; } = string.Empty;
}

public sealed class EmpleadoIndexViewModel
{
    public IReadOnlyList<EmpleadoListItemViewModel> Items { get; set; }
        = Array.Empty<EmpleadoListItemViewModel>();

    public IReadOnlyList<EmpleadoDireccionOptionViewModel> Direcciones { get; set; }
        = Array.Empty<EmpleadoDireccionOptionViewModel>();

    public IReadOnlyList<EmpleadoAreaOptionViewModel> Areas { get; set; }
        = Array.Empty<EmpleadoAreaOptionViewModel>();

    public IReadOnlyList<EmpleadoNivelOptionViewModel> Niveles { get; set; }
        = Array.Empty<EmpleadoNivelOptionViewModel>();

    public string Busqueda { get; set; } = string.Empty;
    public int? DireccionId { get; set; }
    public int? AreaId { get; set; }
    public int? NivelOrganizacionalId { get; set; }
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

public sealed class EmpleadoDetailsViewModel
{
    public int EmpleadoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Cargo { get; set; }
    public string? Correo { get; set; }
    public string DireccionNombre { get; set; } = string.Empty;
    public string? AreaNombre { get; set; }
    public DateOnly? FechaIngreso { get; set; }
    public string? NivelCodigo { get; set; }
    public string? NivelNombre { get; set; }
    public DateOnly? NivelVigenciaDesde { get; set; }
    public bool Activo { get; set; }
    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }
}


public sealed class EmpleadoCargaMasivaViewModel
{
    [Display(Name = "Archivo Excel")]
    public IFormFile? Archivo { get; set; }

    public string? NombreArchivo { get; set; }

    public string? TokenCarga { get; set; }

    public int FilasProcesadas { get; set; }

    public int RegistrosValidos { get; set; }

    public int RegistrosInvalidos { get; set; }

    public IReadOnlyList<EmpleadoCargaMasivaFilaViewModel> Filas { get; set; }
        = Array.Empty<EmpleadoCargaMasivaFilaViewModel>();

    public IReadOnlyList<EmpleadoCargaMasivaErrorViewModel> ErroresGenerales { get; set; }
        = Array.Empty<EmpleadoCargaMasivaErrorViewModel>();

    public bool ValidacionRealizada =>
        FilasProcesadas > 0 ||
        ErroresGenerales.Count > 0;

    public bool PuedeGuardar =>
        !string.IsNullOrWhiteSpace(TokenCarga) &&
        RegistrosValidos > 0;
}

public sealed class EmpleadoCargaMasivaFilaViewModel
{
    public int Fila { get; set; }

    public string Codigo { get; set; }
        = string.Empty;

    public string NombreCompleto { get; set; }
        = string.Empty;

    public string Cargo { get; set; }
        = string.Empty;

    public string Correo { get; set; }
        = string.Empty;

    public string Direccion { get; set; }
        = string.Empty;

    public string Area { get; set; }
        = string.Empty;

    public string NivelOrganizacional { get; set; }
        = string.Empty;

    public DateOnly? VigenciaDesde { get; set; }

    public DateOnly? FechaIngreso { get; set; }

    public bool EsValida { get; set; }

    public IReadOnlyList<string> Errores { get; set; }
        = Array.Empty<string>();
}

public sealed class EmpleadoCargaMasivaErrorViewModel
{
    public int Fila { get; set; }

    public string? Codigo { get; set; }

    public string Campo { get; set; }
        = string.Empty;

    public string Mensaje { get; set; }
        = string.Empty;
}

public sealed class EmpleadoCargaMasivaResultado
{
    public string? NombreArchivo { get; set; }

    public string? TokenCarga { get; set; }

    public int FilasProcesadas { get; set; }

    public int RegistrosValidos { get; set; }

    public int RegistrosInvalidos { get; set; }

    public List<EmpleadoCargaMasivaFilaViewModel> Filas { get; set; }
        = new();

    public List<EmpleadoCargaMasivaErrorViewModel> ErroresGenerales { get; set; }
        = new();
}

public sealed class EmpleadoCargaMasivaGuardarResultado
{
    public bool TokenValido { get; set; }

    public int TotalArchivo { get; set; }

    public int RegistrosSolicitados { get; set; }

    public int RegistrosInsertados { get; set; }

    public int RegistrosOmitidos { get; set; }

    public string Mensaje { get; set; }
        = string.Empty;

    public List<string> Errores { get; set; }
        = new();
}
