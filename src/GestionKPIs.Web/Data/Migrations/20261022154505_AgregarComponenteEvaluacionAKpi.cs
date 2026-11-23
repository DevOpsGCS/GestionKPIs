using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarComponenteEvaluacionAKpi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs",
                column: "ComponenteEvaluacionId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIs_ComponentesEvaluacion_ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs",
                column: "ComponenteEvaluacionId",
                principalSchema: "kpi",
                principalTable: "ComponentesEvaluacion",
                principalColumn: "ComponenteEvaluacionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KPIs_ComponentesEvaluacion_ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "ComponenteEvaluacionId",
                schema: "kpi",
                table: "KPIs");
        }
    }
}
