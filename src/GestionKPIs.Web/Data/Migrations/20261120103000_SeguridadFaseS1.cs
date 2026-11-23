using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261120103000_SeguridadFaseS1")]
public partial class SeguridadFaseS1 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "PermiteAutoevaluacion",
            schema: "kpi",
            table: "Periodos",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PermiteAutoevaluacion",
            schema: "kpi",
            table: "Periodos");
    }
}
