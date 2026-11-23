using System;
using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261112113000_AgregarEstructuraEstrategicaBSC")]
    public partial class AgregarEstructuraEstrategicaBSC : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Perspectivas",
                schema: "kpi",
                columns: table => new
                {
                    PerspectivaId = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_Perspectivas", x => x.PerspectivaId));

            migrationBuilder.CreateTable(
                name: "ObjetivosEstrategicos",
                schema: "kpi",
                columns: table => new
                {
                    ObjetivoEstrategicoId = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    PerspectivaId = table.Column<int>(type: "int", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObjetivosEstrategicos", x => x.ObjetivoEstrategicoId);
                    table.ForeignKey("FK_ObjetivosEstrategicos_Perspectivas_PerspectivaId", x => x.PerspectivaId, principalSchema: "kpi", principalTable: "Perspectivas", principalColumn: "PerspectivaId", onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.AddColumn<int>(
                name: "ObjetivoEstrategicoId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(name: "IX_Perspectivas_Codigo", schema: "kpi", table: "Perspectivas", column: "Codigo", unique: true);
            migrationBuilder.CreateIndex(name: "IX_Perspectivas_Nombre", schema: "kpi", table: "Perspectivas", column: "Nombre", unique: true);
            migrationBuilder.CreateIndex(name: "IX_ObjetivosEstrategicos_PerspectivaId_Codigo", schema: "kpi", table: "ObjetivosEstrategicos", columns: new[] { "PerspectivaId", "Codigo" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_ObjetivosEstrategicos_PerspectivaId_Nombre", schema: "kpi", table: "ObjetivosEstrategicos", columns: new[] { "PerspectivaId", "Nombre" }, unique: true);
            migrationBuilder.CreateIndex(name: "IX_KPIs_ObjetivoEstrategicoId", schema: "kpi", table: "KPIs", column: "ObjetivoEstrategicoId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIs_ObjetivosEstrategicos_ObjetivoEstrategicoId",
                schema: "kpi",
                table: "KPIs",
                column: "ObjetivoEstrategicoId",
                principalSchema: "kpi",
                principalTable: "ObjetivosEstrategicos",
                principalColumn: "ObjetivoEstrategicoId",
                onDelete: ReferentialAction.NoAction);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_KPIs_ObjetivosEstrategicos_ObjetivoEstrategicoId", schema: "kpi", table: "KPIs");
            migrationBuilder.DropIndex(name: "IX_KPIs_ObjetivoEstrategicoId", schema: "kpi", table: "KPIs");
            migrationBuilder.DropColumn(name: "ObjetivoEstrategicoId", schema: "kpi", table: "KPIs");
            migrationBuilder.DropTable(name: "ObjetivosEstrategicos", schema: "kpi");
            migrationBuilder.DropTable(name: "Perspectivas", schema: "kpi");
        }
    }
}
