using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.Seguridad;

namespace GestionKPIs.Web.Models.Evaluacion;


// ==========================================================
// NIVEL ORGANIZACIONAL
// ==========================================================

public class NivelOrganizacional
{
    public int NivelOrganizacionalId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
}

// ==========================================================
// HISTORIAL DE NIVEL DEL EMPLEADO
// ==========================================================

public class EmpleadoNivel
{
    public int EmpleadoNivelId { get; set; }

    public int EmpleadoId { get; set; }

    public int NivelOrganizacionalId { get; set; }

    public DateOnly VigenciaDesde { get; set; }

    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public Empleado Empleado { get; set; } = null!;

    public NivelOrganizacional NivelOrganizacional
        { get; set; } = null!;
}

// ==========================================================
// OBJETIVO ORGANIZACIONAL
// ==========================================================

public class ObjetivoOrganizacional
{
    public int ObjetivoOrganizacionalId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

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
}


// ==========================================================
// COMPONENTE DE EVALUACIÓN
//
// Ejemplo:
// OBJ_ORG
// EVAL_INDIVIDUAL
// CLIMA
// ==========================================================

public class ComponenteEvaluacion
{
    public int ComponenteEvaluacionId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
}


// ==========================================================
// ESQUEMA DE EVALUACIÓN
//
// Ejemplo:
// Evaluación 2026
// Evaluación 2027
// ==========================================================

public class EsquemaEvaluacion
{
    public int EsquemaEvaluacionId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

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
}


// ==========================================================
// PERFIL DE EVALUACIÓN
//
// Ejemplos:
//
// Área 2026
// N1 2027
// N2 2027
// N3 2027
// ==========================================================

public class PerfilEvaluacion
{
    public int PerfilEvaluacionId { get; set; }

    public int EsquemaEvaluacionId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public TipoSujetoMedicion TipoSujeto { get; set; }

    public int? NivelOrganizacionalId { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();


    public EsquemaEvaluacion EsquemaEvaluacion
        { get; set; } = null!;

    public NivelOrganizacional? NivelOrganizacional
        { get; set; }
}


// ==========================================================
// COMPONENTES DEL PERFIL
//
// Ejemplo perfil N1:
//
// Objetivos     70
// Individual    25
// Clima          5
// ==========================================================

public class PerfilComponente
{
    public int PerfilComponenteId { get; set; }

    public int PerfilEvaluacionId { get; set; }

    public int ComponenteEvaluacionId { get; set; }

    public decimal PesoPct { get; set; }

    public ModoPonderacionKpi ModoPonderacionKpi
        { get; set; } = ModoPonderacionKpi.Igual;

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public PerfilEvaluacion PerfilEvaluacion
        { get; set; } = null!;

    public ComponenteEvaluacion ComponenteEvaluacion
        { get; set; } = null!;
}


// ==========================================================
// KPI QUE FORMAN PARTE DE UN COMPONENTE/PERFIL
// ==========================================================

public class PerfilComponenteKpi
{
    public int PerfilComponenteKpiId { get; set; }

    public int PerfilComponenteId { get; set; }

    public int KpiId { get; set; }

    // Solo se utilizará cuando el KPI pertenezca
    // al componente Objetivos Organizacionales.
    public int? ObjetivoOrganizacionalId { get; set; }

    // NULL cuando la ponderación sea automática/igual.
    public decimal? PesoPct { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public PerfilComponente PerfilComponente
        { get; set; } = null!;

    public Kpi Kpi { get; set; } = null!;

    public ObjetivoOrganizacional? ObjetivoOrganizacional
        { get; set; }
}


// ==========================================================
// EVALUACIÓN FINAL / CONSOLIDADA
// ==========================================================

public class EvaluacionConsolidada
{
    public int EvaluacionConsolidadaId { get; set; }

    public int PerfilEvaluacionId { get; set; }

    public int PeriodoId { get; set; }

    public TipoSujetoMedicion TipoSujeto { get; set; }

    // Contexto organizacional histórico.
    public int DireccionId { get; set; }

    public int? AreaId { get; set; }

    public int? EmpleadoId { get; set; }

    public int? NivelOrganizacionalId { get; set; }

    public decimal? NotaFinal { get; set; }

    public EstadoEvaluacionConsolidada Estado { get; set; }
        = EstadoEvaluacionConsolidada.Borrador;

    public DateTimeOffset? FechaCalculo { get; set; }

    public DateTimeOffset? FechaCierre { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();

    public PerfilEvaluacion PerfilEvaluacion
        { get; set; } = null!;

    public Periodo Periodo { get; set; } = null!;

    public Direccion Direccion { get; set; } = null!;

    public Area? Area { get; set; }

    public Empleado? Empleado { get; set; }

    public NivelOrganizacional? NivelOrganizacional
        { get; set; }
}


// ==========================================================
// RESULTADO POR COMPONENTE
// ==========================================================

public class EvaluacionConsolidadaComponente
{
    public int EvaluacionConsolidadaComponenteId { get; set; }

    public int EvaluacionConsolidadaId { get; set; }

    public int PerfilComponenteId { get; set; }

    public decimal ResultadoComponente { get; set; }

    public decimal PesoPctAplicado { get; set; }

    public decimal AporteNotaFinal { get; set; }

    public DateTimeOffset FechaCalculo { get; set; }
        = DateTimeOffset.UtcNow;


    public EvaluacionConsolidada EvaluacionConsolidada
        { get; set; } = null!;

    public PerfilComponente PerfilComponente
        { get; set; } = null!;
}

public class KpiObjetivoOrganizacional
{
    public int KpiObjetivoOrganizacionalId { get; set; }

    public int KpiId { get; set; }

    public int ObjetivoOrganizacionalId { get; set; }

    public DateOnly VigenciaDesde { get; set; }

    public DateOnly? VigenciaHasta { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public Kpi Kpi { get; set; } = null!;

    public ObjetivoOrganizacional ObjetivoOrganizacional
        { get; set; } = null!;
}