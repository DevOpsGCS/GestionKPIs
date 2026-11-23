using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Operacion;

namespace GestionKPIs.Web.Models.Indicadores;

public class Kpi
{
    public int KpiId { get; set; }
    public int? ComponenteEvaluacionId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? InstruccionesCaptura { get; set; }
    public bool Activo { get; set; } = true;
    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;
    public string? UsuarioCreacion { get; set; }
    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }
    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
    public PeriodicidadKpi Periodicidad { get; set; }
    public ComponenteEvaluacion? ComponenteEvaluacion { get; set; }
}

public class KpiSujetoMedicion
{
    public int KpiSujetoMedicionId { get; set; }

    public int KpiId { get; set; }

    public TipoSujetoMedicion TipoSujeto { get; set; }

    // Se conserva el área del sujeto para mantener
    // correctamente el contexto organizacional histórico.
    public int? AreaId { get; set; }

    // Solo tendrá valor cuando TipoSujeto = Usuario.
    public int? EmpleadoId { get; set; }

    public int? PerfilComponenteId { get; set; }

    public decimal? PesoPct { get; set; }

    public DateOnly VigenciaDesde { get; set; }

    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();


    public Kpi Kpi { get; set; } = null!;

    public Area Area { get; set; } = null!;

    public Empleado? Empleado { get; set; }

    public PerfilComponente? PerfilComponente { get; set; }
}

public class KpiAsignacion
{
    public int KpiAsignacionId { get; set; }

    public int KpiSujetoMedicionId { get; set; }

    public int UsuarioId { get; set; }

    public TipoAsignacionKpi TipoAsignacion { get; set; }

    public bool EsPrincipal { get; set; }

    public DateOnly VigenciaDesde { get; set; }

    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public KpiSujetoMedicion KpiSujetoMedicion
        { get; set; } = null!;

    public Usuario Usuario { get; set; } = null!;
}

public class KpiMetodo
{
    public int KpiMetodoId { get; set; }

    public int KpiId { get; set; }

    public int Version { get; set; }

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public TipoMetodoKpi TipoMetodo { get; set; }

    public string? FormulaExpresion { get; set; }

    public decimal? EscalaMinima { get; set; }
    public decimal? EscalaMaxima { get; set; }

    public string UnidadResultado { get; set; } = "%";

    public int Decimales { get; set; } = 2;

    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();


    public Kpi Kpi { get; set; } = null!;
}


public class EncuestaPregunta
{
    public int EncuestaPreguntaId { get; set; }

    public int KpiMetodoId { get; set; }

    public int Orden { get; set; }

    public string Pregunta { get; set; } = string.Empty;

    public decimal? PesoPct { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public KpiMetodo KpiMetodo { get; set; } = null!;
}


public class FormulaVariable
{
    public int FormulaVariableId { get; set; }

    public int KpiMetodoId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public TipoDatoVariable TipoDato { get; set; }

    public decimal? ValorMinimo { get; set; }
    public decimal? ValorMaximo { get; set; }

    public int? Decimales { get; set; }

    public bool Requerido { get; set; } = true;

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public KpiMetodo KpiMetodo { get; set; } = null!;
}


public class KpiMeta
{
    public int KpiMetaId { get; set; }

    public int KpiId { get; set; }

    public int? PerfilComponenteId { get; set; }

    public int? PeriodoId { get; set; }

    public TipoSujetoMedicion? TipoSujeto { get; set; }

    public int? AreaId { get; set; }

    public int? EmpleadoId { get; set; }

    public int Version { get; set; }

    public decimal? ValorObjetivo { get; set; }

    public decimal? ValorMinimo { get; set; }
    public decimal? ValorMaximo { get; set; }

    public string? Descripcion { get; set; }

    public DateOnly VigenciaDesde { get; set; }
    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();

    public TipoComparacionMeta TipoComparacion { get; set; }

    public PerfilComponente? PerfilComponente { get; set; }

    public Periodo? Periodo { get; set; }

    public Area? Area { get; set; }

    public Empleado? Empleado { get; set; }

    public Kpi Kpi { get; set; } = null!;
}