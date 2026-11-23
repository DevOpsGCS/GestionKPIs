using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class CorregirAreaIdNullableKpiSujeto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El índice depende de AreaId, por lo que debe eliminarse
            // temporalmente antes de cambiar la nulabilidad de la columna.
            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "PerfilComponenteId", "KpiId", "AreaId", "VigenciaDesde" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [PerfilComponenteId] IS NOT NULL AND [AreaId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Mismo principio al revertir: eliminar el índice antes
            // de volver AreaId a NOT NULL.
            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "PerfilComponenteId", "KpiId", "AreaId", "VigenciaDesde" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [PerfilComponenteId] IS NOT NULL AND [AreaId] IS NOT NULL");
        }
    }
}
