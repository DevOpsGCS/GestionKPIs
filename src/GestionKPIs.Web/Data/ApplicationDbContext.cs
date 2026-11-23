using GestionKPIs.Web.Models.Auditoria;
using GestionKPIs.Web.Models.Documental;
using GestionKPIs.Web.Models.Enums;
using GestionKPIs.Web.Models.Indicadores;
using GestionKPIs.Web.Models.Operacion;
using GestionKPIs.Web.Models.Organizacion;
using GestionKPIs.Web.Models.Seguridad;
using GestionKPIs.Web.Models.Evaluacion;
using Microsoft.EntityFrameworkCore;

namespace GestionKPIs.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }


    // =====================================================
    // ORGANIZACIÓN
    // =====================================================

    public DbSet<Direccion> Direcciones => Set<Direccion>();
    public DbSet<Area> Areas => Set<Area>();
    public DbSet<Empleado> Empleados => Set<Empleado>();

    // =====================================================
    // SEGURIDAD
    // =====================================================

    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<Permiso> Permisos => Set<Permiso>();
    public DbSet<RolPermiso> RolesPermisos => Set<RolPermiso>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioAlcance> UsuariosAlcances =>
        Set<UsuarioAlcance>();


    // =====================================================
    // KPI
    // =====================================================

    public DbSet<Kpi> KPIs => Set<Kpi>();
    
    public DbSet<KpiSujetoMedicion> KPIsSujetosMedicion =>
        Set<KpiSujetoMedicion>();
    public DbSet<KpiAsignacion> KPIsAsignaciones =>
        Set<KpiAsignacion>();

    public DbSet<KpiMetodo> KPIsMetodos =>
        Set<KpiMetodo>();

    public DbSet<EncuestaPregunta> EncuestaPreguntas =>
        Set<EncuestaPregunta>();

    public DbSet<FormulaVariable> FormulaVariables =>
        Set<FormulaVariable>();

    public DbSet<KpiMetodoEscalaOpcion> KPIsMetodosEscalaOpciones =>
    Set<KpiMetodoEscalaOpcion>();

    public DbSet<KpiMetodoFormulaToken> KPIsMetodosFormulaTokens =>
    Set<KpiMetodoFormulaToken>();

    public DbSet<KpiMeta> KPIsMetas =>
        Set<KpiMeta>();


    // =====================================================
    // OPERACIÓN
    // =====================================================

    public DbSet<Periodo> Periodos =>
        Set<Periodo>();

    public DbSet<EvaluacionKpi> EvaluacionesKPIs =>
        Set<EvaluacionKpi>();

    public DbSet<EncuestaRespuesta> EncuestaRespuestas =>
        Set<EncuestaRespuesta>();

    public DbSet<FormulaValor> FormulaValores =>
        Set<FormulaValor>();

    public DbSet<Revision> Revisiones =>
        Set<Revision>();


    // =====================================================
    // DOCUMENTAL
    // =====================================================

    public DbSet<Evidencia> Evidencias =>
        Set<Evidencia>();


    // =====================================================
    // AUDITORÍA
    // =====================================================

    public DbSet<AuditoriaEvento> AuditoriaEventos =>
        Set<AuditoriaEvento>();
    
    // =====================================================
    // FRAMEWORK DE EVALUACIÓN
    // =====================================================

    public DbSet<NivelOrganizacional> NivelesOrganizacionales =>
        Set<NivelOrganizacional>();

    public DbSet<EmpleadoNivel> EmpleadosNiveles =>
        Set<EmpleadoNivel>();

    public DbSet<ObjetivoOrganizacional> ObjetivosOrganizacionales =>
        Set<ObjetivoOrganizacional>();

    public DbSet<ComponenteEvaluacion> ComponentesEvaluacion =>
        Set<ComponenteEvaluacion>();

    public DbSet<EsquemaEvaluacion> EsquemasEvaluacion =>
        Set<EsquemaEvaluacion>();

    public DbSet<PerfilEvaluacion> PerfilesEvaluacion =>
        Set<PerfilEvaluacion>();

    public DbSet<PerfilComponente> PerfilesComponentes =>
        Set<PerfilComponente>();

    public DbSet<PerfilComponenteKpi> PerfilesComponentesKPIs =>
        Set<PerfilComponenteKpi>();

    public DbSet<EvaluacionConsolidada> EvaluacionesConsolidadas =>
        Set<EvaluacionConsolidada>();

    public DbSet<EvaluacionConsolidadaComponente>
        EvaluacionesConsolidadasComponentes =>
            Set<EvaluacionConsolidadaComponente>();
    
    public DbSet<KpiObjetivoOrganizacional>
        KPIsObjetivosOrganizacionales =>
            Set<KpiObjetivoOrganizacional>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Todo nuestro modelo estará bajo:
        // GestionKPIs.kpi
        modelBuilder.HasDefaultSchema("kpi");


        // =================================================
        // DIRECCIONES
        // =================================================

        modelBuilder.Entity<Direccion>(entity =>
        {
            entity.ToTable("Direcciones");

            entity.HasKey(x => x.DireccionId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.UsuarioCreacion)
                .HasMaxLength(150);

            entity.Property(x => x.UsuarioModificacion)
                .HasMaxLength(150);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();

            entity.HasIndex(x => x.Nombre)
                .IsUnique();
        });


        // =================================================
        // ÁREAS
        // =================================================

        modelBuilder.Entity<Area>(entity =>
        {
            entity.ToTable("Areas");

            entity.HasKey(x => x.AreaId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.DireccionId,
                x.Codigo
            })
            .IsUnique();

            entity.HasOne(x => x.Direccion)
                .WithMany()
                .HasForeignKey(x => x.DireccionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // EMPLEADOS
        // =================================================

        modelBuilder.Entity<Empleado>(entity =>
        {
            entity.ToTable("Empleados");

            entity.HasKey(x => x.EmpleadoId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.NombreCompleto)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Cargo)
                .HasMaxLength(150);

            entity.Property(x => x.Correo)
                .HasMaxLength(200);

            entity.Property(x => x.UsuarioCreacion)
                .HasMaxLength(150);

            entity.Property(x => x.UsuarioModificacion)
                .HasMaxLength(150);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();

            entity.HasIndex(x => x.Correo);

            entity.HasIndex(x => x.DireccionId);

            entity.HasIndex(x => x.AreaId);

            entity.HasOne(x => x.Direccion)
                .WithMany()
                .HasForeignKey(x => x.DireccionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);
        });        

        // =================================================
        // ROLES
        // =================================================

        modelBuilder.Entity<Rol>(entity =>
        {
            entity.ToTable("Roles");

            entity.HasKey(x => x.RolId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });


        // =================================================
        // PERMISOS
        // =================================================

        modelBuilder.Entity<Permiso>(entity =>
        {
            entity.ToTable("Permisos");

            entity.HasKey(x => x.PermisoId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Modulo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });


        // =================================================
        // ROL - PERMISO
        // =================================================

        modelBuilder.Entity<RolPermiso>(entity =>
        {
            entity.ToTable("RolesPermisos");

            entity.HasKey(x => x.RolPermisoId);

            entity.HasIndex(x => new
            {
                x.RolId,
                x.PermisoId
            })
            .IsUnique();

            entity.HasOne(x => x.Rol)
                .WithMany()
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Permiso)
                .WithMany()
                .HasForeignKey(x => x.PermisoId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // USUARIOS
        // =================================================

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");

            entity.HasKey(x => x.UsuarioId);

            entity.Property(x => x.EntraObjectId)
                .HasMaxLength(100);

            entity.Property(x => x.Correo)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Correo)
                .IsUnique();

            entity.HasIndex(x => x.EntraObjectId)
                .IsUnique()
                .HasFilter("[EntraObjectId] IS NOT NULL");

            entity.HasIndex(x => x.EmpleadoId)
                .IsUnique()
                .HasFilter("[EmpleadoId] IS NOT NULL");

            entity.HasOne(x => x.Rol)
                .WithMany()
                .HasForeignKey(x => x.RolId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // ALCANCES
        // =================================================

        modelBuilder.Entity<UsuarioAlcance>(entity =>
        {
            entity.ToTable(
                "UsuariosAlcances",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_UsuariosAlcances_Nivel",
                        """
                        (
                            ([Nivel] = 'Direccion'
                             AND [AreaId] IS NULL)
                            OR
                            ([Nivel] = 'Area'
                             AND [AreaId] IS NOT NULL)
                        )
                        """
                    );
                });

            entity.HasKey(x => x.UsuarioAlcanceId);

            entity.Property(x => x.Nivel)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasIndex(x => new
            {
                x.UsuarioId,
                x.Nivel,
                x.DireccionId,
                x.AreaId
            })
            .IsUnique();

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Direccion)
                .WithMany()
                .HasForeignKey(x => x.DireccionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // KPI
        // =================================================

        modelBuilder.Entity<Kpi>(entity =>
        {
            entity.ToTable("KPIs");

            entity.HasKey(x => x.KpiId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.InstruccionesCaptura)
                .HasMaxLength(2000);

            entity.Property(x => x.Periodicidad)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
                
            entity.HasIndex(x => x.ComponenteEvaluacionId);

            entity.HasOne(x => x.ComponenteEvaluacion)
                .WithMany()
                .HasForeignKey(x => x.ComponenteEvaluacionId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // SUJETOS DE MEDICIÓN DEL KPI
        // =================================================

        modelBuilder.Entity<KpiSujetoMedicion>(entity =>
        {
            entity.ToTable(
                "KPIsSujetosMedicion",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsSujetosMedicion_Tipo",
                        """
                        (
                            ([TipoSujeto] = 'Area'
                             AND [AreaId] IS NOT NULL
                             AND [EmpleadoId] IS NULL)
                            OR
                            ([TipoSujeto] = 'Empleado'
                             AND [AreaId] IS NULL
                             AND [EmpleadoId] IS NOT NULL)
                        )
                        """
                    );

                    table.HasCheckConstraint(
                        "CK_KPIsSujetosMedicion_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );

                    table.HasCheckConstraint(
                        "CK_KPIsSujetosMedicion_PerfilPeso",
                        """
                        (
                            ([PerfilComponenteId] IS NULL
                             AND [PesoPct] IS NULL)
                            OR
                            ([PerfilComponenteId] IS NOT NULL
                             AND [PesoPct] > 0
                             AND [PesoPct] <= 100)
                        )
                        """
                    );
                });

            entity.HasKey(x =>
                x.KpiSujetoMedicionId);

            entity.Property(x => x.TipoSujeto)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.PesoPct)
                .HasPrecision(9, 4);

            entity.Property(x => x.UsuarioCreacion)
                .HasMaxLength(150);

            entity.Property(x => x.UsuarioModificacion)
                .HasMaxLength(150);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.AreaId,
                x.VigenciaDesde
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Area' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [AreaId] IS NOT NULL"
            );

            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.EmpleadoId,
                x.VigenciaDesde
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Empleado' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [EmpleadoId] IS NOT NULL"
            );

            entity.HasIndex(x => new
            {
                x.KpiId,
                x.Activo
            });

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.PerfilComponente)
                .WithMany()
                .HasForeignKey(x => x.PerfilComponenteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // ASIGNACIONES DEL SUJETO KPI
        // =================================================

        modelBuilder.Entity<KpiAsignacion>(entity =>
        {
            entity.ToTable(
                "KPIsAsignaciones",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsAsignaciones_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );
                });

            entity.HasKey(x =>
                x.KpiAsignacionId);

            entity.Property(x => x.TipoAsignacion)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.UsuarioCreacion)
                .HasMaxLength(150);

            entity.HasIndex(x => new
            {
                x.KpiSujetoMedicionId,
                x.UsuarioId,
                x.TipoAsignacion,
                x.VigenciaDesde
            })
            .IsUnique();

            entity.HasOne(x =>
                    x.KpiSujetoMedicion)
                .WithMany()
                .HasForeignKey(x =>
                    x.KpiSujetoMedicionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // MÉTODOS KPI
        // =================================================

        modelBuilder.Entity<KpiMetodo>(entity =>
        {
            entity.ToTable(
                "KPIsMetodos",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsMetodos_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );

                    table.HasCheckConstraint(
                        "CK_KPIsMetodos_Decimales",
                        "[Decimales] BETWEEN 0 AND 6"
                    );
                });

            entity.HasKey(x => x.KpiMetodoId);

            entity.Property(x => x.TipoMetodo)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.FormulaExpresion)
                .HasMaxLength(2000);

            entity.Property(x => x.EscalaMinima)
                .HasPrecision(18, 6);

            entity.Property(x => x.EscalaMaxima)
                .HasPrecision(18, 6);

            entity.Property(x => x.UnidadResultado)
                .HasMaxLength(50);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.KpiId,
                x.Version
            })
            .IsUnique();

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // ESCALA EN METODOS KPI
        // =================================================

        modelBuilder.Entity<KpiMetodoEscalaOpcion>(entity =>
        {
            entity.ToTable(
                "KPIsMetodosEscalaOpciones",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsMetodosEscalaOpciones_Porcentaje",
                        "[PorcentajeCumplimiento] >= 0 AND [PorcentajeCumplimiento] <= 999.99"
                    );

                    table.HasCheckConstraint(
                        "CK_KPIsMetodosEscalaOpciones_Orden",
                        "[Orden] > 0"
                    );
                });

            entity.HasKey(x =>
                x.KpiMetodoEscalaOpcionId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Etiqueta)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.PorcentajeCumplimiento)
                .HasPrecision(9, 2);

            entity.Property(x => x.UsuarioCreacion)
                .HasMaxLength(150);

            entity.Property(x => x.UsuarioModificacion)
                .HasMaxLength(150);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Codigo
            })
            .IsUnique();

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Orden
            })
            .IsUnique();

            entity.HasOne(x => x.KpiMetodo)
                .WithMany()
                .HasForeignKey(x => x.KpiMetodoId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // PREGUNTAS
        // =================================================

        modelBuilder.Entity<EncuestaPregunta>(entity =>
        {
            entity.ToTable(
                "EncuestaPreguntas",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_EncuestaPreguntas_Peso",
                        """
                        [PesoPct] IS NULL
                        OR ([PesoPct] >= 0 AND [PesoPct] <= 100)
                        """
                    );
                });

            entity.HasKey(x => x.EncuestaPreguntaId);

            entity.Property(x => x.Pregunta)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(x => x.PesoPct)
                .HasPrecision(9, 4);

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Orden
            })
            .IsUnique();

            entity.HasOne(x => x.KpiMetodo)
                .WithMany()
                .HasForeignKey(x => x.KpiMetodoId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // VARIABLES DE FÓRMULA
        // =================================================

        modelBuilder.Entity<FormulaVariable>(entity =>
        {
            entity.ToTable("FormulaVariables");

            entity.HasKey(x => x.FormulaVariableId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.TipoDato)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.ValorMinimo)
                .HasPrecision(18, 6);

            entity.Property(x => x.ValorMaximo)
                .HasPrecision(18, 6);

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Codigo
            })
            .IsUnique();

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Orden
            })
            .IsUnique();

            entity.HasOne(x => x.KpiMetodo)
                .WithMany()
                .HasForeignKey(x => x.KpiMetodoId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // METODOS FÓRMULA TOKEN
        // =================================================

        modelBuilder.Entity<KpiMetodoFormulaToken>(entity =>
        {
            entity.ToTable(
                "KPIsMetodosFormulaTokens",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsMetodosFormulaTokens_Orden",
                        "[Orden] > 0"
                    );

                    table.HasCheckConstraint(
                        "CK_KPIsMetodosFormulaTokens_Tipo",
                        """
                        (
                            [TipoToken] = 'Variable'
                            AND [FormulaVariableId] IS NOT NULL
                            AND [Operador] IS NULL
                            AND [ValorConstante] IS NULL
                            AND [TipoConstante] IS NULL
                        )
                        OR
                        (
                            [TipoToken] = 'Operador'
                            AND [FormulaVariableId] IS NULL
                            AND [Operador] IN ('+', '-', '*', '/', '(', ')')
                            AND [ValorConstante] IS NULL
                            AND [TipoConstante] IS NULL
                        )
                        OR
                        (
                            [TipoToken] = 'Constante'
                            AND [FormulaVariableId] IS NULL
                            AND [Operador] IS NULL
                            AND [ValorConstante] IS NOT NULL
                            AND [ValorConstante] >= 0
                            AND [TipoConstante] IN ('Numero', 'Porcentaje')
                            AND (
                                [TipoConstante] <> 'Porcentaje'
                                OR [ValorConstante] <= 999.99
                            )
                        )
                        """
                    );
                });

            entity.HasKey(x =>
                x.KpiMetodoFormulaTokenId);

            entity.Property(x => x.TipoToken)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Operador)
                .HasMaxLength(2);

            entity.Property(x => x.ValorConstante)
                .HasPrecision(18, 6);

            entity.Property(x => x.TipoConstante)
                .HasMaxLength(20);

            entity.HasIndex(x => new
            {
                x.KpiMetodoId,
                x.Orden
            })
            .IsUnique();

            entity.HasIndex(x =>
                x.FormulaVariableId);

            entity.HasOne(x => x.KpiMetodo)
                .WithMany()
                .HasForeignKey(x => x.KpiMetodoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.FormulaVariable)
                .WithMany()
                .HasForeignKey(x => x.FormulaVariableId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // METAS
        // =================================================

        modelBuilder.Entity<KpiMeta>(entity =>
        {
            entity.ToTable(
                "KPIsMetas",
                table =>
                {
                    // SQL Server no permite OUTPUT directo en tablas con triggers habilitados.
                    // Esta tabla tiene TR_KPIsMetas_BloqueoPeriodoCerrado.
                    table.UseSqlOutputClause(false);

                    table.HasCheckConstraint(
                        "CK_KPIsMetas_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );

                    // Permite temporalmente registros antiguos que todavía
                    // no tengan sujeto/período, pero obliga consistencia
                    // para todas las nuevas metas del modelo.
                    table.HasCheckConstraint(
                        "CK_KPIsMetas_SujetoPeriodo",
                        """
                        (
                            [PerfilComponenteId] IS NULL
                            AND [PeriodoId] IS NULL
                            AND [TipoSujeto] IS NULL
                            AND [AreaId] IS NULL
                            AND [EmpleadoId] IS NULL
                        )
                        OR
                        (
                            [PerfilComponenteId] IS NOT NULL
                            AND [PeriodoId] IS NOT NULL
                            AND
                            (
                                (
                                    [TipoSujeto] = 'Area'
                                    AND [AreaId] IS NOT NULL
                                    AND [EmpleadoId] IS NULL
                                )
                                OR
                                (
                                    [TipoSujeto] = 'Empleado'
                                    AND [AreaId] IS NULL
                                    AND [EmpleadoId] IS NOT NULL
                                )
                            )
                        )
                        """
                    );
                });

            entity.HasKey(x => x.KpiMetaId);

            entity.Property(x => x.TipoComparacion)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.TipoSujeto)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.ValorObjetivo)
                .HasPrecision(18, 6);

            entity.Property(x => x.ValorMinimo)
                .HasPrecision(18, 6);

            entity.Property(x => x.ValorMaximo)
                .HasPrecision(18, 6);

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            // El índice antiguo único (KpiId + Version) ya NO sirve,
            // porque un mismo KPI tendrá metas para muchos sujetos/períodos.
            entity.HasIndex(x => x.KpiId);

            // Historial de versiones por Área.
            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.AreaId,
                x.Version
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Area' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [PeriodoId] IS NOT NULL " +
                "AND [AreaId] IS NOT NULL"
            );

            // Historial de versiones por Empleado.
            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.EmpleadoId,
                x.Version
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Empleado' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [PeriodoId] IS NOT NULL " +
                "AND [EmpleadoId] IS NOT NULL"
            );

            // Solo puede existir UNA meta activa para la combinación
            // Área + componente + KPI + período.
            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.AreaId
            })
            .IsUnique()
            .HasFilter(
                "[Activo] = 1 " +
                "AND [TipoSujeto] = 'Area' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [PeriodoId] IS NOT NULL " +
                "AND [AreaId] IS NOT NULL"
            );

            // Solo puede existir UNA meta activa para la combinación
            // Empleado + componente + KPI + período.
            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.EmpleadoId
            })
            .IsUnique()
            .HasFilter(
                "[Activo] = 1 " +
                "AND [TipoSujeto] = 'Empleado' " +
                "AND [PerfilComponenteId] IS NOT NULL " +
                "AND [PeriodoId] IS NOT NULL " +
                "AND [EmpleadoId] IS NOT NULL"
            );

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.PerfilComponente)
                .WithMany()
                .HasForeignKey(x => x.PerfilComponenteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Periodo)
                .WithMany()
                .HasForeignKey(x => x.PeriodoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // PERIODOS
        // =================================================

        modelBuilder.Entity<Periodo>(entity =>
        {
            entity.ToTable(
                "Periodos",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_Periodos_Fechas",
                        "[FechaFin] >= [FechaInicio]"
                    );
                });

            entity.HasKey(x => x.PeriodoId);

            entity.Property(x => x.Periodicidad)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Estado)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.Nombre)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(x => new
            {
                x.Periodicidad,
                x.Anio,
                x.NumeroPeriodo
            })
            .IsUnique();
        });


        // =================================================
        // EVALUACIONES
        // =================================================

        modelBuilder.Entity<EvaluacionKpi>(entity =>
        {
            entity.ToTable(
                "EvaluacionesKPIs",
                table =>
                {
                    // Esta tabla tiene TR_EvaluacionesKPIs_BloqueoPeriodoCerrado.
                    table.UseSqlOutputClause(false);

                    table.HasCheckConstraint(
                        "CK_EvaluacionesKPIs_Sujeto",
                        """
                        (
                            ([TipoSujeto] = 'Area'
                            AND [AreaId] IS NOT NULL
                            AND [EmpleadoId] IS NULL)
                            OR
                            ([TipoSujeto] = 'Empleado'
                            AND [EmpleadoId] IS NOT NULL
                            AND [AreaId] IS NULL)
                        )
                        """
                    );
                });

            entity.HasKey(x => x.EvaluacionKpiId);

            entity.Property(x => x.TipoSujeto)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Estado)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(x => x.ResultadoCalculado)
                .HasPrecision(18, 6);

            entity.Property(x => x.PorcentajeCumplimiento)
                .HasPrecision(18, 6);

            entity.Property(x => x.ComentarioResponsable)
                .HasMaxLength(2000);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();


            // =====================================================
            // UNA EVALUACIÓN POR KPI + SUJETO + PERÍODO
            // =====================================================

            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.AreaId
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Area' AND [AreaId] IS NOT NULL"
            );

            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId,
                x.PeriodoId,
                x.EmpleadoId
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Empleado' AND [EmpleadoId] IS NOT NULL"
            );

            entity.HasIndex(x => x.KpiSujetoMedicionId);

            entity.HasIndex(x => x.Estado);


            // =====================================================
            // CONTEXTO DE LA EVALUACIÓN
            // =====================================================

            entity.HasOne(x => x.PerfilComponente)
                .WithMany()
                .HasForeignKey(x => x.PerfilComponenteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.KpiSujetoMedicion)
                .WithMany()
                .HasForeignKey(x => x.KpiSujetoMedicionId)
                .OnDelete(DeleteBehavior.NoAction);


            // =====================================================
            // VERSIÓN EXACTA USADA EN LA EVALUACIÓN
            // =====================================================

            entity.HasOne(x => x.Periodo)
                .WithMany()
                .HasForeignKey(x => x.PeriodoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.KpiMetodo)
                .WithMany()
                .HasForeignKey(x => x.KpiMetodoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.KpiMeta)
                .WithMany()
                .HasForeignKey(x => x.KpiMetaId)
                .OnDelete(DeleteBehavior.NoAction);


            // =====================================================
            // CONSERVAR AQUÍ LAS FK DE USUARIO QUE YA TIENES
            // =====================================================

            entity.HasOne(x => x.ResponsableUsuario)
                .WithMany()
                .HasForeignKey(x => x.ResponsableUsuarioId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.EnviadoPorUsuario)
                .WithMany()
                .HasForeignKey(x => x.EnviadoPorUsuarioId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.AprobadoPorUsuario)
                .WithMany()
                .HasForeignKey(x => x.AprobadoPorUsuarioId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // RESPUESTAS ENCUESTA
        // =================================================

        modelBuilder.Entity<EncuestaRespuesta>(entity =>
        {
            entity.ToTable("EncuestaRespuestas", table => table.UseSqlOutputClause(false));

            entity.HasKey(x => x.EncuestaRespuestaId);

            entity.Property(x => x.ValorRespuesta)
                .HasPrecision(18, 6);

            entity.Property(x => x.PorcentajePregunta)
                .HasPrecision(18, 6);

            entity.Property(x => x.PesoPctAplicado)
                .HasPrecision(9, 4);

            entity.Property(x => x.AportePonderado)
                .HasPrecision(18, 6);

            entity.HasIndex(x => new
            {
                x.EvaluacionKpiId,
                x.EncuestaPreguntaId
            })
            .IsUnique();

            entity.HasOne(x => x.EvaluacionKpi)
                .WithMany()
                .HasForeignKey(x => x.EvaluacionKpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.EncuestaPregunta)
                .WithMany()
                .HasForeignKey(x => x.EncuestaPreguntaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.UsuarioRegistro)
                .WithMany()
                .HasForeignKey(x => x.UsuarioRegistroId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // VALORES DE FÓRMULA
        // =================================================

        modelBuilder.Entity<FormulaValor>(entity =>
        {
            entity.ToTable("FormulaValores", table => table.UseSqlOutputClause(false));

            entity.HasKey(x => x.FormulaValorId);

            entity.Property(x => x.ValorNumero)
                .HasPrecision(18, 6);

            entity.HasIndex(x => new
            {
                x.EvaluacionKpiId,
                x.FormulaVariableId
            })
            .IsUnique();

            entity.HasOne(x => x.EvaluacionKpi)
                .WithMany()
                .HasForeignKey(x => x.EvaluacionKpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.FormulaVariable)
                .WithMany()
                .HasForeignKey(x => x.FormulaVariableId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.UsuarioRegistro)
                .WithMany()
                .HasForeignKey(x => x.UsuarioRegistroId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // REVISIONES
        // =================================================

        modelBuilder.Entity<Revision>(entity =>
        {
            entity.ToTable("Revisiones", table => table.UseSqlOutputClause(false));

            entity.HasKey(x => x.RevisionId);

            entity.Property(x => x.Accion)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.EstadoAnterior)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(x => x.EstadoNuevo)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(x => x.Comentario)
                .HasMaxLength(2000);

            entity.HasIndex(x => new
            {
                x.EvaluacionKpiId,
                x.CicloRevision
            });

            entity.HasOne(x => x.EvaluacionKpi)
                .WithMany()
                .HasForeignKey(x => x.EvaluacionKpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.RevisorUsuario)
                .WithMany()
                .HasForeignKey(x => x.RevisorUsuarioId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // EVIDENCIAS
        // =================================================

        modelBuilder.Entity<Evidencia>(entity =>
        {
            entity.ToTable("Evidencias", table => table.UseSqlOutputClause(false));

            entity.HasKey(x => x.EvidenciaId);

            entity.Property(x => x.NombreArchivo)
                .HasMaxLength(255)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.MimeType)
                .HasMaxLength(150);

            entity.Property(x => x.SharePointSiteId)
                .HasMaxLength(500);

            entity.Property(x => x.SharePointDriveId)
                .HasMaxLength(500);

            entity.Property(x => x.SharePointItemId)
                .HasMaxLength(500);

            entity.Property(x => x.SharePointWebUrl)
                .HasMaxLength(2000);

            entity.Property(x => x.HashSha256)
                .HasMaxLength(64);

            entity.HasIndex(x => x.EvaluacionKpiId);

            entity.HasOne(x => x.EvaluacionKpi)
                .WithMany()
                .HasForeignKey(x => x.EvaluacionKpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.UsuarioCarga)
                .WithMany()
                .HasForeignKey(x => x.UsuarioCargaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.UsuarioInactivacion)
                .WithMany()
                .HasForeignKey(x => x.UsuarioInactivacionId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // AUDITORÍA
        // =================================================

        modelBuilder.Entity<AuditoriaEvento>(entity =>
        {
            entity.ToTable("AuditoriaEventos");

            entity.HasKey(x => x.AuditoriaEventoId);

            entity.Property(x => x.Modulo)
                .HasMaxLength(50);

            entity.Property(x => x.Accion)
                .HasMaxLength(100);

            entity.Property(x => x.Entidad)
                .HasMaxLength(100);

            entity.Property(x => x.EntidadId)
                .HasMaxLength(100);

            entity.Property(x => x.DatosAnteriores)
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.DatosNuevos)
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.Detalle)
                .HasColumnType("nvarchar(max)");

            entity.Property(x => x.Origen)
                .HasMaxLength(50);

            entity.HasIndex(x => x.FechaEvento);

            entity.HasIndex(x => x.UsuarioId);

            entity.HasIndex(x => new
            {
                x.Entidad,
                x.EntidadId
            });

            entity.HasOne(x => x.Usuario)
                .WithMany()
                .HasForeignKey(x => x.UsuarioId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // NIVELES ORGANIZACIONALES
        // =================================================

        modelBuilder.Entity<NivelOrganizacional>(entity =>
        {
            entity.ToTable("NivelesOrganizacionales");

            entity.HasKey(x =>
                x.NivelOrganizacionalId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });

        // =================================================
        // HISTORIAL DE NIVEL DEL EMPLEADO
        // =================================================

        modelBuilder.Entity<EmpleadoNivel>(entity =>
        {
            entity.ToTable(
                "EmpleadosNiveles",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_EmpleadosNiveles_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );
                });

            entity.HasKey(x => x.EmpleadoNivelId);

            entity.HasIndex(x => new
            {
                x.EmpleadoId,
                x.VigenciaDesde
            })
            .IsUnique();

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.NivelOrganizacional)
                .WithMany()
                .HasForeignKey(x => x.NivelOrganizacionalId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // OBJETIVOS ORGANIZACIONALES
        // =================================================

        modelBuilder.Entity<ObjetivoOrganizacional>(entity =>
        {
            entity.ToTable(
                "ObjetivosOrganizacionales",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_ObjetivosOrganizacionales_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );
                });

            entity.HasKey(x => x.ObjetivoOrganizacionalId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1500);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });


        // =================================================
        // COMPONENTES DE EVALUACIÓN
        // =================================================

        modelBuilder.Entity<ComponenteEvaluacion>(entity =>
        {
            entity.ToTable("ComponentesEvaluacion");

            entity.HasKey(x =>
                x.ComponenteEvaluacionId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });

        modelBuilder.Entity<EsquemaEvaluacion>(entity =>
        {
            entity.ToTable(
                "EsquemasEvaluacion",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_EsquemasEvaluacion_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );
                });

            entity.HasKey(x =>
                x.EsquemaEvaluacionId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => x.Codigo)
                .IsUnique();
        });

        modelBuilder.Entity<PerfilEvaluacion>(entity =>
        {
            entity.ToTable(
                "PerfilesEvaluacion",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_PerfilesEvaluacion_TipoNivel",
                        """
                        (
                            ([TipoSujeto] = 'Area'
                            AND [NivelOrganizacionalId] IS NULL)
                            OR
                            ([TipoSujeto] = 'Empleado'
                            AND [NivelOrganizacionalId] IS NOT NULL)
                        )
                        """
                    );
                });

            entity.HasKey(x =>
                x.PerfilEvaluacionId);

            entity.Property(x => x.Codigo)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Nombre)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Descripcion)
                .HasMaxLength(1000);

            entity.Property(x => x.TipoSujeto)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.EsquemaEvaluacionId,
                x.Codigo
            })
            .IsUnique();

            entity.HasOne(x => x.EsquemaEvaluacion)
                .WithMany()
                .HasForeignKey(x =>
                    x.EsquemaEvaluacionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.NivelOrganizacional)
                .WithMany()
                .HasForeignKey(x =>
                    x.NivelOrganizacionalId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PerfilComponente>(entity =>
        {
            entity.ToTable(
                "PerfilesComponentes",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_PerfilesComponentes_Peso",
                        "[PesoPct] > 0 AND [PesoPct] <= 100"
                    );
                });

            entity.HasKey(x =>
                x.PerfilComponenteId);

            entity.Property(x => x.PesoPct)
                .HasPrecision(9, 4);

            entity.Property(x => x.ModoPonderacionKpi)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.HasIndex(x => new
            {
                x.PerfilEvaluacionId,
                x.ComponenteEvaluacionId
            })
            .IsUnique();

            entity.HasOne(x => x.PerfilEvaluacion)
                .WithMany()
                .HasForeignKey(x =>
                    x.PerfilEvaluacionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.ComponenteEvaluacion)
                .WithMany()
                .HasForeignKey(x =>
                    x.ComponenteEvaluacionId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PerfilComponenteKpi>(entity =>
        {
            entity.ToTable(
                "PerfilesComponentesKPIs",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_PerfilesComponentesKPIs_Peso",
                        """
                        [PesoPct] IS NULL
                        OR ([PesoPct] > 0 AND [PesoPct] <= 100)
                        """
                    );
                });

            entity.HasKey(x =>
                x.PerfilComponenteKpiId);

            entity.Property(x => x.PesoPct)
                .HasPrecision(9, 4);

            entity.HasIndex(x => new
            {
                x.PerfilComponenteId,
                x.KpiId
            })
            .IsUnique();

            entity.HasOne(x => x.PerfilComponente)
                .WithMany()
                .HasForeignKey(x =>
                    x.PerfilComponenteId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x =>
                    x.ObjetivoOrganizacional)
                .WithMany()
                .HasForeignKey(x =>
                    x.ObjetivoOrganizacionalId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // =================================================
        // KPI - OBJETIVOS ORGANIZACIONALES
        // =================================================

        modelBuilder.Entity<KpiObjetivoOrganizacional>(entity =>
        {
            entity.ToTable(
                "KPIsObjetivosOrganizacionales",
                table =>
                {
                    table.HasCheckConstraint(
                        "CK_KPIsObjetivosOrganizacionales_Vigencia",
                        """
                        [VigenciaHasta] IS NULL
                        OR [VigenciaHasta] >= [VigenciaDesde]
                        """
                    );
                });

            entity.HasKey(x =>
                x.KpiObjetivoOrganizacionalId);

            entity.HasIndex(x => new
            {
                x.KpiId,
                x.ObjetivoOrganizacionalId,
                x.VigenciaDesde
            })
            .IsUnique();

            entity.HasOne(x => x.Kpi)
                .WithMany()
                .HasForeignKey(x => x.KpiId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.ObjetivoOrganizacional)
                .WithMany()
                .HasForeignKey(x => x.ObjetivoOrganizacionalId)
                .OnDelete(DeleteBehavior.NoAction);
        });


        // =================================================
        // EVALUACIONES CONSOLIDADAS
        // =================================================

        modelBuilder.Entity<EvaluacionConsolidada>(entity =>
        {
            entity.ToTable(
                "EvaluacionesConsolidadas",
                table =>
                {
                    // Esta tabla tiene TR_EvaluacionesConsolidadas_BloqueoPeriodoCerrado.
                    // EF debe evitar OUTPUT sin INTO al insertar/actualizar/eliminar.
                    table.UseSqlOutputClause(false);

                    table.HasCheckConstraint(
                        "CK_EvaluacionesConsolidadas_Sujeto",
                        """
                        (
                            ([TipoSujeto] = 'Area'
                             AND [AreaId] IS NOT NULL
                             AND [EmpleadoId] IS NULL
                             AND [NivelOrganizacionalId] IS NULL)
                            OR
                            ([TipoSujeto] = 'Empleado'
                             AND [EmpleadoId] IS NOT NULL
                             AND [NivelOrganizacionalId] IS NOT NULL)
                        )
                        """
                    );
                });

            entity.HasKey(x =>
                x.EvaluacionConsolidadaId);

            entity.Property(x => x.TipoSujeto)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.NotaFinal)
                .HasPrecision(9, 4);

            entity.Property(x => x.Estado)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(x => x.RowVersion)
                .IsRowVersion();

            entity.HasIndex(x => new
            {
                x.PerfilEvaluacionId,
                x.PeriodoId,
                x.AreaId
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Area' AND [AreaId] IS NOT NULL"
            );

            entity.HasIndex(x => new
            {
                x.PerfilEvaluacionId,
                x.PeriodoId,
                x.EmpleadoId
            })
            .IsUnique()
            .HasFilter(
                "[TipoSujeto] = 'Empleado' AND [EmpleadoId] IS NOT NULL"
            );

            entity.HasOne(x => x.PerfilEvaluacion)
                .WithMany()
                .HasForeignKey(x =>
                    x.PerfilEvaluacionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Periodo)
                .WithMany()
                .HasForeignKey(x => x.PeriodoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Direccion)
                .WithMany()
                .HasForeignKey(x => x.DireccionId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Area)
                .WithMany()
                .HasForeignKey(x => x.AreaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.Empleado)
                .WithMany()
                .HasForeignKey(x => x.EmpleadoId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.NivelOrganizacional)
                .WithMany()
                .HasForeignKey(x =>
                    x.NivelOrganizacionalId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<EvaluacionConsolidadaComponente>(entity =>
        {
            entity.ToTable(
                "EvaluacionesConsolidadasComponentes",
                table => table.UseSqlOutputClause(false));

            entity.HasKey(x =>
                x.EvaluacionConsolidadaComponenteId);

            entity.Property(x => x.ResultadoComponente)
                .HasPrecision(9, 4);

            entity.Property(x => x.PesoPctAplicado)
                .HasPrecision(9, 4);

            entity.Property(x => x.AporteNotaFinal)
                .HasPrecision(9, 4);

            entity.HasIndex(x => new
            {
                x.EvaluacionConsolidadaId,
                x.PerfilComponenteId
            })
            .IsUnique();

            entity.HasOne(x => x.EvaluacionConsolidada)
                .WithMany()
                .HasForeignKey(x =>
                    x.EvaluacionConsolidadaId)
                .OnDelete(DeleteBehavior.NoAction);

            entity.HasOne(x => x.PerfilComponente)
                .WithMany()
                .HasForeignKey(x =>
                    x.PerfilComponenteId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}