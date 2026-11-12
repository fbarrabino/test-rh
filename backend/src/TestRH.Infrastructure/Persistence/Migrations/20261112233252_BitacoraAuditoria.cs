using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BitacoraAuditoria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "auditoria");

            migrationBuilder.CreateTable(
                name: "BitacoraAuditoria",
                schema: "auditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Accion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Entidad = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntidadId = table.Column<Guid>(type: "uuid", nullable: false),
                    Detalle = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BitacoraAuditoria", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraAuditoria_Entidad",
                schema: "auditoria",
                table: "BitacoraAuditoria",
                column: "Entidad");

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraAuditoria_FechaHora",
                schema: "auditoria",
                table: "BitacoraAuditoria",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraAuditoria_UsuarioId",
                schema: "auditoria",
                table: "BitacoraAuditoria",
                column: "UsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BitacoraAuditoria",
                schema: "auditoria");
        }
    }
}
