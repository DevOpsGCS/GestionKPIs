namespace GestionKPIs.Web.Models.Enums;

public enum NivelAlcance
{
    Gerencia = 1,
    Area = 2
}

public enum TipoAsignacionKpi
{
    Responsable = 1,
    Revisor = 2
}

public enum TipoSujetoMedicion
{
    Area = 1,
    Empleado = 2
}

public enum TipoMetodoKpi
{
    Encuesta = 1,
    Formula = 2,
    Manual = 3,
    Checklist = 4
}

public enum TipoComparacionMeta
{
    MayorIgual = 1,
    MenorIgual = 2,
    Entre = 3,
    Igual = 4
}

public enum PeriodicidadKpi
{
    Mensual = 1,
    Trimestral = 2,
    Semestral = 3,
    Anual = 4
}

public enum EstadoPeriodo
{
    Abierto = 1,
    Cerrado = 2
}

public enum EstadoEvaluacion
{
    Borrador = 1,
    EnRevision = 2,
    DevueltoCorreccion = 3,
    Reenviado = 4,
    Aprobado = 5
}

public enum AccionRevision
{
    Aprobar = 1,
    Devolver = 2,
    Reabrir = 3
}

public enum TipoDatoVariable
{
    Entero = 1,
    Decimal = 2
}

public enum ModoPonderacionKpi
{
    Igual = 1,
    Manual = 2
}

public enum EstadoEvaluacionConsolidada
{
    Borrador = 1,
    Calculada = 2,
    Cerrada = 3
}

public enum AmbitoKpi
{
    Organizacion = 1,
    Direccion = 2,
    Area = 3
}