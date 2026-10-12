using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "kpi");

            migrationBuilder.CreateTable(
                name: "Gerencias",
                schema: "kpi",
                columns: table => new
                {
                    GerenciaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gerencias", x => x.GerenciaId);
                });

            migrationBuilder.CreateTable(
                name: "Periodos",
                schema: "kpi",
                columns: table => new
                {
                    PeriodoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Periodicidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Anio = table.Column<int>(type: "int", nullable: false),
                    NumeroPeriodo = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FechaInicio = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaFin = table.Column<DateOnly>(type: "date", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCierre = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Periodos", x => x.PeriodoId);
                    table.CheckConstraint("CK_Periodos_Fechas", "[FechaFin] >= [FechaInicio]");
                });

            migrationBuilder.CreateTable(
                name: "Permisos",
                schema: "kpi",
                columns: table => new
                {
                    PermisoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Modulo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permisos", x => x.PermisoId);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                schema: "kpi",
                columns: table => new
                {
                    RolId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EsSistema = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.RolId);
                });

            migrationBuilder.CreateTable(
                name: "Areas",
                schema: "kpi",
                columns: table => new
                {
                    AreaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GerenciaId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Areas", x => x.AreaId);
                    table.ForeignKey(
                        name: "FK_Areas_Gerencias_GerenciaId",
                        column: x => x.GerenciaId,
                        principalSchema: "kpi",
                        principalTable: "Gerencias",
                        principalColumn: "GerenciaId");
                });

            migrationBuilder.CreateTable(
                name: "RolesPermisos",
                schema: "kpi",
                columns: table => new
                {
                    RolPermisoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RolId = table.Column<int>(type: "int", nullable: false),
                    PermisoId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolesPermisos", x => x.RolPermisoId);
                    table.ForeignKey(
                        name: "FK_RolesPermisos_Permisos_PermisoId",
                        column: x => x.PermisoId,
                        principalSchema: "kpi",
                        principalTable: "Permisos",
                        principalColumn: "PermisoId");
                    table.ForeignKey(
                        name: "FK_RolesPermisos_Roles_RolId",
                        column: x => x.RolId,
                        principalSchema: "kpi",
                        principalTable: "Roles",
                        principalColumn: "RolId");
                });

            migrationBuilder.CreateTable(
                name: "KPIs",
                schema: "kpi",
                columns: table => new
                {
                    KpiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AreaId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Periodicidad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InstruccionesCaptura = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PermiteEvidencia = table.Column<bool>(type: "bit", nullable: false),
                    RequiereEvidencia = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIs", x => x.KpiId);
                    table.CheckConstraint("CK_KPIs_Evidencia", "[RequiereEvidencia] = 0\r\nOR [PermiteEvidencia] = 1");
                    table.ForeignKey(
                        name: "FK_KPIs_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                });

            migrationBuilder.CreateTable(
                name: "Usuarios",
                schema: "kpi",
                columns: table => new
                {
                    UsuarioId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntraObjectId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RolId = table.Column<int>(type: "int", nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaUltimoAcceso = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuarios", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_Usuarios_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                    table.ForeignKey(
                        name: "FK_Usuarios_Roles_RolId",
                        column: x => x.RolId,
                        principalSchema: "kpi",
                        principalTable: "Roles",
                        principalColumn: "RolId");
                });

            migrationBuilder.CreateTable(
                name: "KPIsMetas",
                schema: "kpi",
                columns: table => new
                {
                    KpiMetaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    TipoComparacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ValorObjetivo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    ValorMinimo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    ValorMaximo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsMetas", x => x.KpiMetaId);
                    table.CheckConstraint("CK_KPIsMetas_Vigencia", "[VigenciaHasta] IS NULL\r\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_KPIsMetas_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                });

            migrationBuilder.CreateTable(
                name: "KPIsMetodos",
                schema: "kpi",
                columns: table => new
                {
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TipoMetodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FormulaExpresion = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EscalaMinima = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    EscalaMaxima = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    UnidadResultado = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Decimales = table.Column<int>(type: "int", nullable: false),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsMetodos", x => x.KpiMetodoId);
                    table.CheckConstraint("CK_KPIsMetodos_Decimales", "[Decimales] BETWEEN 0 AND 6");
                    table.CheckConstraint("CK_KPIsMetodos_Vigencia", "[VigenciaHasta] IS NULL\r\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_KPIsMetodos_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                });

            migrationBuilder.CreateTable(
                name: "AuditoriaEventos",
                schema: "kpi",
                columns: table => new
                {
                    AuditoriaEventoId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TraceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    Modulo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Entidad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    EntidadId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DatosAnteriores = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DatosNuevos = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Detalle = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Origen = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaEvento = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditoriaEventos", x => x.AuditoriaEventoId);
                    table.ForeignKey(
                        name: "FK_AuditoriaEventos_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "KPIsAsignaciones",
                schema: "kpi",
                columns: table => new
                {
                    KpiAsignacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    TipoAsignacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EsPrincipal = table.Column<bool>(type: "bit", nullable: false),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsAsignaciones", x => x.KpiAsignacionId);
                    table.CheckConstraint("CK_KPIsAsignaciones_Vigencia", "[VigenciaHasta] IS NULL\r\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_KPIsAsignaciones_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                    table.ForeignKey(
                        name: "FK_KPIsAsignaciones_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "UsuariosAlcances",
                schema: "kpi",
                columns: table => new
                {
                    UsuarioAlcanceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Nivel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GerenciaId = table.Column<int>(type: "int", nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuariosAlcances", x => x.UsuarioAlcanceId);
                    table.CheckConstraint("CK_UsuariosAlcances_Nivel", "(\r\n    ([Nivel] = 'Gerencia'\r\n     AND [AreaId] IS NULL)\r\n    OR\r\n    ([Nivel] = 'Area'\r\n     AND [AreaId] IS NOT NULL)\r\n)");
                    table.ForeignKey(
                        name: "FK_UsuariosAlcances_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                    table.ForeignKey(
                        name: "FK_UsuariosAlcances_Gerencias_GerenciaId",
                        column: x => x.GerenciaId,
                        principalSchema: "kpi",
                        principalTable: "Gerencias",
                        principalColumn: "GerenciaId");
                    table.ForeignKey(
                        name: "FK_UsuariosAlcances_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "EncuestaPreguntas",
                schema: "kpi",
                columns: table => new
                {
                    EncuestaPreguntaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Pregunta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PesoPct = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EncuestaPreguntas", x => x.EncuestaPreguntaId);
                    table.CheckConstraint("CK_EncuestaPreguntas_Peso", "[PesoPct] IS NULL\r\nOR ([PesoPct] >= 0 AND [PesoPct] <= 100)");
                    table.ForeignKey(
                        name: "FK_EncuestaPreguntas_KPIsMetodos_KpiMetodoId",
                        column: x => x.KpiMetodoId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetodos",
                        principalColumn: "KpiMetodoId");
                });

            migrationBuilder.CreateTable(
                name: "EvaluacionesKPIs",
                schema: "kpi",
                columns: table => new
                {
                    EvaluacionKpiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    PeriodoId = table.Column<int>(type: "int", nullable: false),
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false),
                    KpiMetaId = table.Column<int>(type: "int", nullable: true),
                    ResponsableUsuarioId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ResultadoCalculado = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    PorcentajeCumplimiento = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    CumpleMeta = table.Column<bool>(type: "bit", nullable: true),
                    ComentarioResponsable = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    NumeroCicloRevision = table.Column<int>(type: "int", nullable: false),
                    VersionRegistro = table.Column<int>(type: "int", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EnviadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaEnvio = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AprobadoPorUsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaAprobacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionesKPIs", x => x.EvaluacionKpiId);
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_KPIsMetas_KpiMetaId",
                        column: x => x.KpiMetaId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetas",
                        principalColumn: "KpiMetaId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_KPIsMetodos_KpiMetodoId",
                        column: x => x.KpiMetodoId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetodos",
                        principalColumn: "KpiMetodoId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_Periodos_PeriodoId",
                        column: x => x.PeriodoId,
                        principalSchema: "kpi",
                        principalTable: "Periodos",
                        principalColumn: "PeriodoId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_Usuarios_AprobadoPorUsuarioId",
                        column: x => x.AprobadoPorUsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_Usuarios_EnviadoPorUsuarioId",
                        column: x => x.EnviadoPorUsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesKPIs_Usuarios_ResponsableUsuarioId",
                        column: x => x.ResponsableUsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "FormulaVariables",
                schema: "kpi",
                columns: table => new
                {
                    FormulaVariableId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TipoDato = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ValorMinimo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    ValorMaximo = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    Decimales = table.Column<int>(type: "int", nullable: true),
                    Requerido = table.Column<bool>(type: "bit", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulaVariables", x => x.FormulaVariableId);
                    table.ForeignKey(
                        name: "FK_FormulaVariables_KPIsMetodos_KpiMetodoId",
                        column: x => x.KpiMetodoId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetodos",
                        principalColumn: "KpiMetodoId");
                });

            migrationBuilder.CreateTable(
                name: "EncuestaRespuestas",
                schema: "kpi",
                columns: table => new
                {
                    EncuestaRespuestaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluacionKpiId = table.Column<int>(type: "int", nullable: false),
                    EncuestaPreguntaId = table.Column<int>(type: "int", nullable: false),
                    ValorRespuesta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PorcentajePregunta = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    PesoPctAplicado = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    AportePonderado = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioRegistroId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EncuestaRespuestas", x => x.EncuestaRespuestaId);
                    table.ForeignKey(
                        name: "FK_EncuestaRespuestas_EncuestaPreguntas_EncuestaPreguntaId",
                        column: x => x.EncuestaPreguntaId,
                        principalSchema: "kpi",
                        principalTable: "EncuestaPreguntas",
                        principalColumn: "EncuestaPreguntaId");
                    table.ForeignKey(
                        name: "FK_EncuestaRespuestas_EvaluacionesKPIs_EvaluacionKpiId",
                        column: x => x.EvaluacionKpiId,
                        principalSchema: "kpi",
                        principalTable: "EvaluacionesKPIs",
                        principalColumn: "EvaluacionKpiId");
                    table.ForeignKey(
                        name: "FK_EncuestaRespuestas_Usuarios_UsuarioRegistroId",
                        column: x => x.UsuarioRegistroId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "Evidencias",
                schema: "kpi",
                columns: table => new
                {
                    EvidenciaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluacionKpiId = table.Column<int>(type: "int", nullable: false),
                    NombreArchivo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MimeType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: true),
                    SharePointSiteId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SharePointDriveId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SharePointItemId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SharePointWebUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCarga = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCargaId = table.Column<int>(type: "int", nullable: false),
                    FechaInactivacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioInactivacionId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evidencias", x => x.EvidenciaId);
                    table.ForeignKey(
                        name: "FK_Evidencias_EvaluacionesKPIs_EvaluacionKpiId",
                        column: x => x.EvaluacionKpiId,
                        principalSchema: "kpi",
                        principalTable: "EvaluacionesKPIs",
                        principalColumn: "EvaluacionKpiId");
                    table.ForeignKey(
                        name: "FK_Evidencias_Usuarios_UsuarioCargaId",
                        column: x => x.UsuarioCargaId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                    table.ForeignKey(
                        name: "FK_Evidencias_Usuarios_UsuarioInactivacionId",
                        column: x => x.UsuarioInactivacionId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "Revisiones",
                schema: "kpi",
                columns: table => new
                {
                    RevisionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluacionKpiId = table.Column<int>(type: "int", nullable: false),
                    CicloRevision = table.Column<int>(type: "int", nullable: false),
                    RevisorUsuarioId = table.Column<int>(type: "int", nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Comentario = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    FechaRevision = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Revisiones", x => x.RevisionId);
                    table.ForeignKey(
                        name: "FK_Revisiones_EvaluacionesKPIs_EvaluacionKpiId",
                        column: x => x.EvaluacionKpiId,
                        principalSchema: "kpi",
                        principalTable: "EvaluacionesKPIs",
                        principalColumn: "EvaluacionKpiId");
                    table.ForeignKey(
                        name: "FK_Revisiones_Usuarios_RevisorUsuarioId",
                        column: x => x.RevisorUsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "FormulaValores",
                schema: "kpi",
                columns: table => new
                {
                    FormulaValorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluacionKpiId = table.Column<int>(type: "int", nullable: false),
                    FormulaVariableId = table.Column<int>(type: "int", nullable: false),
                    ValorNumero = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    FechaRegistro = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioRegistroId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormulaValores", x => x.FormulaValorId);
                    table.ForeignKey(
                        name: "FK_FormulaValores_EvaluacionesKPIs_EvaluacionKpiId",
                        column: x => x.EvaluacionKpiId,
                        principalSchema: "kpi",
                        principalTable: "EvaluacionesKPIs",
                        principalColumn: "EvaluacionKpiId");
                    table.ForeignKey(
                        name: "FK_FormulaValores_FormulaVariables_FormulaVariableId",
                        column: x => x.FormulaVariableId,
                        principalSchema: "kpi",
                        principalTable: "FormulaVariables",
                        principalColumn: "FormulaVariableId");
                    table.ForeignKey(
                        name: "FK_FormulaValores_Usuarios_UsuarioRegistroId",
                        column: x => x.UsuarioRegistroId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Areas_GerenciaId_Codigo",
                schema: "kpi",
                table: "Areas",
                columns: new[] { "GerenciaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaEventos_Entidad_EntidadId",
                schema: "kpi",
                table: "AuditoriaEventos",
                columns: new[] { "Entidad", "EntidadId" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaEventos_FechaEvento",
                schema: "kpi",
                table: "AuditoriaEventos",
                column: "FechaEvento");

            migrationBuilder.CreateIndex(
                name: "IX_AuditoriaEventos_UsuarioId",
                schema: "kpi",
                table: "AuditoriaEventos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EncuestaPreguntas_KpiMetodoId_Orden",
                schema: "kpi",
                table: "EncuestaPreguntas",
                columns: new[] { "KpiMetodoId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EncuestaRespuestas_EncuestaPreguntaId",
                schema: "kpi",
                table: "EncuestaRespuestas",
                column: "EncuestaPreguntaId");

            migrationBuilder.CreateIndex(
                name: "IX_EncuestaRespuestas_EvaluacionKpiId_EncuestaPreguntaId",
                schema: "kpi",
                table: "EncuestaRespuestas",
                columns: new[] { "EvaluacionKpiId", "EncuestaPreguntaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EncuestaRespuestas_UsuarioRegistroId",
                schema: "kpi",
                table: "EncuestaRespuestas",
                column: "UsuarioRegistroId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_AprobadoPorUsuarioId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "AprobadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_EnviadoPorUsuarioId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "EnviadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_Estado",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiId_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                columns: new[] { "KpiId", "PeriodoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiMetaId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiMetaId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiMetodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiMetodoId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "PeriodoId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_ResponsableUsuarioId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "ResponsableUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Evidencias_EvaluacionKpiId",
                schema: "kpi",
                table: "Evidencias",
                column: "EvaluacionKpiId");

            migrationBuilder.CreateIndex(
                name: "IX_Evidencias_UsuarioCargaId",
                schema: "kpi",
                table: "Evidencias",
                column: "UsuarioCargaId");

            migrationBuilder.CreateIndex(
                name: "IX_Evidencias_UsuarioInactivacionId",
                schema: "kpi",
                table: "Evidencias",
                column: "UsuarioInactivacionId");

            migrationBuilder.CreateIndex(
                name: "IX_FormulaValores_EvaluacionKpiId_FormulaVariableId",
                schema: "kpi",
                table: "FormulaValores",
                columns: new[] { "EvaluacionKpiId", "FormulaVariableId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulaValores_FormulaVariableId",
                schema: "kpi",
                table: "FormulaValores",
                column: "FormulaVariableId");

            migrationBuilder.CreateIndex(
                name: "IX_FormulaValores_UsuarioRegistroId",
                schema: "kpi",
                table: "FormulaValores",
                column: "UsuarioRegistroId");

            migrationBuilder.CreateIndex(
                name: "IX_FormulaVariables_KpiMetodoId_Codigo",
                schema: "kpi",
                table: "FormulaVariables",
                columns: new[] { "KpiMetodoId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FormulaVariables_KpiMetodoId_Orden",
                schema: "kpi",
                table: "FormulaVariables",
                columns: new[] { "KpiMetodoId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gerencias_Codigo",
                schema: "kpi",
                table: "Gerencias",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_AreaId_Codigo",
                schema: "kpi",
                table: "KPIs",
                columns: new[] { "AreaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsAsignaciones_KpiId_UsuarioId_TipoAsignacion_VigenciaDesde",
                schema: "kpi",
                table: "KPIsAsignaciones",
                columns: new[] { "KpiId", "UsuarioId", "TipoAsignacion", "VigenciaDesde" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsAsignaciones_UsuarioId",
                schema: "kpi",
                table: "KPIsAsignaciones",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_KpiId_Version",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "KpiId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetodos_KpiId_Version",
                schema: "kpi",
                table: "KPIsMetodos",
                columns: new[] { "KpiId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Periodos_Periodicidad_Anio_NumeroPeriodo",
                schema: "kpi",
                table: "Periodos",
                columns: new[] { "Periodicidad", "Anio", "NumeroPeriodo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Permisos_Codigo",
                schema: "kpi",
                table: "Permisos",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Revisiones_EvaluacionKpiId_CicloRevision",
                schema: "kpi",
                table: "Revisiones",
                columns: new[] { "EvaluacionKpiId", "CicloRevision" });

            migrationBuilder.CreateIndex(
                name: "IX_Revisiones_RevisorUsuarioId",
                schema: "kpi",
                table: "Revisiones",
                column: "RevisorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Roles_Codigo",
                schema: "kpi",
                table: "Roles",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolesPermisos_PermisoId",
                schema: "kpi",
                table: "RolesPermisos",
                column: "PermisoId");

            migrationBuilder.CreateIndex(
                name: "IX_RolesPermisos_RolId_PermisoId",
                schema: "kpi",
                table: "RolesPermisos",
                columns: new[] { "RolId", "PermisoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_AreaId",
                schema: "kpi",
                table: "Usuarios",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_Correo",
                schema: "kpi",
                table: "Usuarios",
                column: "Correo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EntraObjectId",
                schema: "kpi",
                table: "Usuarios",
                column: "EntraObjectId",
                unique: true,
                filter: "[EntraObjectId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_RolId",
                schema: "kpi",
                table: "Usuarios",
                column: "RolId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosAlcances_AreaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosAlcances_GerenciaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                column: "GerenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosAlcances_UsuarioId_Nivel_GerenciaId_AreaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                columns: new[] { "UsuarioId", "Nivel", "GerenciaId", "AreaId" },
                unique: true,
                filter: "[AreaId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditoriaEventos",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "EncuestaRespuestas",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Evidencias",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "FormulaValores",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "KPIsAsignaciones",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Revisiones",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "RolesPermisos",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "UsuariosAlcances",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "EncuestaPreguntas",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "FormulaVariables",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "EvaluacionesKPIs",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Permisos",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "KPIsMetas",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "KPIsMetodos",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Periodos",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Usuarios",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "KPIs",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Roles",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Areas",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Gerencias",
                schema: "kpi");
        }
    }
}
