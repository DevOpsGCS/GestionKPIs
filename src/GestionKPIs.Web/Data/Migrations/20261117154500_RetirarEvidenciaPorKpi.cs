using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261117154500_RetirarEvidenciaPorKpi")]
public partial class RetirarEvidenciaPorKpi : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_KPIs_Evidencia",
            schema: "kpi",
            table: "KPIs");

        migrationBuilder.DropColumn(
            name: "PermiteEvidencia",
            schema: "kpi",
            table: "KPIs");

        migrationBuilder.DropColumn(
            name: "RequiereEvidencia",
            schema: "kpi",
            table: "KPIs");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "PermiteEvidencia",
            schema: "kpi",
            table: "KPIs",
            type: "bit",
            nullable: false,
            defaultValue: true);

        migrationBuilder.AddColumn<bool>(
            name: "RequiereEvidencia",
            schema: "kpi",
            table: "KPIs",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddCheckConstraint(
            name: "CK_KPIs_Evidencia",
            schema: "kpi",
            table: "KPIs",
            sql: "[RequiereEvidencia] = 0 OR [PermiteEvidencia] = 1");
    }
}
