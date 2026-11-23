using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConstructorVisualFormulaKpi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KPIsMetodosFormulaTokens",
                schema: "kpi",
                columns: table => new
                {
                    KpiMetodoFormulaTokenId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    TipoToken = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FormulaVariableId = table.Column<int>(type: "int", nullable: true),
                    Operador = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    ValorConstante = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: true),
                    TipoConstante = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsMetodosFormulaTokens", x => x.KpiMetodoFormulaTokenId);
                    table.CheckConstraint("CK_KPIsMetodosFormulaTokens_Orden", "[Orden] > 0");
                    table.CheckConstraint("CK_KPIsMetodosFormulaTokens_Tipo", "(\n    [TipoToken] = 'Variable'\n    AND [FormulaVariableId] IS NOT NULL\n    AND [Operador] IS NULL\n    AND [ValorConstante] IS NULL\n    AND [TipoConstante] IS NULL\n)\nOR\n(\n    [TipoToken] = 'Operador'\n    AND [FormulaVariableId] IS NULL\n    AND [Operador] IN ('+', '-', '*', '/', '(', ')')\n    AND [ValorConstante] IS NULL\n    AND [TipoConstante] IS NULL\n)\nOR\n(\n    [TipoToken] = 'Constante'\n    AND [FormulaVariableId] IS NULL\n    AND [Operador] IS NULL\n    AND [ValorConstante] IS NOT NULL\n    AND [ValorConstante] >= 0\n    AND [TipoConstante] IN ('Numero', 'Porcentaje')\n    AND (\n        [TipoConstante] <> 'Porcentaje'\n        OR [ValorConstante] <= 999.99\n    )\n)");
                    table.ForeignKey(
                        name: "FK_KPIsMetodosFormulaTokens_FormulaVariables_FormulaVariableId",
                        column: x => x.FormulaVariableId,
                        principalSchema: "kpi",
                        principalTable: "FormulaVariables",
                        principalColumn: "FormulaVariableId");
                    table.ForeignKey(
                        name: "FK_KPIsMetodosFormulaTokens_KPIsMetodos_KpiMetodoId",
                        column: x => x.KpiMetodoId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetodos",
                        principalColumn: "KpiMetodoId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetodosFormulaTokens_FormulaVariableId",
                schema: "kpi",
                table: "KPIsMetodosFormulaTokens",
                column: "FormulaVariableId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetodosFormulaTokens_KpiMetodoId_Orden",
                schema: "kpi",
                table: "KPIsMetodosFormulaTokens",
                columns: new[] { "KpiMetodoId", "Orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KPIsMetodosFormulaTokens",
                schema: "kpi");
        }
    }
}
