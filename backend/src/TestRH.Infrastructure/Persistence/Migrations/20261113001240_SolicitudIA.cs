using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SolicitudIA : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SolicitudIA",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Resultado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ModeloVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DuracionMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudIA", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_EvaluacionId_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                columns: new[] { "EvaluacionId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                column: "FechaHora");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SolicitudIA",
                schema: "ia");
        }
    }
}
