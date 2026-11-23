using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgregarEscalaMetodosKpi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KPIsMetodosEscalaOpciones",
                schema: "kpi",
                columns: table => new
                {
                    KpiMetodoEscalaOpcionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiMetodoId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Etiqueta = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PorcentajeCumplimiento = table.Column<decimal>(type: "decimal(9,2)", precision: 9, scale: 2, nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsMetodosEscalaOpciones", x => x.KpiMetodoEscalaOpcionId);
                    table.CheckConstraint("CK_KPIsMetodosEscalaOpciones_Orden", "[Orden] > 0");
                    table.CheckConstraint("CK_KPIsMetodosEscalaOpciones_Porcentaje", "[PorcentajeCumplimiento] >= 0 AND [PorcentajeCumplimiento] <= 999.99");
                    table.ForeignKey(
                        name: "FK_KPIsMetodosEscalaOpciones_KPIsMetodos_KpiMetodoId",
                        column: x => x.KpiMetodoId,
                        principalSchema: "kpi",
                        principalTable: "KPIsMetodos",
                        principalColumn: "KpiMetodoId");
                });

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetodosEscalaOpciones_KpiMetodoId_Codigo",
                schema: "kpi",
                table: "KPIsMetodosEscalaOpciones",
                columns: new[] { "KpiMetodoId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsMetodosEscalaOpciones_KpiMetodoId_Orden",
                schema: "kpi",
                table: "KPIsMetodosEscalaOpciones",
                columns: new[] { "KpiMetodoId", "Orden" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KPIsMetodosEscalaOpciones",
                schema: "kpi");
        }
    }
}
