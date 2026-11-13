using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IndicesPostulacion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_Estado",
                schema: "gestion",
                table: "Postulacion",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_PuestoId",
                schema: "gestion",
                table: "Postulacion",
                column: "PuestoId");

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_ReclutadorId",
                schema: "gestion",
                table: "Postulacion",
                column: "ReclutadorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Postulacion_Estado",
                schema: "gestion",
                table: "Postulacion");

            migrationBuilder.DropIndex(
                name: "IX_Postulacion_PuestoId",
                schema: "gestion",
                table: "Postulacion");

            migrationBuilder.DropIndex(
                name: "IX_Postulacion_ReclutadorId",
                schema: "gestion",
                table: "Postulacion");
        }
    }
}
