using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEvaluationFramework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "Usuarios",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ComponentesEvaluacion",
                schema: "kpi",
                columns: table => new
                {
                    ComponenteEvaluacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ComponentesEvaluacion", x => x.ComponenteEvaluacionId);
                });

            migrationBuilder.CreateTable(
                name: "EsquemasEvaluacion",
                schema: "kpi",
                columns: table => new
                {
                    EsquemaEvaluacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("PK_EsquemasEvaluacion", x => x.EsquemaEvaluacionId);
                    table.CheckConstraint("CK_EsquemasEvaluacion_Vigencia", "[VigenciaHasta] IS NULL\r\nOR [VigenciaHasta] >= [VigenciaDesde]");
                });

            migrationBuilder.CreateTable(
                name: "NivelesOrganizacionales",
                schema: "kpi",
                columns: table => new
                {
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NivelesOrganizacionales", x => x.NivelOrganizacionalId);
                });

            migrationBuilder.CreateTable(
                name: "ObjetivosOrganizacionales",
                schema: "kpi",
                columns: table => new
                {
                    ObjetivoOrganizacionalId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjetivosOrganizacionales", x => x.ObjetivoOrganizacionalId);
                });

            migrationBuilder.CreateTable(
                name: "PerfilesEvaluacion",
                schema: "kpi",
                columns: table => new
                {
                    PerfilEvaluacionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EsquemaEvaluacionId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TipoSujeto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilesEvaluacion", x => x.PerfilEvaluacionId);
                    table.CheckConstraint("CK_PerfilesEvaluacion_TipoNivel", "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [NivelOrganizacionalId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [NivelOrganizacionalId] IS NOT NULL)\r\n)");
                    table.ForeignKey(
                        name: "FK_PerfilesEvaluacion_EsquemasEvaluacion_EsquemaEvaluacionId",
                        column: x => x.EsquemaEvaluacionId,
                        principalSchema: "kpi",
                        principalTable: "EsquemasEvaluacion",
                        principalColumn: "EsquemaEvaluacionId");
                    table.ForeignKey(
                        name: "FK_PerfilesEvaluacion_NivelesOrganizacionales_NivelOrganizacionalId",
                        column: x => x.NivelOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "NivelesOrganizacionales",
                        principalColumn: "NivelOrganizacionalId");
                });

            migrationBuilder.CreateTable(
                name: "UsuariosNiveles",
                schema: "kpi",
                columns: table => new
                {
                    UsuarioNivelId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: false),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuariosNiveles", x => x.UsuarioNivelId);
                    table.ForeignKey(
                        name: "FK_UsuariosNiveles_NivelesOrganizacionales_NivelOrganizacionalId",
                        column: x => x.NivelOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "NivelesOrganizacionales",
                        principalColumn: "NivelOrganizacionalId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UsuariosNiveles_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EvaluacionesConsolidadas",
                schema: "kpi",
                columns: table => new
                {
                    EvaluacionConsolidadaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerfilEvaluacionId = table.Column<int>(type: "int", nullable: false),
                    PeriodoId = table.Column<int>(type: "int", nullable: false),
                    TipoSujeto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GerenciaId = table.Column<int>(type: "int", nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: true),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: true),
                    NotaFinal = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    Estado = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FechaCalculo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCierre = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionesConsolidadas", x => x.EvaluacionConsolidadaId);
                    table.CheckConstraint("CK_EvaluacionesConsolidadas_Sujeto", "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [AreaId] IS NOT NULL\r\n    AND [UsuarioId] IS NULL\r\n    AND [NivelOrganizacionalId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [UsuarioId] IS NOT NULL\r\n    AND [NivelOrganizacionalId] IS NOT NULL)\r\n)");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_Gerencias_GerenciaId",
                        column: x => x.GerenciaId,
                        principalSchema: "kpi",
                        principalTable: "Gerencias",
                        principalColumn: "GerenciaId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_NivelesOrganizacionales_NivelOrganizacionalId",
                        column: x => x.NivelOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "NivelesOrganizacionales",
                        principalColumn: "NivelOrganizacionalId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_PerfilesEvaluacion_PerfilEvaluacionId",
                        column: x => x.PerfilEvaluacionId,
                        principalSchema: "kpi",
                        principalTable: "PerfilesEvaluacion",
                        principalColumn: "PerfilEvaluacionId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_Periodos_PeriodoId",
                        column: x => x.PeriodoId,
                        principalSchema: "kpi",
                        principalTable: "Periodos",
                        principalColumn: "PeriodoId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadas_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateTable(
                name: "PerfilesComponentes",
                schema: "kpi",
                columns: table => new
                {
                    PerfilComponenteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerfilEvaluacionId = table.Column<int>(type: "int", nullable: false),
                    ComponenteEvaluacionId = table.Column<int>(type: "int", nullable: false),
                    PesoPct = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    ModoPonderacionKpi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilesComponentes", x => x.PerfilComponenteId);
                    table.CheckConstraint("CK_PerfilesComponentes_Peso", "[PesoPct] > 0 AND [PesoPct] <= 100");
                    table.ForeignKey(
                        name: "FK_PerfilesComponentes_ComponentesEvaluacion_ComponenteEvaluacionId",
                        column: x => x.ComponenteEvaluacionId,
                        principalSchema: "kpi",
                        principalTable: "ComponentesEvaluacion",
                        principalColumn: "ComponenteEvaluacionId");
                    table.ForeignKey(
                        name: "FK_PerfilesComponentes_PerfilesEvaluacion_PerfilEvaluacionId",
                        column: x => x.PerfilEvaluacionId,
                        principalSchema: "kpi",
                        principalTable: "PerfilesEvaluacion",
                        principalColumn: "PerfilEvaluacionId");
                });

            migrationBuilder.CreateTable(
                name: "EvaluacionesConsolidadasComponentes",
                schema: "kpi",
                columns: table => new
                {
                    EvaluacionConsolidadaComponenteId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EvaluacionConsolidadaId = table.Column<int>(type: "int", nullable: false),
                    PerfilComponenteId = table.Column<int>(type: "int", nullable: false),
                    ResultadoComponente = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    PesoPctAplicado = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    AporteNotaFinal = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    FechaCalculo = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionesConsolidadasComponentes", x => x.EvaluacionConsolidadaComponenteId);
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadasComponentes_EvaluacionesConsolidadas_EvaluacionConsolidadaId",
                        column: x => x.EvaluacionConsolidadaId,
                        principalSchema: "kpi",
                        principalTable: "EvaluacionesConsolidadas",
                        principalColumn: "EvaluacionConsolidadaId");
                    table.ForeignKey(
                        name: "FK_EvaluacionesConsolidadasComponentes_PerfilesComponentes_PerfilComponenteId",
                        column: x => x.PerfilComponenteId,
                        principalSchema: "kpi",
                        principalTable: "PerfilesComponentes",
                        principalColumn: "PerfilComponenteId");
                });

            migrationBuilder.CreateTable(
                name: "PerfilesComponentesKPIs",
                schema: "kpi",
                columns: table => new
                {
                    PerfilComponenteKpiId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PerfilComponenteId = table.Column<int>(type: "int", nullable: false),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    ObjetivoOrganizacionalId = table.Column<int>(type: "int", nullable: true),
                    PesoPct = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PerfilesComponentesKPIs", x => x.PerfilComponenteKpiId);
                    table.CheckConstraint("CK_PerfilesComponentesKPIs_Peso", "[PesoPct] IS NULL\r\nOR ([PesoPct] > 0 AND [PesoPct] <= 100)");
                    table.ForeignKey(
                        name: "FK_PerfilesComponentesKPIs_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                    table.ForeignKey(
                        name: "FK_PerfilesComponentesKPIs_ObjetivosOrganizacionales_ObjetivoOrganizacionalId",
                        column: x => x.ObjetivoOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "ObjetivosOrganizacionales",
                        principalColumn: "ObjetivoOrganizacionalId");
                    table.ForeignKey(
                        name: "FK_PerfilesComponentesKPIs_PerfilesComponentes_PerfilComponenteId",
                        column: x => x.PerfilComponenteId,
                        principalSchema: "kpi",
                        principalTable: "PerfilesComponentes",
                        principalColumn: "PerfilComponenteId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                column: "GerenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_ComponentesEvaluacion_Codigo",
                schema: "kpi",
                table: "ComponentesEvaluacion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EsquemasEvaluacion_Codigo",
                schema: "kpi",
                table: "EsquemasEvaluacion",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_AreaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_GerenciaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "GerenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_NivelOrganizacionalId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "NivelOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_AreaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                columns: new[] { "PerfilEvaluacionId", "PeriodoId", "AreaId" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                columns: new[] { "PerfilEvaluacionId", "PeriodoId", "UsuarioId" },
                unique: true,
                filter: "[TipoSujeto] = 'Usuario' AND [UsuarioId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "PeriodoId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadasComponentes_EvaluacionConsolidadaId_PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesConsolidadasComponentes",
                columns: new[] { "EvaluacionConsolidadaId", "PerfilComponenteId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadasComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesConsolidadasComponentes",
                column: "PerfilComponenteId");

            migrationBuilder.CreateIndex(
                name: "IX_NivelesOrganizacionales_Codigo",
                schema: "kpi",
                table: "NivelesOrganizacionales",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesComponentes_ComponenteEvaluacionId",
                schema: "kpi",
                table: "PerfilesComponentes",
                column: "ComponenteEvaluacionId");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesComponentes_PerfilEvaluacionId_ComponenteEvaluacionId",
                schema: "kpi",
                table: "PerfilesComponentes",
                columns: new[] { "PerfilEvaluacionId", "ComponenteEvaluacionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesComponentesKPIs_KpiId",
                schema: "kpi",
                table: "PerfilesComponentesKPIs",
                column: "KpiId");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesComponentesKPIs_ObjetivoOrganizacionalId",
                schema: "kpi",
                table: "PerfilesComponentesKPIs",
                column: "ObjetivoOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesComponentesKPIs_PerfilComponenteId_KpiId",
                schema: "kpi",
                table: "PerfilesComponentesKPIs",
                columns: new[] { "PerfilComponenteId", "KpiId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesEvaluacion_EsquemaEvaluacionId_Codigo",
                schema: "kpi",
                table: "PerfilesEvaluacion",
                columns: new[] { "EsquemaEvaluacionId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PerfilesEvaluacion_NivelOrganizacionalId",
                schema: "kpi",
                table: "PerfilesEvaluacion",
                column: "NivelOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosNiveles_NivelOrganizacionalId",
                schema: "kpi",
                table: "UsuariosNiveles",
                column: "NivelOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosNiveles_UsuarioId",
                schema: "kpi",
                table: "UsuariosNiveles",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                column: "GerenciaId",
                principalSchema: "kpi",
                principalTable: "Gerencias",
                principalColumn: "GerenciaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropTable(
                name: "EvaluacionesConsolidadasComponentes",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "PerfilesComponentesKPIs",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "UsuariosNiveles",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "EvaluacionesConsolidadas",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "ObjetivosOrganizacionales",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "PerfilesComponentes",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "ComponentesEvaluacion",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "PerfilesEvaluacion",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "EsquemasEvaluacion",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "NivelesOrganizacionales",
                schema: "kpi");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropColumn(
                name: "GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
