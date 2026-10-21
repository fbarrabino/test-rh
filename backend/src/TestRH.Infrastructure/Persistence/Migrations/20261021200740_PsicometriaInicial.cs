using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PsicometriaInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "psicometria");

            migrationBuilder.CreateTable(
                name: "Bateria",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PuestoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bateria", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConsentimientoInformado",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatoId = table.Column<Guid>(type: "uuid", nullable: false),
                    VersionTexto = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AceptaTratamientoDatos = table.Column<bool>(type: "boolean", nullable: false),
                    AceptaUsoIA = table.Column<bool>(type: "boolean", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsentimientoInformado", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Instrumento",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    TipoCorreccion = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Activo = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Instrumento", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Postulacion",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PuestoId = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatoId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReclutadorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    FechaAlta = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Postulacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Evaluacion",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PostulacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BateriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    FechaAsignacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaInicio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FechaEnvio = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FechaCorreccion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evaluacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Evaluacion_Bateria_BateriaId",
                        column: x => x.BateriaId,
                        principalSchema: "psicometria",
                        principalTable: "Bateria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BateriaInstrumento",
                schema: "psicometria",
                columns: table => new
                {
                    BateriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BateriaInstrumento", x => new { x.BateriaId, x.InstrumentoId });
                    table.ForeignKey(
                        name: "FK_BateriaInstrumento_Bateria_BateriaId",
                        column: x => x.BateriaId,
                        principalSchema: "psicometria",
                        principalTable: "Bateria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BateriaInstrumento_Instrumento_InstrumentoId",
                        column: x => x.InstrumentoId,
                        principalSchema: "psicometria",
                        principalTable: "Instrumento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Dimension",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Codigo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dimension", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dimension_Instrumento_InstrumentoId",
                        column: x => x.InstrumentoId,
                        principalSchema: "psicometria",
                        principalTable: "Instrumento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Item",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Enunciado = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    EsDeseabilidadSocial = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Item", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Item_Instrumento_InstrumentoId",
                        column: x => x.InstrumentoId,
                        principalSchema: "psicometria",
                        principalTable: "Instrumento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UmbralValidez",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmbralValidez", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UmbralValidez_Instrumento_InstrumentoId",
                        column: x => x.InstrumentoId,
                        principalSchema: "psicometria",
                        principalTable: "Instrumento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EvaluacionInstrumento",
                schema: "psicometria",
                columns: table => new
                {
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvaluacionInstrumento", x => new { x.EvaluacionId, x.InstrumentoId });
                    table.ForeignKey(
                        name: "FK_EvaluacionInstrumento_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_EvaluacionInstrumento_Instrumento_InstrumentoId",
                        column: x => x.InstrumentoId,
                        principalSchema: "psicometria",
                        principalTable: "Instrumento",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Puntaje",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstrumentoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nivel = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    DimensionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ValorBruto = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Percentil = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    FechaCalculo = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Puntaje", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Puntaje_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Baremo",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DimensionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PuntajeDesde = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    PuntajeHasta = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Percentil = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Descriptor = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Baremo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Baremo_Dimension_DimensionId",
                        column: x => x.DimensionId,
                        principalSchema: "psicometria",
                        principalTable: "Dimension",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ClaveCorreccion",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    DimensionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Peso = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    Invertido = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClaveCorreccion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClaveCorreccion_Dimension_DimensionId",
                        column: x => x.DimensionId,
                        principalSchema: "psicometria",
                        principalTable: "Dimension",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClaveCorreccion_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "psicometria",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OpcionRespuesta",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Texto = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpcionRespuesta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OpcionRespuesta_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "psicometria",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Respuesta",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpcionRespuestaId = table.Column<Guid>(type: "uuid", nullable: true),
                    LatenciaMs = table.Column<int>(type: "integer", nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaModificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Respuesta", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Respuesta_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Respuesta_Item_ItemId",
                        column: x => x.ItemId,
                        principalSchema: "psicometria",
                        principalTable: "Item",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Respuesta_OpcionRespuesta_OpcionRespuestaId",
                        column: x => x.OpcionRespuestaId,
                        principalSchema: "psicometria",
                        principalTable: "OpcionRespuesta",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Bateria",
                columns: new[] { "Id", "Activa", "Nombre", "PuestoId" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000090"), true, "Batería Inicial de Competencias (Ficticia)", new Guid("8b2d5f0e-2a4b-4c8e-9f10-000000000100") });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Instrumento",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre", "TipoCorreccion", "Version" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), true, "CPS-FICT", "Cuestionario Ficticio de Competencias Laborales", "SUMA_SIMPLE", 1 });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "BateriaInstrumento",
                columns: new[] { "BateriaId", "InstrumentoId", "Orden" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000090"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 1 });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Dimension",
                columns: new[] { "Id", "Codigo", "InstrumentoId", "Nombre" },
                values: new object[,]
                {
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), "TRAB_EQUIPO", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), "Trabajo en equipo y colaboración" },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), "ORIENT_RES", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), "Orientación a resultados y planificación" }
                });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Item",
                columns: new[] { "Id", "Enunciado", "EsDeseabilidadSocial", "InstrumentoId", "Orden" },
                values: new object[,]
                {
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), "Cuando surge un imprevisto en el equipo, comparto información de inmediato para coordinar la solución.", false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 1 },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), "Prefiero escuchar los puntos de vista de mis compañeros antes de cerrar una propuesta técnica.", false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 2 },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), "Organizo mis tareas semanales con prioridades claras y verifico el avance de cada entregable.", false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 3 },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), "Me cuesta sostener el seguimiento de un objetivo cuando aparecen varias tareas en simultáneo.", false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 4 }
                });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Baremo",
                columns: new[] { "Id", "Descriptor", "DimensionId", "Percentil", "PuntajeDesde", "PuntajeHasta" },
                values: new object[,]
                {
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000301"), "En desarrollo", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), 25m, 2m, 4m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000302"), "Esperado para el rol", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), 60m, 5m, 6m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000303"), "Destacado", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), 90m, 7m, 8m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000304"), "En desarrollo", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), 25m, 2m, 4m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000305"), "Esperado para el rol", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), 60m, 5m, 6m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000306"), "Destacado", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), 90m, 7m, 8m }
                });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "ClaveCorreccion",
                columns: new[] { "Id", "DimensionId", "Invertido", "ItemId", "Peso" },
                values: new object[,]
                {
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000201"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000202"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000011"), false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000203"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), false, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000204"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000012"), true, new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), 1m }
                });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "OpcionRespuesta",
                columns: new[] { "Id", "ItemId", "Orden", "Texto", "Valor" },
                values: new object[,]
                {
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000111"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), 1, "En desacuerdo", 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000112"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), 2, "Parcialmente en desacuerdo", 2m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000113"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), 3, "Parcialmente de acuerdo", 3m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000114"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000021"), 4, "Totalmente de acuerdo", 4m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000121"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), 1, "En desacuerdo", 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000122"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), 2, "Parcialmente en desacuerdo", 2m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000123"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), 3, "Parcialmente de acuerdo", 3m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000124"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000022"), 4, "Totalmente de acuerdo", 4m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000131"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), 1, "En desacuerdo", 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000132"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), 2, "Parcialmente en desacuerdo", 2m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000133"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), 3, "Parcialmente de acuerdo", 3m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000134"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000023"), 4, "Totalmente de acuerdo", 4m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000141"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), 1, "En desacuerdo", 1m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000142"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), 2, "Parcialmente en desacuerdo", 2m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000143"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), 3, "Parcialmente de acuerdo", 3m },
                    { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000144"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000024"), 4, "Totalmente de acuerdo", 4m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Baremo_DimensionId",
                schema: "psicometria",
                table: "Baremo",
                column: "DimensionId");

            migrationBuilder.CreateIndex(
                name: "IX_BateriaInstrumento_InstrumentoId",
                schema: "psicometria",
                table: "BateriaInstrumento",
                column: "InstrumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaveCorreccion_DimensionId",
                schema: "psicometria",
                table: "ClaveCorreccion",
                column: "DimensionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClaveCorreccion_ItemId",
                schema: "psicometria",
                table: "ClaveCorreccion",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsentimientoInformado_CandidatoId",
                schema: "gestion",
                table: "ConsentimientoInformado",
                column: "CandidatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Dimension_InstrumentoId_Codigo",
                schema: "psicometria",
                table: "Dimension",
                columns: new[] { "InstrumentoId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Evaluacion_BateriaId",
                schema: "psicometria",
                table: "Evaluacion",
                column: "BateriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluacion_PostulacionId",
                schema: "psicometria",
                table: "Evaluacion",
                column: "PostulacionId");

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionInstrumento_InstrumentoId",
                schema: "psicometria",
                table: "EvaluacionInstrumento",
                column: "InstrumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_Instrumento_Codigo_Version",
                schema: "psicometria",
                table: "Instrumento",
                columns: new[] { "Codigo", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Item_InstrumentoId_Orden",
                schema: "psicometria",
                table: "Item",
                columns: new[] { "InstrumentoId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OpcionRespuesta_ItemId_Orden",
                schema: "psicometria",
                table: "OpcionRespuesta",
                columns: new[] { "ItemId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_CandidatoId",
                schema: "gestion",
                table: "Postulacion",
                column: "CandidatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_PuestoId_CandidatoId",
                schema: "gestion",
                table: "Postulacion",
                columns: new[] { "PuestoId", "CandidatoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Puntaje_EvaluacionId",
                schema: "psicometria",
                table: "Puntaje",
                column: "EvaluacionId");

            migrationBuilder.CreateIndex(
                name: "IX_Respuesta_EvaluacionId_ItemId",
                schema: "psicometria",
                table: "Respuesta",
                columns: new[] { "EvaluacionId", "ItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Respuesta_ItemId",
                schema: "psicometria",
                table: "Respuesta",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_Respuesta_OpcionRespuestaId",
                schema: "psicometria",
                table: "Respuesta",
                column: "OpcionRespuestaId");

            migrationBuilder.CreateIndex(
                name: "IX_UmbralValidez_InstrumentoId",
                schema: "psicometria",
                table: "UmbralValidez",
                column: "InstrumentoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Baremo",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "BateriaInstrumento",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "ClaveCorreccion",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "ConsentimientoInformado",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "EvaluacionInstrumento",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Postulacion",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Puntaje",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Respuesta",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "UmbralValidez",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Dimension",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Evaluacion",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "OpcionRespuesta",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Bateria",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Item",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Instrumento",
                schema: "psicometria");
        }
    }
}
