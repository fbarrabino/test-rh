using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InformeIA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ia");

            migrationBuilder.CreateTable(
                name: "InformeIA",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    GuiaEntrevista = table.Column<string>(type: "text", nullable: false),
                    ModeloVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DuracionMs = table.Column<int>(type: "integer", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InformeIA", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InformeIA_EvaluacionId_FechaGeneracion",
                schema: "ia",
                table: "InformeIA",
                columns: new[] { "EvaluacionId", "FechaGeneracion" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InformeIA",
                schema: "ia");
        }
    }
}
