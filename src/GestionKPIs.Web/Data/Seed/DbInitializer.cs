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
                codigo: "OBJ_ORG",
                nombre: "Objetivos Organizacionales",
                descripcion:
                    "Componente asociado al cumplimiento de los objetivos organizacionales y sus KPI.",
                orden: 1
            );

        var componenteIndividual =
            await GetOrCreateComponenteAsync(
                context,
                codigo: "EVAL_INDIV",
                nombre: "Evaluación Individual",
                descripcion:
                    "Componente correspondiente a la evaluación individual o evaluación propia del área.",
                orden: 2
            );

        var componenteClima =
            await GetOrCreateComponenteAsync(
                context,
                codigo: "CLIMA",
                nombre: "Clima Organizacional",
                descripcion:
                    "Componente correspondiente a los KPI de clima organizacional.",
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
        // 4. PERFIL ÁREA 2026
        // =====================================================

        var perfilArea2026 =
            await GetOrCreatePerfilAsync(
                context,
                esquema2026.EsquemaEvaluacionId,
                codigo: "AREA-2026",
                nombre: "Evaluación por Área 2026",
                descripcion:
                    "Perfil de evaluación utilizado para medición a nivel de área.",
                tipoSujeto: TipoSujetoMedicion.Area,
                nivelOrganizacionalId: null
            );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilArea2026.PerfilEvaluacionId,
            componenteObjetivos.ComponenteEvaluacionId,
            pesoPct: 70m,
            orden: 1
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilArea2026.PerfilEvaluacionId,
            componenteIndividual.ComponenteEvaluacionId,
            pesoPct: 25m,
            orden: 2
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilArea2026.PerfilEvaluacionId,
            componenteClima.ComponenteEvaluacionId,
            pesoPct: 5m,
            orden: 3
        );


        // =====================================================
        // 5. ESQUEMA 2027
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


        // =====================================================
        // 6. PERFIL N1
        //
        // 70% Objetivos
        // 25% Individual
        //  5% Clima
        // =====================================================

        var perfilN1 =
            await GetOrCreatePerfilAsync(
                context,
                esquema2027.EsquemaEvaluacionId,
                codigo: "N1-2027",
                nombre: "Nivel N1 - Directores",
                descripcion:
                    "Perfil de evaluación para personal nivel N1.",
                tipoSujeto: TipoSujetoMedicion.Usuario,
                nivelOrganizacionalId:
                    nivelN1.NivelOrganizacionalId
            );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN1.PerfilEvaluacionId,
            componenteObjetivos.ComponenteEvaluacionId,
            70m,
            1
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN1.PerfilEvaluacionId,
            componenteIndividual.ComponenteEvaluacionId,
            25m,
            2
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN1.PerfilEvaluacionId,
            componenteClima.ComponenteEvaluacionId,
            5m,
            3
        );


        // =====================================================
        // 7. PERFIL N2
        //
        // 60% Objetivos
        // 35% Individual
        //  5% Clima
        // =====================================================

        var perfilN2 =
            await GetOrCreatePerfilAsync(
                context,
                esquema2027.EsquemaEvaluacionId,
                codigo: "N2-2027",
                nombre: "Nivel N2 - Gerentes y Jefes",
                descripcion:
                    "Perfil de evaluación para personal nivel N2.",
                tipoSujeto: TipoSujetoMedicion.Usuario,
                nivelOrganizacionalId:
                    nivelN2.NivelOrganizacionalId
            );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN2.PerfilEvaluacionId,
            componenteObjetivos.ComponenteEvaluacionId,
            60m,
            1
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN2.PerfilEvaluacionId,
            componenteIndividual.ComponenteEvaluacionId,
            35m,
            2
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN2.PerfilEvaluacionId,
            componenteClima.ComponenteEvaluacionId,
            5m,
            3
        );


        // =====================================================
        // 8. PERFIL N3
        //
        // 50% Objetivos
        // 45% Individual
        //  5% Clima
        // =====================================================

        var perfilN3 =
            await GetOrCreatePerfilAsync(
                context,
                esquema2027.EsquemaEvaluacionId,
                codigo: "N3-2027",
                nombre: "Nivel N3 - Administrativo y Operativo",
                descripcion:
                    "Perfil de evaluación para personal nivel N3.",
                tipoSujeto: TipoSujetoMedicion.Usuario,
                nivelOrganizacionalId:
                    nivelN3.NivelOrganizacionalId
            );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN3.PerfilEvaluacionId,
            componenteObjetivos.ComponenteEvaluacionId,
            50m,
            1
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN3.PerfilEvaluacionId,
            componenteIndividual.ComponenteEvaluacionId,
            45m,
            2
        );

        await GetOrCreatePerfilComponenteAsync(
            context,
            perfilN3.PerfilEvaluacionId,
            componenteClima.ComponenteEvaluacionId,
            5m,
            3
        );

        // =====================================================
        // SEGURIDAD
        // =====================================================

        await SecuritySeed.InitializeAsync(context);


        await context.SaveChangesAsync();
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