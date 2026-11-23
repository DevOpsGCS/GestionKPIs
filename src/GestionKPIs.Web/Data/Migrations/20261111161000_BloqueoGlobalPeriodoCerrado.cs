using GestionKPIs.Web.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261111161000_BloqueoGlobalPeriodoCerrado")]
public partial class BloqueoGlobalPeriodoCerrado : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Metas asociadas directamente a un período.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_KPIsMetas_BloqueoPeriodoCerrado]
            ON [kpi].[KPIsMetas]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE x.[PeriodoId] IS NOT NULL
                      AND p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE x.[PeriodoId] IS NOT NULL
                      AND p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51001, 'El período está cerrado. No se pueden modificar las metas asociadas.', 1;
                END
            END
            """);

        // Resultado principal del KPI.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_EvaluacionesKPIs_BloqueoPeriodoCerrado]
            ON [kpi].[EvaluacionesKPIs]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51002, 'El período está cerrado. No se pueden modificar los resultados KPI.', 1;
                END
            END
            """);

        // Valores de fórmulas utilizados para llegar al resultado.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_FormulaValores_BloqueoPeriodoCerrado]
            ON [kpi].[FormulaValores]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51003, 'El período está cerrado. No se pueden modificar las variables capturadas.', 1;
                END
            END
            """);

        // Respuestas de encuestas / evaluación aptitudinal.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_EncuestaRespuestas_BloqueoPeriodoCerrado]
            ON [kpi].[EncuestaRespuestas]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51004, 'El período está cerrado. No se pueden modificar las respuestas de la evaluación.', 1;
                END
            END
            """);

        // Evidencias ligadas a una evaluación.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_Evidencias_BloqueoPeriodoCerrado]
            ON [kpi].[Evidencias]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51005, 'El período está cerrado. No se pueden modificar las evidencias.', 1;
                END
            END
            """);

        // Historial de revisión: durante un cierre no debe haber nuevas decisiones.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_Revisiones_BloqueoPeriodoCerrado]
            ON [kpi].[Revisiones]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[EvaluacionesKPIs] e ON e.[EvaluacionKpiId] = x.[EvaluacionKpiId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = e.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51006, 'El período está cerrado. No se pueden registrar decisiones de revisión.', 1;
                END
            END
            """);

        // Nota final consolidada.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_EvaluacionesConsolidadas_BloqueoPeriodoCerrado]
            ON [kpi].[EvaluacionesConsolidadas]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = x.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51007, 'El período está cerrado. No se puede modificar la consolidación.', 1;
                END
            END
            """);

        // Detalle de componentes de la consolidación.
        migrationBuilder.Sql(
            """
            CREATE OR ALTER TRIGGER [kpi].[TR_EvaluacionesConsolidadasComponentes_BloqueoPeriodoCerrado]
            ON [kpi].[EvaluacionesConsolidadasComponentes]
            AFTER INSERT, UPDATE, DELETE
            AS
            BEGIN
                SET NOCOUNT ON;

                IF EXISTS (
                    SELECT 1
                    FROM inserted x
                    INNER JOIN [kpi].[EvaluacionesConsolidadas] c
                        ON c.[EvaluacionConsolidadaId] = x.[EvaluacionConsolidadaId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = c.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                OR EXISTS (
                    SELECT 1
                    FROM deleted x
                    INNER JOIN [kpi].[EvaluacionesConsolidadas] c
                        ON c.[EvaluacionConsolidadaId] = x.[EvaluacionConsolidadaId]
                    INNER JOIN [kpi].[Periodos] p ON p.[PeriodoId] = c.[PeriodoId]
                    WHERE p.[Estado] <> N'Abierto'
                )
                BEGIN
                    THROW 51008, 'El período está cerrado. No se puede modificar el detalle consolidado.', 1;
                END
            END
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_EvaluacionesConsolidadasComponentes_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_EvaluacionesConsolidadas_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_Revisiones_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_Evidencias_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_EncuestaRespuestas_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_FormulaValores_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_EvaluacionesKPIs_BloqueoPeriodoCerrado];");
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS [kpi].[TR_KPIsMetas_BloqueoPeriodoCerrado];");
    }
}
