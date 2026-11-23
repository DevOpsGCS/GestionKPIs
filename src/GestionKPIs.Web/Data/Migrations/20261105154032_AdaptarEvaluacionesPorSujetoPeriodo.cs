using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaptarEvaluacionesPorSujetoPeriodo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_KpiSujetoMedicionId_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.AlterColumn<int>(
                name: "KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: false);

            migrationBuilder.AddColumn<int>(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "TipoSujeto",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiSujetoMedicionId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_PerfilComponenteId_KpiId_PeriodoId_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "AreaId" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "EmpleadoId" },
                unique: true,
                filter: "[TipoSujeto] = 'Empleado' AND [EmpleadoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EvaluacionesKPIs_Sujeto",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                sql: "(\n    ([TipoSujeto] = 'Area'\n    AND [AreaId] IS NOT NULL\n    AND [EmpleadoId] IS NULL)\n    OR\n    ([TipoSujeto] = 'Empleado'\n    AND [EmpleadoId] IS NOT NULL\n    AND [AreaId] IS NULL)\n)");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_Areas_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "AreaId",
                principalSchema: "kpi",
                principalTable: "Areas",
                principalColumn: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_Empleados_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "EmpleadoId",
                principalSchema: "kpi",
                principalTable: "Empleados",
                principalColumn: "EmpleadoId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_KPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "KpiId",
                principalSchema: "kpi",
                principalTable: "KPIs",
                principalColumn: "KpiId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesKPIs_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                column: "PerfilComponenteId",
                principalSchema: "kpi",
                principalTable: "PerfilesComponentes",
                principalColumn: "PerfilComponenteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_Areas_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_Empleados_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_KPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesKPIs_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_PerfilComponenteId_KpiId_PeriodoId_AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesKPIs_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EvaluacionesKPIs_Sujeto",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropColumn(
                name: "AreaId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropColumn(
                name: "EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropColumn(
                name: "KpiId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropColumn(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.DropColumn(
                name: "TipoSujeto",
                schema: "kpi",
                table: "EvaluacionesKPIs");

            migrationBuilder.AlterColumn<int>(
                name: "KpiSujetoMedicionId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesKPIs_KpiSujetoMedicionId_PeriodoId",
                schema: "kpi",
                table: "EvaluacionesKPIs",
                columns: new[] { "KpiSujetoMedicionId", "PeriodoId" },
                unique: true);
        }
    }
}
