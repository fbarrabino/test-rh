using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EmpresasYReclutadores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Empresa",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RazonSocial = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Cuit = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Empresa", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Empresa_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Reclutador",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Apellido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reclutador", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Reclutador_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalSchema: "gestion",
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reclutador_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_Cuit",
                schema: "gestion",
                table: "Empresa",
                column: "Cuit",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Empresa_UsuarioId",
                schema: "gestion",
                table: "Empresa",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reclutador_EmpresaId",
                schema: "gestion",
                table: "Reclutador",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_Reclutador_UsuarioId",
                schema: "gestion",
                table: "Reclutador",
                column: "UsuarioId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Reclutador",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Empresa",
                schema: "gestion");
        }
    }
}
