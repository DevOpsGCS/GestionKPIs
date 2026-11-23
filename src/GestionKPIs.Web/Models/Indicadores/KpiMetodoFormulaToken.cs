namespace GestionKPIs.Web.Models.Indicadores;

public sealed class KpiMetodoFormulaToken
{
    public int KpiMetodoFormulaTokenId { get; set; }

    public int KpiMetodoId { get; set; }

    public int Orden { get; set; }

    // Variable / Operador / Constante
    public string TipoToken { get; set; } = string.Empty;

    // Solo se utiliza cuando TipoToken = Variable.
    public int? FormulaVariableId { get; set; }

    // Valores válidos: + - * / ( )
    public string? Operador { get; set; }

    // Solo se utiliza cuando TipoToken = Constante.
    public decimal? ValorConstante { get; set; }

    // Numero / Porcentaje
    public string? TipoConstante { get; set; }

    public KpiMetodo KpiMetodo { get; set; } = null!;

    public FormulaVariable? FormulaVariable { get; set; }
}
