namespace GestionKPIs.Web.Models.Organizacion;

public class Direccion
{
    public int DireccionId { get; set; }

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

    public int DireccionId { get; set; }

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

    public Direccion Direccion { get; set; } = null!;
}

public class Empleado
{
    public int EmpleadoId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string NombreCompleto { get; set; } = string.Empty;

    public string? Cargo { get; set; }

    public string? Correo { get; set; }

    public int DireccionId { get; set; }

    public int? AreaId { get; set; }

    public DateOnly? FechaIngreso { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }

    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();

    public Direccion Direccion { get; set; } = null!;

    public Area? Area { get; set; }
}