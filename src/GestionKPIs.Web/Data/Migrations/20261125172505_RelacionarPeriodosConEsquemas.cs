using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RelacionarPeriodosConEsquemas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Agregar la nueva relación como nullable temporalmente.
            //    Esto conserva todos los PeriodoId existentes.
            migrationBuilder.AddColumn<int>(
                name: "EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos",
                type: "int",
                nullable: true);

            // 2. Validar que cada período existente pueda asociarse
            //    de forma inequívoca a exactamente un esquema cuya
            //    vigencia contenga completamente sus fechas.
            migrationBuilder.Sql(
                """
                IF EXISTS
                (
                    SELECT 1
                    FROM kpi.Periodos p
                    CROSS APPLY
                    (
                        SELECT COUNT(*) AS Coincidencias
                        FROM kpi.EsquemasEvaluacion e
                        WHERE p.FechaInicio >= e.VigenciaDesde
                          AND p.FechaFin <= ISNULL(
                                e.VigenciaHasta,
                                CONVERT(date, '9999-12-31')
                              )
                    ) x
                    WHERE x.Coincidencias <> 1
                )
                BEGIN
                    THROW 51000,
                        'No se puede relacionar Periodos con EsquemasEvaluacion: existe al menos un período que no coincide exactamente con un único esquema por vigencia.',
                        1;
                END;
                """
            );

            // 3. Completar la relación para los períodos existentes.
            migrationBuilder.Sql(
                """
                UPDATE p
                SET p.EsquemaEvaluacionId = e.EsquemaEvaluacionId
                FROM kpi.Periodos p
                INNER JOIN kpi.EsquemasEvaluacion e
                    ON p.FechaInicio >= e.VigenciaDesde
                   AND p.FechaFin <= ISNULL(
                        e.VigenciaHasta,
                        CONVERT(date, '9999-12-31')
                   );
                """
            );

            // 4. Una vez migrados los datos, hacer obligatoria la relación.
            migrationBuilder.AlterColumn<int>(
                name: "EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // 5. Índice para búsquedas por esquema.
            migrationBuilder.CreateIndex(
                name: "IX_Periodos_EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos",
                column: "EsquemaEvaluacionId");

            // 6. FK explícita sin borrado en cascada.
            migrationBuilder.AddForeignKey(
                name: "FK_Periodos_EsquemasEvaluacion_EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos",
                column: "EsquemaEvaluacionId",
                principalSchema: "kpi",
                principalTable: "EsquemasEvaluacion",
                principalColumn: "EsquemaEvaluacionId",
                onDelete: ReferentialAction.NoAction);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Periodos_EsquemasEvaluacion_EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos");

            migrationBuilder.DropIndex(
                name: "IX_Periodos_EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos");

            migrationBuilder.DropColumn(
                name: "EsquemaEvaluacionId",
                schema: "kpi",
                table: "Periodos");
        }
    }
}
