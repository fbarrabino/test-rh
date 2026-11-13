using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReporteDevolutivo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SolicitudIA_EvaluacionId_FechaHora",
                schema: "ia",
                table: "SolicitudIA");

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                schema: "ia",
                table: "SolicitudIA",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "InformePerfil"); // las solicitudes anteriores a IA-04 eran todas del informe

            migrationBuilder.CreateTable(
                name: "ReporteDevolutivo",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevisadoPorProfesional = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReporteDevolutivo", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_EvaluacionId_Tipo_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                columns: new[] { "EvaluacionId", "Tipo", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_ReporteDevolutivo_EvaluacionId_FechaGeneracion",
                schema: "ia",
                table: "ReporteDevolutivo",
                columns: new[] { "EvaluacionId", "FechaGeneracion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReporteDevolutivo",
                schema: "ia");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudIA_EvaluacionId_Tipo_FechaHora",
                schema: "ia",
                table: "SolicitudIA");

            migrationBuilder.DropColumn(
                name: "Tipo",
                schema: "ia",
                table: "SolicitudIA");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_EvaluacionId_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                columns: new[] { "EvaluacionId", "FechaHora" });
        }
    }
}
