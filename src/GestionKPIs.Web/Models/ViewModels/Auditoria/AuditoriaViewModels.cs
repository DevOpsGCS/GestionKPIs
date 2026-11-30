namespace GestionKPIs.Web.Models.ViewModels.Auditoria;

public sealed class AuditoriaIndexViewModel
{
    public string? Q { get; set; }
    public string? Tipo { get; set; }
    public string? Modulo { get; set; }
    public string? Accion { get; set; }
    public int? UsuarioId { get; set; }
    public DateTime? FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public int Total { get; set; }

    public IReadOnlyList<AuditoriaFilaViewModel> Filas { get; set; } =
        Array.Empty<AuditoriaFilaViewModel>();

    public IReadOnlyList<string> Modulos { get; set; } =
        Array.Empty<string>();

    public IReadOnlyList<string> Acciones { get; set; } =
        Array.Empty<string>();

    public IReadOnlyList<AuditoriaUsuarioFiltroViewModel> Usuarios { get; set; } =
        Array.Empty<AuditoriaUsuarioFiltroViewModel>();

    public int TotalPaginas =>
        Math.Max(1, (int)Math.Ceiling(
            Total / (double)Math.Max(1, PageSize)));
}

public sealed class AuditoriaFilaViewModel
{
    public long AuditoriaEventoId { get; set; }
    public Guid TraceId { get; set; }
    public DateTimeOffset FechaEvento { get; set; }

    public string? Usuario { get; set; }
    public string? Correo { get; set; }

    public string Modulo { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }
    public string Origen { get; set; } = string.Empty;

    public DateTimeOffset FechaElSalvador =>
        FechaEvento.ToOffset(TimeSpan.FromHours(-6));

    public string Tipo =>
        Modulo.Equals(
            "SEGURIDAD",
            StringComparison.OrdinalIgnoreCase)
                ? "Seguridad"
                : "Funcional";
}

public sealed class AuditoriaUsuarioFiltroViewModel
{
    public int UsuarioId { get; set; }
    public string Texto { get; set; } = string.Empty;
}

public sealed class AuditoriaDetalleViewModel
{
    public long AuditoriaEventoId { get; set; }
    public Guid TraceId { get; set; }
    public int? UsuarioId { get; set; }

    public string? Usuario { get; set; }
    public string? Correo { get; set; }

    public string Modulo { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Entidad { get; set; } = string.Empty;
    public string? EntidadId { get; set; }

    public string? DatosAnteriores { get; set; }
    public string? DatosNuevos { get; set; }
    public string? Detalle { get; set; }

    public string? DatosAnterioresFormateados { get; set; }
    public string? DatosNuevosFormateados { get; set; }
    public string? DetalleFormateado { get; set; }

    public string Origen { get; set; } = string.Empty;
    public DateTimeOffset FechaEvento { get; set; }

    public DateTimeOffset FechaElSalvador =>
        FechaEvento.ToOffset(TimeSpan.FromHours(-6));

    public string Tipo =>
        Modulo.Equals(
            "SEGURIDAD",
            StringComparison.OrdinalIgnoreCase)
                ? "Seguridad"
                : "Funcional";
}
