using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SimplificarModeloKpi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KPIs_Areas_AreaId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIs_Direcciones_DireccionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_TipoSujeto_AreaId_EmpleadoId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_Ambito_DireccionId_AreaId_Codigo",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_AreaId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_DireccionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIs_Ambito",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "Ambito",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "AreaId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "DireccionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.AddColumn<int>(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PesoPct",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "PerfilComponenteId", "KpiId", "AreaId", "VigenciaDesde" },
                unique: true,
                filter: "[TipoSujeto] = 'Area' AND [PerfilComponenteId] IS NOT NULL AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_EmpleadoId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "PerfilComponenteId", "KpiId", "EmpleadoId", "VigenciaDesde" },
                unique: true,
                filter: "[TipoSujeto] = 'Empleado' AND [PerfilComponenteId] IS NOT NULL AND [EmpleadoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIsSujetosMedicion_PerfilPeso",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                sql: "(\n    ([PerfilComponenteId] IS NULL\n     AND [PesoPct] IS NULL)\n    OR\n    ([PerfilComponenteId] IS NOT NULL\n     AND [PesoPct] > 0\n     AND [PesoPct] <= 100)\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                sql: "(\n    ([TipoSujeto] = 'Area'\n     AND [AreaId] IS NOT NULL\n     AND [EmpleadoId] IS NULL)\n    OR\n    ([TipoSujeto] = 'Empleado'\n     AND [AreaId] IS NULL\n     AND [EmpleadoId] IS NOT NULL)\n)");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_Codigo",
                schema: "kpi",
                table: "KPIs",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsSujetosMedicion_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                column: "PerfilComponenteId",
                principalSchema: "kpi",
                principalTable: "PerfilesComponentes",
                principalColumn: "PerfilComponenteId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KPIsSujetosMedicion_PerfilesComponentes_PerfilComponenteId",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_AreaId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_PerfilComponenteId_KpiId_EmpleadoId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIsSujetosMedicion_PerfilPeso",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_Codigo",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "PerfilComponenteId",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropColumn(
                name: "PesoPct",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.AddColumn<string>(
                name: "Ambito",
                schema: "kpi",
                table: "KPIs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DireccionId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_TipoSujeto_AreaId_EmpleadoId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "KpiId", "TipoSujeto", "AreaId", "EmpleadoId", "VigenciaDesde" },
                unique: true,
                filter: "[EmpleadoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                sql: "(\n    ([TipoSujeto] = 'Area'\n     AND [EmpleadoId] IS NULL)\n    OR\n    ([TipoSujeto] = 'Empleado'\n     AND [EmpleadoId] IS NOT NULL)\n)");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_Ambito_DireccionId_AreaId_Codigo",
                schema: "kpi",
                table: "KPIs",
                columns: new[] { "Ambito", "DireccionId", "AreaId", "Codigo" },
                unique: true,
                filter: "[DireccionId] IS NOT NULL AND [AreaId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_AreaId",
                schema: "kpi",
                table: "KPIs",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_DireccionId",
                schema: "kpi",
                table: "KPIs",
                column: "DireccionId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIs_Ambito",
                schema: "kpi",
                table: "KPIs",
                sql: "(\n    ([Ambito] = 'Organizacion'\n     AND [DireccionId] IS NULL\n     AND [AreaId] IS NULL)\n    OR\n    ([Ambito] = 'Direccion'\n     AND [DireccionId] IS NOT NULL\n     AND [AreaId] IS NULL)\n    OR\n    ([Ambito] = 'Area'\n     AND [DireccionId] IS NOT NULL\n     AND [AreaId] IS NOT NULL)\n)");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIs_Areas_AreaId",
                schema: "kpi",
                table: "KPIs",
                column: "AreaId",
                principalSchema: "kpi",
                principalTable: "Areas",
                principalColumn: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIs_Direcciones_DireccionId",
                schema: "kpi",
                table: "KPIs",
                column: "DireccionId",
                principalSchema: "kpi",
                principalTable: "Direcciones",
                principalColumn: "DireccionId");
        }
    }
}
