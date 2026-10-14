using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Organizacion;

namespace GestionKPIs.Web.Models.Seguridad;

public class Rol
{
    public int RolId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public bool EsSistema { get; set; }
    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
}


public class Permiso
{
    public int PermisoId { get; set; }

    public string Codigo { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();
}


public class RolPermiso
{
    public int RolPermisoId { get; set; }

    public int RolId { get; set; }
    public int PermisoId { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public Rol Rol { get; set; } = null!;
    public Permiso Permiso { get; set; } = null!;
}


public class Usuario
{
    public int UsuarioId { get; set; }

    // Se llenará posteriormente con el Object ID de Entra.
    // Durante desarrollo puede ser null.
    public string? EntraObjectId { get; set; }

    public string Correo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;

    public int RolId { get; set; }

    // El Área determina automáticamente la Gerencia principal.
    public int GerenciaId { get; set; }

    public int? AreaId { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset? FechaUltimoAcceso { get; set; }

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }

    public DateTimeOffset? FechaModificacion { get; set; }
    public string? UsuarioModificacion { get; set; }

    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();

    public Rol Rol { get; set; } = null!;
    public Gerencia Gerencia { get; set; } = null!;

    public Area? Area { get; set; }
}


public class UsuarioAlcance
{
    public int UsuarioAlcanceId { get; set; }

    public int UsuarioId { get; set; }

    public NivelAlcance Nivel { get; set; }

    public int GerenciaId { get; set; }

    public int? AreaId { get; set; }

    public bool Activo { get; set; } = true;

    public DateTimeOffset FechaCreacion { get; set; }
        = DateTimeOffset.UtcNow;

    public string? UsuarioCreacion { get; set; }


    public Usuario Usuario { get; set; } = null!;
    public Gerencia Gerencia { get; set; } = null!;
    public Area? Area { get; set; }
}