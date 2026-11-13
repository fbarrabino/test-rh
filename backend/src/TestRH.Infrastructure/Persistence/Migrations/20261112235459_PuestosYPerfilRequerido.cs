using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PuestosYPerfilRequerido : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Puesto",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Descripcion = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Puesto", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Puesto_Empresa_EmpresaId",
                        column: x => x.EmpresaId,
                        principalSchema: "gestion",
                        principalTable: "Empresa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PuestoDimension",
                schema: "gestion",
                columns: table => new
                {
                    PuestoId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoCodigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    DimensionCodigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ValorMin = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    ValorMax = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PuestoDimension", x => new { x.PuestoId, x.InstrumentoCodigo, x.DimensionCodigo });
                    table.ForeignKey(
                        name: "FK_PuestoDimension_Puesto_PuestoId",
                        column: x => x.PuestoId,
                        principalSchema: "gestion",
                        principalTable: "Puesto",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Puesto_EmpresaId",
                schema: "gestion",
                table: "Puesto",
                column: "EmpresaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PuestoDimension",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Puesto",
                schema: "gestion");
        }
    }
}
