using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Evaluacion;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Data.Seed;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider serviceProvider)
    {
        var context =
            serviceProvider.GetRequiredService<ApplicationDbContext>();

        // =====================================================
        // 1. NIVELES ORGANIZACIONALES
        // =====================================================

        var nivelN1 = await GetOrCreateNivelAsync(
            context,
            codigo: "N1",
            nombre: "Directores",
            descripcion:
                "Nivel organizacional correspondiente a Directores.",
            orden: 1
        );

        var nivelN2 = await GetOrCreateNivelAsync(
            context,
            codigo: "N2",
            nombre: "Gerentes y Jefes",
            descripcion:
                "Nivel organizacional correspondiente a Gerentes y Jefes.",
            orden: 2
        );

        var nivelN3 = await GetOrCreateNivelAsync(
            context,
            codigo: "N3",
            nombre: "Administrativo y Operativo",
            descripcion:
                "Nivel organizacional correspondiente al personal administrativo y operativo.",
            orden: 3
        );

        // =====================================================
        // 2. COMPONENTES DE EVALUACIÓN
        // =====================================================

        var componenteObjetivos =
            await GetOrCreateComponenteAsync(
                context,
                codigo: "ORG",
                nombre: "Objetivos Organizacionales",
                descripcion:
                    "Componente asociado al cumplimiento de los objetivos organizacionales y sus KPI.",
                orden: 1
            );

        var componenteIndividual =
            await GetOrCreateComponenteAsync(
                context,
                codigo: "IND",
                nombre: "Objetivos Individuales",
                descripcion:
                    "Componente correspondiente a los KPI de objetivos individuales.",
                orden: 2
            );

        var componenteAptitudes =
            await GetOrCreateComponenteAsync(
                context,
                codigo: "APT",
                nombre: "Evaluación de Aptitudes",
                descripcion:
                    "Componente correspondiente a los KPI de evaluación de aptitudes.",
                orden: 3
            );

        // =====================================================
        // 3. ESQUEMA 2026
        // =====================================================

        var esquema2026 =
            await GetOrCreateEsquemaAsync(
                context,
                codigo: "ESQ-2026",
                nombre: "Esquema de Evaluación 2026",
                descripcion:
                    "Esquema de evaluación correspondiente al año 2026.",
                vigenciaDesde: new DateOnly(2026, 1, 1),
                vigenciaHasta: new DateOnly(2026, 12, 31)
            );

        // =====================================================
        // 4. ESQUEMA 2027
        // =====================================================

        var esquema2027 =
            await GetOrCreateEsquemaAsync(
                context,
                codigo: "ESQ-2027",
                nombre: "Esquema de Evaluación 2027",
                descripcion:
                    "Esquema de evaluación individual por nivel organizacional.",
                vigenciaDesde: new DateOnly(2027, 1, 1),
                vigenciaHasta: new DateOnly(2027, 12, 31)
            );

        await context.SaveChangesAsync();

        // =====================================================
        // 5. SEGURIDAD
        // =====================================================

        await SecuritySeed.InitializeAsync(context);
        
        await EmployeeSecuritySeed.InitializeAsync(context);

        await EvaluationCatalogSecuritySeed.InitializeAsync(context);
    }

    // =========================================================
    // NIVEL
    // =========================================================

    private static async Task<NivelOrganizacional>
        GetOrCreateNivelAsync(
            ApplicationDbContext context,
            string codigo,
            string nombre,
            string descripcion,
            int orden)
    {
        var entidad =
            await context.NivelesOrganizacionales
                .FirstOrDefaultAsync(x =>
                    x.Codigo == codigo);

        if (entidad != null)
            return entidad;

        entidad = new NivelOrganizacional
        {
            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,
            Orden = orden,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = "SEED"
        };

        context.NivelesOrganizacionales.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }

    // =========================================================
    // COMPONENTE
    // =========================================================

    private static async Task<ComponenteEvaluacion>
        GetOrCreateComponenteAsync(
            ApplicationDbContext context,
            string codigo,
            string nombre,
            string descripcion,
            int orden)
    {
        var entidad =
            await context.ComponentesEvaluacion
                .FirstOrDefaultAsync(x =>
                    x.Codigo == codigo);

        if (entidad != null)
            return entidad;

        entidad = new ComponenteEvaluacion
        {
            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,
            Orden = orden,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = "SEED"
        };

        context.ComponentesEvaluacion.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }

    // =========================================================
    // ESQUEMA
    // =========================================================

    private static async Task<EsquemaEvaluacion>
        GetOrCreateEsquemaAsync(
            ApplicationDbContext context,
            string codigo,
            string nombre,
            string descripcion,
            DateOnly vigenciaDesde,
            DateOnly? vigenciaHasta)
    {
        var entidad =
            await context.EsquemasEvaluacion
                .FirstOrDefaultAsync(x =>
                    x.Codigo == codigo);

        if (entidad != null)
            return entidad;

        entidad = new EsquemaEvaluacion
        {
            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,
            VigenciaDesde = vigenciaDesde,
            VigenciaHasta = vigenciaHasta,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = "SEED"
        };

        context.EsquemasEvaluacion.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }

    // =========================================================
    // PERFIL
    // =========================================================

    private static async Task<PerfilEvaluacion>
        GetOrCreatePerfilAsync(
            ApplicationDbContext context,
            int esquemaEvaluacionId,
            string codigo,
            string nombre,
            string descripcion,
            TipoSujetoMedicion tipoSujeto,
            int? nivelOrganizacionalId)
    {
        var entidad =
            await context.PerfilesEvaluacion
                .FirstOrDefaultAsync(x =>
                    x.EsquemaEvaluacionId ==
                        esquemaEvaluacionId
                    &&
                    x.Codigo == codigo);

        if (entidad != null)
            return entidad;

        entidad = new PerfilEvaluacion
        {
            EsquemaEvaluacionId =
                esquemaEvaluacionId,

            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,

            TipoSujeto = tipoSujeto,

            NivelOrganizacionalId =
                nivelOrganizacionalId,

            Activo = true,

            FechaCreacion =
                DateTimeOffset.UtcNow,

            UsuarioCreacion = "SEED"
        };

        context.PerfilesEvaluacion.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }

    // =========================================================
    // COMPONENTE DEL PERFIL
    // =========================================================

    private static async Task<PerfilComponente>
        GetOrCreatePerfilComponenteAsync(
            ApplicationDbContext context,
            int perfilEvaluacionId,
            int componenteEvaluacionId,
            decimal pesoPct,
            int orden)
    {
        var entidad =
            await context.PerfilesComponentes
                .FirstOrDefaultAsync(x =>
                    x.PerfilEvaluacionId ==
                        perfilEvaluacionId
                    &&
                    x.ComponenteEvaluacionId ==
                        componenteEvaluacionId);

        if (entidad != null)
            return entidad;

        entidad = new PerfilComponente
        {
            PerfilEvaluacionId =
                perfilEvaluacionId,

            ComponenteEvaluacionId =
                componenteEvaluacionId,

            PesoPct = pesoPct,

            ModoPonderacionKpi =
                ModoPonderacionKpi.Igual,

            Orden = orden,

            Activo = true,

            FechaCreacion =
                DateTimeOffset.UtcNow,

            UsuarioCreacion = "SEED"
        };

        context.PerfilesComponentes.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }
}