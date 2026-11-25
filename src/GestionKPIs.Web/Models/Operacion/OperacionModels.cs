using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.Evaluacion;
using GestionKPIs.Web.Models.Organizacion;

namespace GestionKPIs.Web.Models.Operacion;

public class Periodo
{
    public int PeriodoId { get; set; }

    public int EsquemaEvaluacionId { get; set; }

    public PeriodicidadKpi Periodicidad { get; set; }

    public int Anio { get; set; }
    public int NumeroPeriodo { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }

    public EstadoPeriodo Estado { get; set; }

    /// <summary>
    /// Indica si el usuario evaluador puede operar su propio registro durante este período.
    /// La regla se evalúa junto con permisos y alcance de datos.
    /// </summary>
    public bool PermiteAutoevaluacion { get; set; }

    public DateTimeOffset? FechaCierre { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    [Microsoft.EntityFrameworkCore.DeleteBehavior(
    Microsoft.EntityFrameworkCore.DeleteBehavior.NoAction)]
    public EsquemaEvaluacion EsquemaEvaluacion { get; set; } = null!;
}


public class EvaluacionKpi
{
    public int EvaluacionKpiId { get; set; }

    public int? KpiSujetoMedicionId { get; set; }
    public int PeriodoId { get; set; }
    public int KpiMetodoId { get; set; }
    public int? KpiMetaId { get; set; }
    public int ResponsableUsuarioId { get; set; }
    public int PerfilComponenteId { get; set; }
    public int KpiId { get; set; }
    public TipoSujetoMedicion TipoSujeto { get; set; }
    public int? AreaId { get; set; }
    public int? EmpleadoId { get; set; }

    public EstadoEvaluacion Estado { get; set; }
        = EstadoEvaluacion.Borrador;
    public decimal? ResultadoCalculado { get; set; }
    public decimal? PorcentajeCumplimiento { get; set; }
    public bool? CumpleMeta { get; set; }
    public string? ComentarioResponsable { get; set; }
    public int NumeroCicloRevision { get; set; }
    public int VersionRegistro { get; set; } = 1;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public int? EnviadoPorUsuarioId { get; set; }
    public DateTimeOffset? FechaEnvio { get; set; }

    public int? AprobadoPorUsuarioId { get; set; }
    public DateTimeOffset? FechaAprobacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();

    public KpiSujetoMedicion? KpiSujetoMedicion { get; set; }
    public Periodo Periodo { get; set; } = null!;
    public KpiMetodo KpiMetodo { get; set; } = null!;
    public KpiMeta? KpiMeta { get; set; }
    public PerfilComponente PerfilComponente { get; set; } = null!;
    public Kpi Kpi { get; set; } = null!;
    public Area? Area { get; set; }
    public Empleado? Empleado { get; set; }
    public Usuario ResponsableUsuario { get; set; } = null!;
    public Usuario? EnviadoPorUsuario { get; set; }
    public Usuario? AprobadoPorUsuario { get; set; }
}


public class EncuestaRespuesta
{
    public int EncuestaRespuestaId { get; set; }

    public int EvaluacionKpiId { get; set; }
    public int EncuestaPreguntaId { get; set; }

    public decimal ValorRespuesta { get; set; }

    public decimal? PorcentajePregunta { get; set; }

    public decimal? PesoPctAplicado { get; set; }

    public decimal? AportePonderado { get; set; }

    public DateTimeOffset FechaRegistro { get; set; }
        = DateTimeOffset.UtcNow;

    public int UsuarioRegistroId { get; set; }


    public EvaluacionKpi EvaluacionKpi { get; set; } = null!;
    public EncuestaPregunta EncuestaPregunta { get; set; } = null!;
    public Usuario UsuarioRegistro { get; set; } = null!;
}


public class FormulaValor
{
    public int FormulaValorId { get; set; }

    public int EvaluacionKpiId { get; set; }
    public int FormulaVariableId { get; set; }

    public decimal ValorNumero { get; set; }

    public DateTimeOffset FechaRegistro { get; set; }
        = DateTimeOffset.UtcNow;

    public int UsuarioRegistroId { get; set; }


    public EvaluacionKpi EvaluacionKpi { get; set; } = null!;
    public FormulaVariable FormulaVariable { get; set; } = null!;
    public Usuario UsuarioRegistro { get; set; } = null!;
}


public class Revision
{
    public int RevisionId { get; set; }

    public int EvaluacionKpiId { get; set; }

    public int CicloRevision { get; set; }

    public int RevisorUsuarioId { get; set; }

    public AccionRevision Accion { get; set; }

    public EstadoEvaluacion EstadoAnterior { get; set; }
    public EstadoEvaluacion EstadoNuevo { get; set; }

    public string? Comentario { get; set; }

    public DateTimeOffset FechaRevision { get; set; }
        = DateTimeOffset.UtcNow;


    public EvaluacionKpi EvaluacionKpi { get; set; } = null!;
    public Usuario RevisorUsuario { get; set; } = null!;
}