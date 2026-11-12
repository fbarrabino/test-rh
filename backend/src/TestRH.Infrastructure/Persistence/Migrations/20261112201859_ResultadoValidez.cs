using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ResultadoValidez : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ResultadoValidez",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Detector = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    Umbral = table.Column<decimal>(type: "numeric(10,4)", precision: 10, scale: 4, nullable: false),
                    Marcado = table.Column<bool>(type: "boolean", nullable: false),
                    Detalle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResultadoValidez", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResultadoValidez_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ResultadoValidez_EvaluacionId",
                schema: "psicometria",
                table: "ResultadoValidez",
                column: "EvaluacionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ResultadoValidez",
                schema: "psicometria");
        }
    }
}
