using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Reuniones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Reunion",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PostulacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Modalidad = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reunion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reunion_Postulacion_PostulacionId",
                        column: x => x.PostulacionId,
                        principalSchema: "gestion",
                        principalTable: "Postulacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReunionParticipante",
                schema: "gestion",
                columns: table => new
                {
                    ReunionId = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReunionParticipante", x => new { x.ReunionId, x.UsuarioId });
                    table.ForeignKey(
                        name: "FK_ReunionParticipante_Reunion_ReunionId",
                        column: x => x.ReunionId,
                        principalSchema: "gestion",
                        principalTable: "Reunion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReunionParticipante_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reunion_FechaHora",
                schema: "gestion",
                table: "Reunion",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_Reunion_PostulacionId",
                schema: "gestion",
                table: "Reunion",
                column: "PostulacionId");

            migrationBuilder.CreateIndex(
                name: "IX_ReunionParticipante_UsuarioId",
                schema: "gestion",
                table: "ReunionParticipante",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReunionParticipante",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Reunion",
                schema: "gestion");
        }
    }
}
