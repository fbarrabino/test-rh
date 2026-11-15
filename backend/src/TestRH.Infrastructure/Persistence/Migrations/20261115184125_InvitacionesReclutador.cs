using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvitacionesReclutador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InvitacionReclutador",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NombreSugerido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApellidoSugerido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Estado = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FechaCreacionUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaExpiracionUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaResolucionUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReclutadorIdResultante = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvitacionReclutador", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvitacionReclutador_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalSchema: "gestion",
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionReclutador_Codigo",
                schema: "gestion",
                table: "InvitacionReclutador",
                column: "Codigo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InvitacionReclutador_EmpresaId_Email",
                schema: "gestion",
                table: "InvitacionReclutador",
                columns: new[] { "EmpresaId", "Email" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InvitacionReclutador",
                schema: "gestion");
        }
    }
}
