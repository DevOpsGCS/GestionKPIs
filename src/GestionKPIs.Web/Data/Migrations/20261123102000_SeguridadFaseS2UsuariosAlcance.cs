using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261123102000_SeguridadFaseS2UsuariosAlcance")]
public partial class SeguridadFaseS2UsuariosAlcance : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "AlcanceGlobal",
            schema: "kpi",
            table: "Usuarios",
            type: "bit",
            nullable: false,
            defaultValue: false);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AlcanceGlobal",
            schema: "kpi",
            table: "Usuarios");
    }
}
