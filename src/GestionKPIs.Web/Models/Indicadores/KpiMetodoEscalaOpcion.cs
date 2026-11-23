namespace GestionKPIs.Web.Models.Indicadores;

public sealed class KpiMetodoEscalaOpcion
{
    public int KpiMetodoEscalaOpcionId { get; set; }
    public int KpiMetodoId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Etiqueta { get; set; } = string.Empty;

    public decimal PorcentajeCumplimiento { get; set; }

    public int Orden { get; set; }
    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public KpiMetodo KpiMetodo { get; set; } = null!;
}
