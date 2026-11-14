using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuitarFkBateriaPuesto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bateria_Puesto_PuestoId",
                schema: "psicometria",
                table: "Bateria");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_Bateria_Puesto_PuestoId",
                schema: "psicometria",
                table: "Bateria",
                column: "PuestoId",
                principalSchema: "gestion",
                principalTable: "Puesto",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
