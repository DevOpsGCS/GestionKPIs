using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionKPIs.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RefactorOrganizationAndEmployees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Areas_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Areas");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesConsolidadas_Gerencias_GerenciaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesConsolidadas_Usuarios_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsSujetosMedicion_Usuarios_UsuarioId",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Areas_AreaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuariosAlcances_Gerencias_GerenciaId",
                schema: "kpi",
                table: "UsuariosAlcances");

            migrationBuilder.DropTable(
                name: "Gerencias",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "UsuariosNiveles",
                schema: "kpi");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsuariosAlcances_Nivel",
                schema: "kpi",
                table: "UsuariosAlcances");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_AreaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PerfilesEvaluacion_TipoNivel",
                schema: "kpi",
                table: "PerfilesEvaluacion");

            migrationBuilder.DropIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_TipoSujeto_AreaId_UsuarioId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropIndex(
                name: "IX_KPIs_AreaId_Codigo",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EvaluacionesConsolidadas_Sujeto",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropColumn(
                name: "GerenciaId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.RenameColumn(
                name: "GerenciaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "DireccionId");

            migrationBuilder.RenameIndex(
                name: "IX_UsuariosAlcances_UsuarioId_Nivel_GerenciaId_AreaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "IX_UsuariosAlcances_UsuarioId_Nivel_DireccionId_AreaId");

            migrationBuilder.RenameIndex(
                name: "IX_UsuariosAlcances_GerenciaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "IX_UsuariosAlcances_DireccionId");

            migrationBuilder.RenameColumn(
                name: "AreaId",
                schema: "kpi",
                table: "Usuarios",
                newName: "EmpleadoId");

            migrationBuilder.RenameColumn(
                name: "UsuarioId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                newName: "EmpleadoId");

            migrationBuilder.RenameIndex(
                name: "IX_KPIsSujetosMedicion_UsuarioId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                newName: "IX_KPIsSujetosMedicion_EmpleadoId");

            migrationBuilder.RenameColumn(
                name: "UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "EmpleadoId");

            migrationBuilder.RenameColumn(
                name: "GerenciaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "DireccionId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesConsolidadas_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "IX_EvaluacionesConsolidadas_EmpleadoId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesConsolidadas_GerenciaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "IX_EvaluacionesConsolidadas_DireccionId");

            migrationBuilder.RenameColumn(
                name: "GerenciaId",
                schema: "kpi",
                table: "Areas",
                newName: "DireccionId");

            migrationBuilder.RenameIndex(
                name: "IX_Areas_GerenciaId_Codigo",
                schema: "kpi",
                table: "Areas",
                newName: "IX_Areas_DireccionId_Codigo");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Descripcion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(1500)",
                maxLength: 1500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Codigo",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Ambito",
                schema: "kpi",
                table: "KPIs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DireccionId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Direcciones",
                schema: "kpi",
                columns: table => new
                {
                    DireccionId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Direcciones", x => x.DireccionId);
                });

            migrationBuilder.CreateTable(
                name: "KPIsObjetivosOrganizacionales",
                schema: "kpi",
                columns: table => new
                {
                    KpiObjetivoOrganizacionalId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KpiId = table.Column<int>(type: "int", nullable: false),
                    ObjetivoOrganizacionalId = table.Column<int>(type: "int", nullable: false),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KPIsObjetivosOrganizacionales", x => x.KpiObjetivoOrganizacionalId);
                    table.CheckConstraint("CK_KPIsObjetivosOrganizacionales_Vigencia", "[VigenciaHasta] IS NULL\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_KPIsObjetivosOrganizacionales_KPIs_KpiId",
                        column: x => x.KpiId,
                        principalSchema: "kpi",
                        principalTable: "KPIs",
                        principalColumn: "KpiId");
                    table.ForeignKey(
                        name: "FK_KPIsObjetivosOrganizacionales_ObjetivosOrganizacionales_ObjetivoOrganizacionalId",
                        column: x => x.ObjetivoOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "ObjetivosOrganizacionales",
                        principalColumn: "ObjetivoOrganizacionalId");
                });

            migrationBuilder.CreateTable(
                name: "Empleados",
                schema: "kpi",
                columns: table => new
                {
                    EmpleadoId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    NombreCompleto = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cargo = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Correo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DireccionId = table.Column<int>(type: "int", nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: true),
                    FechaIngreso = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empleados", x => x.EmpleadoId);
                    table.ForeignKey(
                        name: "FK_Empleados_Areas_AreaId",
                        column: x => x.AreaId,
                        principalSchema: "kpi",
                        principalTable: "Areas",
                        principalColumn: "AreaId");
                    table.ForeignKey(
                        name: "FK_Empleados_Direcciones_DireccionId",
                        column: x => x.DireccionId,
                        principalSchema: "kpi",
                        principalTable: "Direcciones",
                        principalColumn: "DireccionId");
                });

            migrationBuilder.CreateTable(
                name: "EmpleadosNiveles",
                schema: "kpi",
                columns: table => new
                {
                    EmpleadoNivelId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmpleadoId = table.Column<int>(type: "int", nullable: false),
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: false),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmpleadosNiveles", x => x.EmpleadoNivelId);
                    table.CheckConstraint("CK_EmpleadosNiveles_Vigencia", "[VigenciaHasta] IS NULL\nOR [VigenciaHasta] >= [VigenciaDesde]");
                    table.ForeignKey(
                        name: "FK_EmpleadosNiveles_Empleados_EmpleadoId",
                        column: x => x.EmpleadoId,
                        principalSchema: "kpi",
                        principalTable: "Empleados",
                        principalColumn: "EmpleadoId");
                    table.ForeignKey(
                        name: "FK_EmpleadosNiveles_NivelesOrganizacionales_NivelOrganizacionalId",
                        column: x => x.NivelOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "NivelesOrganizacionales",
                        principalColumn: "NivelOrganizacionalId");
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsuariosAlcances_Nivel",
                schema: "kpi",
                table: "UsuariosAlcances",
                sql: "(\n    ([Nivel] = 'Direccion'\n     AND [AreaId] IS NULL)\n    OR\n    ([Nivel] = 'Area'\n     AND [AreaId] IS NOT NULL)\n)");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_EmpleadoId",
                schema: "kpi",
                table: "Usuarios",
                column: "EmpleadoId",
                unique: true,
                filter: "[EmpleadoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PerfilesEvaluacion_TipoNivel",
                schema: "kpi",
                table: "PerfilesEvaluacion",
                sql: "(\n    ([TipoSujeto] = 'Area'\n    AND [NivelOrganizacionalId] IS NULL)\n    OR\n    ([TipoSujeto] = 'Empleado'\n    AND [NivelOrganizacionalId] IS NOT NULL)\n)");

            migrationBuilder.CreateIndex(
                name: "IX_ObjetivosOrganizacionales_Codigo",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                column: "Codigo",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ObjetivosOrganizacionales_Vigencia",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                sql: "[VigenciaHasta] IS NULL\nOR [VigenciaHasta] >= [VigenciaDesde]");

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

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                columns: new[] { "PerfilEvaluacionId", "PeriodoId", "EmpleadoId" },
                unique: true,
                filter: "[TipoSujeto] = 'Empleado' AND [EmpleadoId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EvaluacionesConsolidadas_Sujeto",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                sql: "(\n    ([TipoSujeto] = 'Area'\n     AND [AreaId] IS NOT NULL\n     AND [EmpleadoId] IS NULL\n     AND [NivelOrganizacionalId] IS NULL)\n    OR\n    ([TipoSujeto] = 'Empleado'\n     AND [EmpleadoId] IS NOT NULL\n     AND [NivelOrganizacionalId] IS NOT NULL)\n)");

            migrationBuilder.CreateIndex(
                name: "IX_Direcciones_Codigo",
                schema: "kpi",
                table: "Direcciones",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Direcciones_Nombre",
                schema: "kpi",
                table: "Direcciones",
                column: "Nombre",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_AreaId",
                schema: "kpi",
                table: "Empleados",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_Codigo",
                schema: "kpi",
                table: "Empleados",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_Correo",
                schema: "kpi",
                table: "Empleados",
                column: "Correo");

            migrationBuilder.CreateIndex(
                name: "IX_Empleados_DireccionId",
                schema: "kpi",
                table: "Empleados",
                column: "DireccionId");

            migrationBuilder.CreateIndex(
                name: "IX_EmpleadosNiveles_EmpleadoId_VigenciaDesde",
                schema: "kpi",
                table: "EmpleadosNiveles",
                columns: new[] { "EmpleadoId", "VigenciaDesde" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmpleadosNiveles_NivelOrganizacionalId",
                schema: "kpi",
                table: "EmpleadosNiveles",
                column: "NivelOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsObjetivosOrganizacionales_KpiId_ObjetivoOrganizacionalId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsObjetivosOrganizacionales",
                columns: new[] { "KpiId", "ObjetivoOrganizacionalId", "VigenciaDesde" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KPIsObjetivosOrganizacionales_ObjetivoOrganizacionalId",
                schema: "kpi",
                table: "KPIsObjetivosOrganizacionales",
                column: "ObjetivoOrganizacionalId");

            migrationBuilder.AddForeignKey(
                name: "FK_Areas_Direcciones_DireccionId",
                schema: "kpi",
                table: "Areas",
                column: "DireccionId",
                principalSchema: "kpi",
                principalTable: "Direcciones",
                principalColumn: "DireccionId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesConsolidadas_Direcciones_DireccionId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "DireccionId",
                principalSchema: "kpi",
                principalTable: "Direcciones",
                principalColumn: "DireccionId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesConsolidadas_Empleados_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "EmpleadoId",
                principalSchema: "kpi",
                principalTable: "Empleados",
                principalColumn: "EmpleadoId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIs_Direcciones_DireccionId",
                schema: "kpi",
                table: "KPIs",
                column: "DireccionId",
                principalSchema: "kpi",
                principalTable: "Direcciones",
                principalColumn: "DireccionId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsSujetosMedicion_Empleados_EmpleadoId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                column: "EmpleadoId",
                principalSchema: "kpi",
                principalTable: "Empleados",
                principalColumn: "EmpleadoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Empleados_EmpleadoId",
                schema: "kpi",
                table: "Usuarios",
                column: "EmpleadoId",
                principalSchema: "kpi",
                principalTable: "Empleados",
                principalColumn: "EmpleadoId");

            migrationBuilder.AddForeignKey(
                name: "FK_UsuariosAlcances_Direcciones_DireccionId",
                schema: "kpi",
                table: "UsuariosAlcances",
                column: "DireccionId",
                principalSchema: "kpi",
                principalTable: "Direcciones",
                principalColumn: "DireccionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Areas_Direcciones_DireccionId",
                schema: "kpi",
                table: "Areas");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesConsolidadas_Direcciones_DireccionId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropForeignKey(
                name: "FK_EvaluacionesConsolidadas_Empleados_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIs_Direcciones_DireccionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropForeignKey(
                name: "FK_KPIsSujetosMedicion_Empleados_EmpleadoId",
                schema: "kpi",
                table: "KPIsSujetosMedicion");

            migrationBuilder.DropForeignKey(
                name: "FK_Usuarios_Empleados_EmpleadoId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropForeignKey(
                name: "FK_UsuariosAlcances_Direcciones_DireccionId",
                schema: "kpi",
                table: "UsuariosAlcances");

            migrationBuilder.DropTable(
                name: "EmpleadosNiveles",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "KPIsObjetivosOrganizacionales",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Empleados",
                schema: "kpi");

            migrationBuilder.DropTable(
                name: "Direcciones",
                schema: "kpi");

            migrationBuilder.DropCheckConstraint(
                name: "CK_UsuariosAlcances_Nivel",
                schema: "kpi",
                table: "UsuariosAlcances");

            migrationBuilder.DropIndex(
                name: "IX_Usuarios_EmpleadoId",
                schema: "kpi",
                table: "Usuarios");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PerfilesEvaluacion_TipoNivel",
                schema: "kpi",
                table: "PerfilesEvaluacion");

            migrationBuilder.DropIndex(
                name: "IX_ObjetivosOrganizacionales_Codigo",
                schema: "kpi",
                table: "ObjetivosOrganizacionales");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ObjetivosOrganizacionales_Vigencia",
                schema: "kpi",
                table: "ObjetivosOrganizacionales");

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

            migrationBuilder.DropIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropCheckConstraint(
                name: "CK_EvaluacionesConsolidadas_Sujeto",
                schema: "kpi",
                table: "EvaluacionesConsolidadas");

            migrationBuilder.DropColumn(
                name: "Ambito",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.DropColumn(
                name: "DireccionId",
                schema: "kpi",
                table: "KPIs");

            migrationBuilder.RenameColumn(
                name: "DireccionId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "GerenciaId");

            migrationBuilder.RenameIndex(
                name: "IX_UsuariosAlcances_UsuarioId_Nivel_DireccionId_AreaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "IX_UsuariosAlcances_UsuarioId_Nivel_GerenciaId_AreaId");

            migrationBuilder.RenameIndex(
                name: "IX_UsuariosAlcances_DireccionId",
                schema: "kpi",
                table: "UsuariosAlcances",
                newName: "IX_UsuariosAlcances_GerenciaId");

            migrationBuilder.RenameColumn(
                name: "EmpleadoId",
                schema: "kpi",
                table: "Usuarios",
                newName: "AreaId");

            migrationBuilder.RenameColumn(
                name: "EmpleadoId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                newName: "UsuarioId");

            migrationBuilder.RenameIndex(
                name: "IX_KPIsSujetosMedicion_EmpleadoId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                newName: "IX_KPIsSujetosMedicion_UsuarioId");

            migrationBuilder.RenameColumn(
                name: "EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "UsuarioId");

            migrationBuilder.RenameColumn(
                name: "DireccionId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "GerenciaId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesConsolidadas_EmpleadoId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "IX_EvaluacionesConsolidadas_UsuarioId");

            migrationBuilder.RenameIndex(
                name: "IX_EvaluacionesConsolidadas_DireccionId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                newName: "IX_EvaluacionesConsolidadas_GerenciaId");

            migrationBuilder.RenameColumn(
                name: "DireccionId",
                schema: "kpi",
                table: "Areas",
                newName: "GerenciaId");

            migrationBuilder.RenameIndex(
                name: "IX_Areas_DireccionId_Codigo",
                schema: "kpi",
                table: "Areas",
                newName: "IX_Areas_GerenciaId_Codigo");

            migrationBuilder.AddColumn<int>(
                name: "GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "varbinary(max)",
                nullable: false,
                defaultValue: Array.Empty<byte>());

            migrationBuilder.AlterColumn<string>(
                name: "Nombre",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(250)",
                oldMaxLength: 250);

            migrationBuilder.AlterColumn<string>(
                name: "Descripcion",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1500)",
                oldMaxLength: 1500,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Codigo",
                schema: "kpi",
                table: "ObjetivosOrganizacionales",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<int>(
                name: "AreaId",
                schema: "kpi",
                table: "KPIs",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Gerencias",
                schema: "kpi",
                columns: table => new
                {
                    GerenciaId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaModificacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    UsuarioModificacion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gerencias", x => x.GerenciaId);
                });

            migrationBuilder.CreateTable(
                name: "UsuariosNiveles",
                schema: "kpi",
                columns: table => new
                {
                    UsuarioNivelId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NivelOrganizacionalId = table.Column<int>(type: "int", nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UsuarioCreacion = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VigenciaDesde = table.Column<DateOnly>(type: "date", nullable: false),
                    VigenciaHasta = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuariosNiveles", x => x.UsuarioNivelId);
                    table.ForeignKey(
                        name: "FK_UsuariosNiveles_NivelesOrganizacionales_NivelOrganizacionalId",
                        column: x => x.NivelOrganizacionalId,
                        principalSchema: "kpi",
                        principalTable: "NivelesOrganizacionales",
                        principalColumn: "NivelOrganizacionalId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UsuariosNiveles_Usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "kpi",
                        principalTable: "Usuarios",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_UsuariosAlcances_Nivel",
                schema: "kpi",
                table: "UsuariosAlcances",
                sql: "(\r\n    ([Nivel] = 'Gerencia'\r\n     AND [AreaId] IS NULL)\r\n    OR\r\n    ([Nivel] = 'Area'\r\n     AND [AreaId] IS NOT NULL)\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_AreaId",
                schema: "kpi",
                table: "Usuarios",
                column: "AreaId");

            migrationBuilder.CreateIndex(
                name: "IX_Usuarios_GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                column: "GerenciaId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PerfilesEvaluacion_TipoNivel",
                schema: "kpi",
                table: "PerfilesEvaluacion",
                sql: "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [NivelOrganizacionalId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [NivelOrganizacionalId] IS NOT NULL)\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_KPIsSujetosMedicion_KpiId_TipoSujeto_AreaId_UsuarioId_VigenciaDesde",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                columns: new[] { "KpiId", "TipoSujeto", "AreaId", "UsuarioId", "VigenciaDesde" },
                unique: true,
                filter: "[UsuarioId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KPIsSujetosMedicion_Tipo",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                sql: "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [UsuarioId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [UsuarioId] IS NOT NULL)\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_KPIs_AreaId_Codigo",
                schema: "kpi",
                table: "KPIs",
                columns: new[] { "AreaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionesConsolidadas_PerfilEvaluacionId_PeriodoId_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                columns: new[] { "PerfilEvaluacionId", "PeriodoId", "UsuarioId" },
                unique: true,
                filter: "[TipoSujeto] = 'Usuario' AND [UsuarioId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_EvaluacionesConsolidadas_Sujeto",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                sql: "(\r\n    ([TipoSujeto] = 'Area'\r\n    AND [AreaId] IS NOT NULL\r\n    AND [UsuarioId] IS NULL\r\n    AND [NivelOrganizacionalId] IS NULL)\r\n    OR\r\n    ([TipoSujeto] = 'Usuario'\r\n    AND [UsuarioId] IS NOT NULL\r\n    AND [NivelOrganizacionalId] IS NOT NULL)\r\n)");

            migrationBuilder.CreateIndex(
                name: "IX_Gerencias_Codigo",
                schema: "kpi",
                table: "Gerencias",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosNiveles_NivelOrganizacionalId",
                schema: "kpi",
                table: "UsuariosNiveles",
                column: "NivelOrganizacionalId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuariosNiveles_UsuarioId",
                schema: "kpi",
                table: "UsuariosNiveles",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Areas_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Areas",
                column: "GerenciaId",
                principalSchema: "kpi",
                principalTable: "Gerencias",
                principalColumn: "GerenciaId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesConsolidadas_Gerencias_GerenciaId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "GerenciaId",
                principalSchema: "kpi",
                principalTable: "Gerencias",
                principalColumn: "GerenciaId");

            migrationBuilder.AddForeignKey(
                name: "FK_EvaluacionesConsolidadas_Usuarios_UsuarioId",
                schema: "kpi",
                table: "EvaluacionesConsolidadas",
                column: "UsuarioId",
                principalSchema: "kpi",
                principalTable: "Usuarios",
                principalColumn: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_KPIsSujetosMedicion_Usuarios_UsuarioId",
                schema: "kpi",
                table: "KPIsSujetosMedicion",
                column: "UsuarioId",
                principalSchema: "kpi",
                principalTable: "Usuarios",
                principalColumn: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Areas_AreaId",
                schema: "kpi",
                table: "Usuarios",
                column: "AreaId",
                principalSchema: "kpi",
                principalTable: "Areas",
                principalColumn: "AreaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Usuarios_Gerencias_GerenciaId",
                schema: "kpi",
                table: "Usuarios",
                column: "GerenciaId",
                principalSchema: "kpi",
                principalTable: "Gerencias",
                principalColumn: "GerenciaId");

            migrationBuilder.AddForeignKey(
                name: "FK_UsuariosAlcances_Gerencias_GerenciaId",
                schema: "kpi",
                table: "UsuariosAlcances",
                column: "GerenciaId",
                principalSchema: "kpi",
                principalTable: "Gerencias",
                principalColumn: "GerenciaId");
        }
    }
}
