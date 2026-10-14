using GestionKPIs.Web.Models.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Data.Seed;

public static class SecuritySeed
{
    public static async Task InitializeAsync(
        ApplicationDbContext context)
    {
        // =====================================================
        // 1. CATÁLOGO DE PERMISOS
        // =====================================================

        var permisos = new[]
        {
            // DASHBOARD
            new PermisoSeed(
                "DASHBOARD.VER",
                "DASHBOARD",
                "Ver dashboard",
                "Permite visualizar los dashboard del sistema.",
                10
            ),

            // GERENCIAS
            new PermisoSeed(
                "GERENCIA.LISTAR",
                "GERENCIA",
                "Listar gerencias",
                "Permite consultar las gerencias.",
                100
            ),
            new PermisoSeed(
                "GERENCIA.CREAR",
                "GERENCIA",
                "Crear gerencias",
                "Permite crear gerencias.",
                101
            ),
            new PermisoSeed(
                "GERENCIA.EDITAR",
                "GERENCIA",
                "Editar gerencias",
                "Permite modificar gerencias.",
                102
            ),
            new PermisoSeed(
                "GERENCIA.INACTIVAR_RESTAURAR",
                "GERENCIA",
                "Inactivar o restaurar gerencias",
                "Permite cambiar el estado activo de una gerencia.",
                103
            ),

            // ÁREAS
            new PermisoSeed(
                "AREA.LISTAR",
                "AREA",
                "Listar áreas",
                "Permite consultar las áreas.",
                200
            ),
            new PermisoSeed(
                "AREA.CREAR",
                "AREA",
                "Crear áreas",
                "Permite crear áreas.",
                201
            ),
            new PermisoSeed(
                "AREA.EDITAR",
                "AREA",
                "Editar áreas",
                "Permite modificar áreas.",
                202
            ),
            new PermisoSeed(
                "AREA.INACTIVAR_RESTAURAR",
                "AREA",
                "Inactivar o restaurar áreas",
                "Permite cambiar el estado activo de un área.",
                203
            ),

            // NIVELES ORGANIZACIONALES
            new PermisoSeed(
                "NIVEL_ORG.LISTAR",
                "NIVEL_ORG",
                "Listar niveles organizacionales",
                "Permite consultar niveles organizacionales.",
                300
            ),
            new PermisoSeed(
                "NIVEL_ORG.CREAR",
                "NIVEL_ORG",
                "Crear niveles organizacionales",
                "Permite crear niveles organizacionales.",
                301
            ),
            new PermisoSeed(
                "NIVEL_ORG.EDITAR",
                "NIVEL_ORG",
                "Editar niveles organizacionales",
                "Permite modificar niveles organizacionales.",
                302
            ),
            new PermisoSeed(
                "NIVEL_ORG.INACTIVAR_RESTAURAR",
                "NIVEL_ORG",
                "Inactivar o restaurar niveles",
                "Permite cambiar el estado de un nivel organizacional.",
                303
            ),

            // OBJETIVOS ORGANIZACIONALES
            new PermisoSeed(
                "OBJETIVO_ORG.LISTAR",
                "OBJETIVO_ORG",
                "Listar objetivos organizacionales",
                "Permite consultar objetivos organizacionales.",
                400
            ),
            new PermisoSeed(
                "OBJETIVO_ORG.CREAR",
                "OBJETIVO_ORG",
                "Crear objetivos organizacionales",
                "Permite crear objetivos organizacionales.",
                401
            ),
            new PermisoSeed(
                "OBJETIVO_ORG.EDITAR",
                "OBJETIVO_ORG",
                "Editar objetivos organizacionales",
                "Permite modificar objetivos organizacionales.",
                402
            ),
            new PermisoSeed(
                "OBJETIVO_ORG.INACTIVAR_RESTAURAR",
                "OBJETIVO_ORG",
                "Inactivar o restaurar objetivos",
                "Permite cambiar el estado de los objetivos organizacionales.",
                403
            ),

            // KPI
            new PermisoSeed(
                "KPI.LISTAR",
                "KPI",
                "Listar KPI",
                "Permite consultar los KPI.",
                500
            ),
            new PermisoSeed(
                "KPI.CREAR",
                "KPI",
                "Crear KPI",
                "Permite crear KPI.",
                501
            ),
            new PermisoSeed(
                "KPI.EDITAR",
                "KPI",
                "Editar KPI",
                "Permite modificar KPI.",
                502
            ),
            new PermisoSeed(
                "KPI.INACTIVAR_RESTAURAR",
                "KPI",
                "Inactivar o restaurar KPI",
                "Permite cambiar el estado activo de un KPI.",
                503
            ),
            new PermisoSeed(
                "KPI.CONFIGURAR_SUJETOS",
                "KPI",
                "Configurar sujetos de medición",
                "Permite definir si un KPI se mide por área o por usuario.",
                504
            ),
            new PermisoSeed(
                "KPI.ASIGNAR",
                "KPI",
                "Asignar responsables y revisores",
                "Permite asignar responsables y revisores a los KPI.",
                505
            ),

            // MÉTODOS
            new PermisoSeed(
                "METODO.LISTAR",
                "METODO",
                "Consultar métodos",
                "Permite consultar la configuración de métodos de medición.",
                600
            ),
            new PermisoSeed(
                "METODO.CONFIGURAR",
                "METODO",
                "Configurar métodos",
                "Permite configurar encuestas, fórmulas y sus versiones.",
                601
            ),

            // METAS
            new PermisoSeed(
                "META.LISTAR",
                "META",
                "Consultar metas",
                "Permite consultar metas de los KPI.",
                700
            ),
            new PermisoSeed(
                "META.CONFIGURAR",
                "META",
                "Configurar metas",
                "Permite crear y modificar las metas de los KPI.",
                701
            ),

            // COMPONENTES DE EVALUACIÓN
            new PermisoSeed(
                "COMPONENTE.LISTAR",
                "COMPONENTE",
                "Listar componentes",
                "Permite consultar componentes de evaluación.",
                800
            ),
            new PermisoSeed(
                "COMPONENTE.CONFIGURAR",
                "COMPONENTE",
                "Configurar componentes",
                "Permite administrar los componentes de evaluación.",
                801
            ),

            // ESQUEMAS
            new PermisoSeed(
                "ESQUEMA.LISTAR",
                "ESQUEMA",
                "Listar esquemas",
                "Permite consultar esquemas de evaluación.",
                900
            ),
            new PermisoSeed(
                "ESQUEMA.CONFIGURAR",
                "ESQUEMA",
                "Configurar esquemas",
                "Permite crear y modificar esquemas de evaluación.",
                901
            ),

            // PERFILES
            new PermisoSeed(
                "PERFIL.LISTAR",
                "PERFIL",
                "Listar perfiles",
                "Permite consultar perfiles de evaluación.",
                1000
            ),
            new PermisoSeed(
                "PERFIL.CONFIGURAR",
                "PERFIL",
                "Configurar perfiles",
                "Permite configurar ponderaciones y KPI de los perfiles.",
                1001
            ),

            // PERIODOS
            new PermisoSeed(
                "PERIODO.LISTAR",
                "PERIODO",
                "Listar períodos",
                "Permite consultar períodos de evaluación.",
                1100
            ),
            new PermisoSeed(
                "PERIODO.ADMINISTRAR",
                "PERIODO",
                "Administrar períodos",
                "Permite crear, abrir y cerrar períodos.",
                1101
            ),

            // RESULTADOS / EVALUACIONES
            new PermisoSeed(
                "RESULTADO.LISTAR",
                "RESULTADO",
                "Consultar resultados",
                "Permite consultar resultados de KPI.",
                1200
            ),
            new PermisoSeed(
                "RESULTADO.CAPTURAR",
                "RESULTADO",
                "Capturar resultados",
                "Permite registrar evaluaciones de KPI.",
                1201
            ),
            new PermisoSeed(
                "RESULTADO.EDITAR",
                "RESULTADO",
                "Editar resultados",
                "Permite modificar evaluaciones que todavía sean editables.",
                1202
            ),
            new PermisoSeed(
                "RESULTADO.ENVIAR",
                "RESULTADO",
                "Enviar a revisión",
                "Permite enviar una evaluación al flujo de revisión.",
                1203
            ),
            new PermisoSeed(
                "RESULTADO.APROBAR",
                "RESULTADO",
                "Aprobar resultados",
                "Permite aprobar evaluaciones enviadas a revisión.",
                1204
            ),
            new PermisoSeed(
                "RESULTADO.DEVOLVER",
                "RESULTADO",
                "Devolver resultados",
                "Permite devolver una evaluación para corrección.",
                1205
            ),
            new PermisoSeed(
                "RESULTADO.REABRIR",
                "RESULTADO",
                "Reabrir resultados",
                "Permite reabrir evaluaciones previamente aprobadas.",
                1206
            ),

            // EVIDENCIAS
            new PermisoSeed(
                "EVIDENCIA.VER",
                "EVIDENCIA",
                "Ver evidencias",
                "Permite consultar evidencia documental.",
                1300
            ),
            new PermisoSeed(
                "EVIDENCIA.SUBIR",
                "EVIDENCIA",
                "Subir evidencias",
                "Permite adjuntar evidencia a una evaluación.",
                1301
            ),
            new PermisoSeed(
                "EVIDENCIA.INACTIVAR",
                "EVIDENCIA",
                "Inactivar evidencias",
                "Permite inactivar una referencia de evidencia.",
                1302
            ),

            // ROLES
            new PermisoSeed(
                "ROL.LISTAR",
                "ROL",
                "Listar roles",
                "Permite consultar roles.",
                1400
            ),
            new PermisoSeed(
                "ROL.CREAR",
                "ROL",
                "Crear roles",
                "Permite crear roles.",
                1401
            ),
            new PermisoSeed(
                "ROL.EDITAR",
                "ROL",
                "Editar roles",
                "Permite modificar roles y sus permisos.",
                1402
            ),
            new PermisoSeed(
                "ROL.INACTIVAR_RESTAURAR",
                "ROL",
                "Inactivar o restaurar roles",
                "Permite cambiar el estado de un rol.",
                1403
            ),

            // USUARIOS
            new PermisoSeed(
                "USUARIO.LISTAR",
                "USUARIO",
                "Listar usuarios",
                "Permite consultar usuarios.",
                1500
            ),
            new PermisoSeed(
                "USUARIO.CREAR",
                "USUARIO",
                "Crear usuarios",
                "Permite registrar usuarios de la aplicación.",
                1501
            ),
            new PermisoSeed(
                "USUARIO.EDITAR",
                "USUARIO",
                "Editar usuarios",
                "Permite modificar usuarios.",
                1502
            ),
            new PermisoSeed(
                "USUARIO.INACTIVAR_RESTAURAR",
                "USUARIO",
                "Inactivar o restaurar usuarios",
                "Permite cambiar el estado de un usuario.",
                1503
            ),
            new PermisoSeed(
                "USUARIO.ALCANCES",
                "USUARIO",
                "Configurar alcances",
                "Permite configurar gerencias y áreas a las que un usuario tiene acceso.",
                1504
            ),

            // AUDITORÍA
            new PermisoSeed(
                "AUDITORIA.VER",
                "AUDITORIA",
                "Consultar auditoría",
                "Permite consultar la bitácora de auditoría.",
                1600
            )
        };


        foreach (var permiso in permisos)
        {
            await GetOrCreatePermisoAsync(
                context,
                permiso.Codigo,
                permiso.Modulo,
                permiso.Nombre,
                permiso.Descripcion,
                permiso.Orden
            );
        }

        await context.SaveChangesAsync();


        // =====================================================
        // 2. ROLES BASE
        // =====================================================

        var administrador =
            await GetOrCreateRolAsync(
                context,
                "ADMINISTRADOR",
                "Administrador",
                "Acceso completo a la configuración y operación del sistema.",
                true
            );

        var responsable =
            await GetOrCreateRolAsync(
                context,
                "RESPONSABLE_KPI",
                "Responsable de KPI",
                "Usuario responsable de capturar y enviar resultados de KPI.",
                true
            );

        var revisador =
            await GetOrCreateRolAsync(
                context,
                "REVISADOR",
                "Revisador",
                "Usuario encargado de revisar, aprobar o devolver evaluaciones.",
                true
            );

        var consultaEjecutiva =
            await GetOrCreateRolAsync(
                context,
                "CONSULTA_EJECUTIVA",
                "Consulta Ejecutiva",
                "Rol de consulta de indicadores, resultados y dashboard.",
                true
            );

        await context.SaveChangesAsync();


        // =====================================================
        // 3. RECUPERAR PERMISOS
        // =====================================================

        var permisosDb =
            await context.Permisos
                .ToDictionaryAsync(
                    x => x.Codigo,
                    x => x
                );


        // =====================================================
        // 4. ADMINISTRADOR
        // Todos los permisos existentes
        // =====================================================

        await EnsureRolePermissionsAsync(
            context,
            administrador.RolId,
            permisosDb.Keys
        );


        // =====================================================
        // 5. RESPONSABLE DE KPI
        // =====================================================

        await EnsureRolePermissionsAsync(
            context,
            responsable.RolId,
            new[]
            {
                "DASHBOARD.VER",

                "OBJETIVO_ORG.LISTAR",

                "KPI.LISTAR",

                "METODO.LISTAR",
                "META.LISTAR",

                "PERIODO.LISTAR",

                "RESULTADO.LISTAR",
                "RESULTADO.CAPTURAR",
                "RESULTADO.EDITAR",
                "RESULTADO.ENVIAR",

                "EVIDENCIA.VER",
                "EVIDENCIA.SUBIR"
            }
        );


        // =====================================================
        // 6. REVISADOR
        // =====================================================

        await EnsureRolePermissionsAsync(
            context,
            revisador.RolId,
            new[]
            {
                "DASHBOARD.VER",

                "OBJETIVO_ORG.LISTAR",

                "KPI.LISTAR",

                "METODO.LISTAR",
                "META.LISTAR",

                "PERIODO.LISTAR",

                "RESULTADO.LISTAR",
                "RESULTADO.APROBAR",
                "RESULTADO.DEVOLVER",

                "EVIDENCIA.VER"
            }
        );


        // =====================================================
        // 7. CONSULTA EJECUTIVA
        // =====================================================

        await EnsureRolePermissionsAsync(
            context,
            consultaEjecutiva.RolId,
            new[]
            {
                "DASHBOARD.VER",

                "GERENCIA.LISTAR",
                "AREA.LISTAR",

                "NIVEL_ORG.LISTAR",
                "OBJETIVO_ORG.LISTAR",

                "KPI.LISTAR",

                "METODO.LISTAR",
                "META.LISTAR",

                "ESQUEMA.LISTAR",
                "PERFIL.LISTAR",
                "PERIODO.LISTAR",

                "RESULTADO.LISTAR",

                "EVIDENCIA.VER"
            }
        );


        await context.SaveChangesAsync();
    }


    // =========================================================
    // PERMISO
    // =========================================================

    private static async Task<Permiso> GetOrCreatePermisoAsync(
        ApplicationDbContext context,
        string codigo,
        string modulo,
        string nombre,
        string descripcion,
        int orden)
    {
        var entidad =
            await context.Permisos
                .FirstOrDefaultAsync(
                    x => x.Codigo == codigo
                );

        if (entidad != null)
            return entidad;

        entidad = new Permiso
        {
            Codigo = codigo,
            Modulo = modulo,
            Nombre = nombre,
            Descripcion = descripcion,
            Orden = orden,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow
        };

        context.Permisos.Add(entidad);

        return entidad;
    }


    // =========================================================
    // ROL
    // =========================================================

    private static async Task<Rol> GetOrCreateRolAsync(
        ApplicationDbContext context,
        string codigo,
        string nombre,
        string descripcion,
        bool esSistema)
    {
        var entidad =
            await context.Roles
                .FirstOrDefaultAsync(
                    x => x.Codigo == codigo
                );

        if (entidad != null)
            return entidad;

        entidad = new Rol
        {
            Codigo = codigo,
            Nombre = nombre,
            Descripcion = descripcion,
            EsSistema = esSistema,
            Activo = true,
            FechaCreacion = DateTimeOffset.UtcNow,
            UsuarioCreacion = "SEED"
        };

        context.Roles.Add(entidad);

        await context.SaveChangesAsync();

        return entidad;
    }


    // =========================================================
    // ROL - PERMISOS
    // =========================================================

    private static async Task EnsureRolePermissionsAsync(
        ApplicationDbContext context,
        int rolId,
        IEnumerable<string> codigosPermisos)
    {
        var codigos =
            codigosPermisos
                .Distinct()
                .ToList();

        var permisos =
            await context.Permisos
                .Where(x =>
                    codigos.Contains(x.Codigo))
                .ToListAsync();

        foreach (var permiso in permisos)
        {
            var existe =
                await context.RolesPermisos
                    .AnyAsync(x =>
                        x.RolId == rolId
                        &&
                        x.PermisoId ==
                            permiso.PermisoId
                    );

            if (existe)
                continue;

            context.RolesPermisos.Add(
                new RolPermiso
                {
                    RolId = rolId,
                    PermisoId = permiso.PermisoId,
                    Activo = true,
                    FechaCreacion =
                        DateTimeOffset.UtcNow,
                    UsuarioCreacion = "SEED"
                }
            );
        }
    }


    // =========================================================
    // DEFINICIÓN INTERNA DEL SEED
    // =========================================================

    private sealed record PermisoSeed(
        string Codigo,
        string Modulo,
        string Nombre,
        string Descripcion,
        int Orden
    );
}