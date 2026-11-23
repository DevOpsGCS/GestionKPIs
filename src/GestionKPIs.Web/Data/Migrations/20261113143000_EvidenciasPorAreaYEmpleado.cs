using System;
using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261113143000_EvidenciasPorAreaYEmpleado")]
public partial class EvidenciasPorAreaYEmpleado : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EvidenciasEvaluacion",
            schema: "kpi",
            columns: table => new
            {
                EvidenciaEvaluacionId = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PeriodoId = table.Column<int>(type: "int", nullable: false),
                TipoAlcance = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                AreaId = table.Column<int>(type: "int", nullable: true),
                EmpleadoId = table.Column<int>(type: "int", nullable: true),
                NombreArchivo = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                MimeType = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                Contenido = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                Descripcion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                FechaInactivacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UsuarioInactivacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EvidenciasEvaluacion", x => x.EvidenciaEvaluacionId);

                table.CheckConstraint(
                    "CK_EvidenciasEvaluacion_Alcance",
                    "([TipoAlcance] = 'Area' AND [AreaId] IS NOT NULL AND [EmpleadoId] IS NULL) OR ([TipoAlcance] = 'Empleado' AND [EmpleadoId] IS NOT NULL AND [AreaId] IS NULL)");

                table.CheckConstraint(
                    "CK_EvidenciasEvaluacion_Tamano",
                    "[TamanoBytes] > 0");

                table.ForeignKey(
                    name: "FK_EvidenciasEvaluacion_Areas_AreaId",
                    column: x => x.AreaId,
                    principalSchema: "kpi",
                    principalTable: "Areas",
                    principalColumn: "AreaId",
                    onDelete: ReferentialAction.NoAction);

                table.ForeignKey(
                    name: "FK_EvidenciasEvaluacion_Empleados_EmpleadoId",
                    column: x => x.EmpleadoId,
                    principalSchema: "kpi",
                    principalTable: "Empleados",
                    principalColumn: "EmpleadoId",
                    onDelete: ReferentialAction.NoAction);

                table.ForeignKey(
                    name: "FK_EvidenciasEvaluacion_Periodos_PeriodoId",
                    column: x => x.PeriodoId,
                    principalSchema: "kpi",
                    principalTable: "Periodos",
                    principalColumn: "PeriodoId",
                    onDelete: ReferentialAction.NoAction);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EvidenciasEvaluacion_PeriodoId_AreaId",
            schema: "kpi",
            table: "EvidenciasEvaluacion",
            columns: new[] { "PeriodoId", "AreaId" },
            filter: "[TipoAlcance] = 'Area' AND [Activo] = 1");

        migrationBuilder.CreateIndex(
            name: "IX_EvidenciasEvaluacion_PeriodoId_EmpleadoId",
            schema: "kpi",
            table: "EvidenciasEvaluacion",
            columns: new[] { "PeriodoId", "EmpleadoId" },
            filter: "[TipoAlcance] = 'Empleado' AND [Activo] = 1");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EvidenciasEvaluacion",
            schema: "kpi");
    }
}
