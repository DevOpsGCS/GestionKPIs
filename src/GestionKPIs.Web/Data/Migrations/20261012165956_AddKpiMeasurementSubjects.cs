using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddKpiMeasurementSubjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_KPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsAsignaciones_KPIs_KpiId",
                schema: "kpi",
                table: "KPIsAsignaciones");

            migrationBuilder.RenameColumn(
                name: "KpiId",
                schema: "kpi",
                table: "KPIsAsignaciones",
                newName: "KpiSujetoMedicionId");

            migrationBuilder.RenameIndex(
                name: "IX_KPIsAsignaciones_KpiId_UsuarioId_TipoAsignacion_VigenciaDesde",
                schema: "kpi",
                table: "KPIsAsignaciones",
                newName: "IX_KPIsAsignaciones_KpiSujetoMedicionId_UsuarioId_TipoAsignacion_VigenciaDesde");

            migrationBuilder.RenameColumn(
                name: "KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                newName: "KpiSujetoMedicionId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesKPIs_KpiId_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                newName: "IX_EvaluacionesKPIs_KpiSujetoMedicionId_PeriodoId");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioCreacion",
                schema: "kpi",
                table: "KPIsAsignaciones",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "KPIsSujetosMedicion",
                schema: "kpi",
                columns: table => new
                {
                    KpiSujetoMedicionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    TipoSujeto = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsSujetosMedicion", x => x.KpiSujetoMedicionId);
                    table.CheckConstraint("CK_KPIsSujetosMedicion_Tipo", "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [UsuarioId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [UsuarioId] IS NOT NULL)\r\n)");
                    table.CheckConstraint("CK_KPIsSujetosMedicion_Vigencia", "[VigenciaHasta] IS NULL\r\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_KPIsSujetosMedicion_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                    table.ForeignKey(
                        name: "FK_KPIsSujetosMedicion_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                    table.ForeignKey(
                        name: "FK_KPIsSujetosMedicion_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_AreaId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_Activo",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "KpiId", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_TipoSujeto_AreaId_UsuarioId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "KpiId", "TipoSujeto", "AreaId", "UsuarioId", "VigenciaDesde" },
                unique: true,
                filter: "[UsuarioId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_UsuarioId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_KPIsSujetosMedicion_KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiSujetoMedicionId",
                principalSchema: "kpi",
                principalTable: "KPIsSujetosMedicion",
                principalColumn: "KpiSujetoMedicionId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsAsignaciones_KPIsSujetosMedicion_KpiSujetoMedicionId",
                schema: "kpi",
                table: "KPIsAsignaciones",
                column: "KpiSujetoMedicionId",
                principalSchema: "kpi",
                principalTable: "KPIsSujetosMedicion",
                principalColumn: "KpiSujetoMedicionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_KPIsSujetosMedicion_KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsAsignaciones_KPIsSujetosMedicion_KpiSujetoMedicionId",
                schema: "kpi",
                table: "KPIsAsignaciones");

            migrationBuilder.DropTable(
                name: "KPIsSujetosMedicion",
                schema: "kpi");

            migrationBuilder.RenameColumn(
                name: "KpiSujetoMedicionId",
                schema: "kpi",
                table: "KPIsAsignaciones",
                newName: "KpiId");

            migrationBuilder.RenameIndex(
                name: "IX_KPIsAsignaciones_KpiSujetoMedicionId_UsuarioId_TipoAsignacion_VigenciaDesde",
                schema: "kpi",
                table: "KPIsAsignaciones",
                newName: "IX_KPIsAsignaciones_KpiId_UsuarioId_TipoAsignacion_VigenciaDesde");

            migrationBuilder.RenameColumn(
                name: "KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                newName: "KpiId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesKPIs_KpiSujetoMedicionId_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                newName: "IX_EvaluacionesKPIs_KpiId_PeriodoId");

            migrationBuilder.AlterColumn<string>(
                name: "UsuarioCreacion",
                schema: "kpi",
                table: "KPIsAsignaciones",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_KPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiId",
                principalSchema: "kpi",
                principalTable: "KPIs",
                principalColumn: "KpiId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsAsignaciones_KPIs_KpiId",
                schema: "kpi",
                table: "KPIsAsignaciones",
                column: "KpiId",
                principalSchema: "kpi",
                principalTable: "KPIs",
                principalColumn: "KpiId");
        }
    }
}
