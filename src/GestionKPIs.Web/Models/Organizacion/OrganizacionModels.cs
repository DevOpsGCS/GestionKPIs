namespace GestionKPIs.Web.Models.Organizacion;

public class Gerencia
{
    public int GerenciaId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
}


public class Area
{
    public int AreaId { get; set; }

    public int GerenciaId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();


    public Gerencia Gerencia { get; set; } = null!;
}