using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRolEnEmpresaReclutador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RolEnEmpresa",
                schema: "gestion",
                table: "Reclutador",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Reclutador");

            migrationBuilder.AddColumn<string>(
                name: "RolEnEmpresa",
                schema: "gestion",
                table: "InvitacionReclutador",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Reclutador");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RolEnEmpresa",
                schema: "gestion",
                table: "Reclutador");

            migrationBuilder.DropColumn(
                name: "RolEnEmpresa",
                schema: "gestion",
                table: "InvitacionReclutador");
        }
    }
}
