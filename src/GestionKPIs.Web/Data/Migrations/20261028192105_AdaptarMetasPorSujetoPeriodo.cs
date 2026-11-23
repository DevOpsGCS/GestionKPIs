using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AdaptarMetasPorSujetoPeriodo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_KpiId_Version",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIsMetas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "KPIsMetas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PeriodoId",
                schema: "kpi",
                table: "KPIsMetas",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TipoSujeto",
                schema: "kpi",
                table: "KPIsMetas",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_AreaId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "EmpleadoId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_KpiId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "KpiId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_AreaId",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "AreaId" },
                unique: true,
                filter: "[Activo] = 1 AND [TipoSujeto] = 'Area' AND [PerfilComponenteId] IS NOT NULL AND [PeriodoId] IS NOT NULL AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_AreaId_Version",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "AreaId", "Version" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [PerfilComponenteId] IS NOT NULL AND [PeriodoId] IS NOT NULL AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "EmpleadoId" },
                unique: true,
                filter: "[Activo] = 1 AND [TipoSujeto] = 'Empleado' AND [PerfilComponenteId] IS NOT NULL AND [PeriodoId] IS NOT NULL AND [EmpleadoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId_Version",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "PerfilComponenteId", "KpiId", "PeriodoId", "EmpleadoId", "Version" },
                unique: true,
                filter: "[TipoSujeto] = 'Empleado' AND [PerfilComponenteId] IS NOT NULL AND [PeriodoId] IS NOT NULL AND [EmpleadoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_PeriodoId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "PeriodoId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIsMetas_SujetoPeriodo",
                schema: "kpi",
                table: "KPIsMetas",
                sql: "(\n    [PerfilComponenteId] IS NULL\n    AND [PeriodoId] IS NULL\n    AND [TipoSujeto] IS NULL\n    AND [AreaId] IS NULL\n    AND [EmpleadoId] IS NULL\n)\nOR\n(\n    [PerfilComponenteId] IS NOT NULL\n    AND [PeriodoId] IS NOT NULL\n    AND\n    (\n        (\n            [TipoSujeto] = 'Area'\n            AND [AreaId] IS NOT NULL\n            AND [EmpleadoId] IS NULL\n        )\n        OR\n        (\n            [TipoSujeto] = 'Empleado'\n            AND [AreaId] IS NULL\n            AND [EmpleadoId] IS NOT NULL\n        )\n    )\n)");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsMetas_Areas_AreaId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "AreaId",
                principalSchema: "kpi",
                principalTable: "Areas",
                principalColumn: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsMetas_Empleados_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "EmpleadoId",
                principalSchema: "kpi",
                principalTable: "Empleados",
                principalColumn: "EmpleadoId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsMetas_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "PerfilComponenteId",
                principalSchema: "kpi",
                principalTable: "PerfilesComponentes",
                principalColumn: "PerfilComponenteId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsMetas_Periodos_PeriodoId",
                schema: "kpi",
                table: "KPIsMetas",
                column: "PeriodoId",
                principalSchema: "kpi",
                principalTable: "Periodos",
                principalColumn: "PeriodoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KPIsMetas_Areas_AreaId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsMetas_Empleados_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsMetas_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsMetas_Periodos_PeriodoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_AreaId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_KpiId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_AreaId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_AreaId_Version",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_PerfilComponenteId_KpiId_PeriodoId_EmpleadoId_Version",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropIndex(
                name: "IX_KPIsMetas_PeriodoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIsMetas_SujetoPeriodo",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropColumn(
                name: "AreaId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropColumn(
                name: "EmpleadoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropColumn(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropColumn(
                name: "PeriodoId",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.DropColumn(
                name: "TipoSujeto",
                schema: "kpi",
                table: "KPIsMetas");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetas_KpiId_Version",
                schema: "kpi",
                table: "KPIsMetas",
                columns: new[] { "KpiId", "Version" },
                unique: true);
        }
    }
}
