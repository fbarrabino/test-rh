using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TestRH.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "psicometria");

            migrationBuilder.EnsureSchema(
                name: "auditoria");

            migrationBuilder.EnsureSchema(
                name: "gestion");

            migrationBuilder.EnsureSchema(
                name: "ia");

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
                name: "Rol",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rol", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.Id);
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
                name: "RolClaim",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolClaim_Rol_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "gestion",
                        principalTable: "Rol",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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
                    table.ForeignKey(
                        name: "FK_BitacoraAuditoria_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "Candidato",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nombre = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Apellido = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    TipoDocumento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    NumeroDocumento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Telefono = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Anonimizado = table.Column<bool>(type: "boolean", nullable: false),
                    FechaAnonimizacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candidato", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Candidato_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "UsuarioClaim",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UsuarioClaim_Usuario_UserId",
                        column: x => x.UserId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioLogin",
                schema: "gestion",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioLogin", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_UsuarioLogin_Usuario_UserId",
                        column: x => x.UserId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioRol",
                schema: "gestion",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioRol", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Rol_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "gestion",
                        principalTable: "Rol",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UsuarioRol_Usuario_UserId",
                        column: x => x.UserId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioToken",
                schema: "gestion",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioToken", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_UsuarioToken_Usuario_UserId",
                        column: x => x.UserId,
                        principalSchema: "gestion",
                        principalTable: "Usuario",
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
                    table.ForeignKey(
                        name: "FK_ConsentimientoInformado_Candidato_CandidatoId",
                        column: x => x.CandidatoId,
                        principalSchema: "gestion",
                        principalTable: "Candidato",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                    table.ForeignKey(
                        name: "FK_Postulacion_Candidato_CandidatoId",
                        column: x => x.CandidatoId,
                        principalSchema: "gestion",
                        principalTable: "Candidato",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudDerechos",
                schema: "gestion",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CandidatoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Estado = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    FechaSolicitud = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaResolucion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Observaciones = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudDerechos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudDerechos_Candidato_CandidatoId",
                        column: x => x.CandidatoId,
                        principalSchema: "gestion",
                        principalTable: "Candidato",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                    table.ForeignKey(
                        name: "FK_Bateria_Puesto_PuestoId",
                        column: x => x.PuestoId,
                        principalSchema: "gestion",
                        principalTable: "Puesto",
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
                name: "Evaluacion",
                schema: "psicometria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PostulacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    BateriaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Estado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Autodesbloqueada = table.Column<bool>(type: "boolean", nullable: false),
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
                    table.ForeignKey(
                        name: "FK_Evaluacion_Postulacion_PostulacionId",
                        column: x => x.PostulacionId,
                        principalSchema: "gestion",
                        principalTable: "Postulacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                name: "InformeIA",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    GuiaEntrevista = table.Column<string>(type: "text", nullable: false),
                    ModeloVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DuracionMs = table.Column<int>(type: "integer", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InformeIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InformeIA_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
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
                name: "ReporteDevolutivo",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Contenido = table.Column<string>(type: "text", nullable: false),
                    FechaGeneracion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevisadoPorProfesional = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReporteDevolutivo", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReporteDevolutivo_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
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

            migrationBuilder.CreateTable(
                name: "SolicitudIA",
                schema: "ia",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EvaluacionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tipo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    FechaHora = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Resultado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ModeloVersion = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DuracionMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudIA", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudIA_Evaluacion_EvaluacionId",
                        column: x => x.EvaluacionId,
                        principalSchema: "psicometria",
                        principalTable: "Evaluacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "gestion",
                table: "Empresa",
                columns: new[] { "Id", "Activa", "Cuit", "FechaAlta", "RazonSocial", "UsuarioId" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000401"), true, "30-11111111-8", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "Catálogo general (ficticia)", null });

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "Instrumento",
                columns: new[] { "Id", "Activo", "Codigo", "Nombre", "TipoCorreccion", "Version" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), true, "CPS-FICT", "Cuestionario Ficticio de Competencias Laborales", "SUMA_SIMPLE", 1 });

            migrationBuilder.InsertData(
                schema: "gestion",
                table: "Rol",
                columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { new Guid("6c1d5f0e-2a4b-4c8e-9f10-000000000001"), "6c1d5f0e-2a4b-4c8e-9f10-000000000001", "Administrador", "ADMINISTRADOR" },
                    { new Guid("6c1d5f0e-2a4b-4c8e-9f10-000000000002"), "6c1d5f0e-2a4b-4c8e-9f10-000000000002", "Empresa", "EMPRESA" },
                    { new Guid("6c1d5f0e-2a4b-4c8e-9f10-000000000003"), "6c1d5f0e-2a4b-4c8e-9f10-000000000003", "Reclutador", "RECLUTADOR" },
                    { new Guid("6c1d5f0e-2a4b-4c8e-9f10-000000000004"), "6c1d5f0e-2a4b-4c8e-9f10-000000000004", "Candidato", "CANDIDATO" }
                });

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
                schema: "gestion",
                table: "Puesto",
                columns: new[] { "Id", "Activo", "Descripcion", "EmpresaId", "Titulo" },
                values: new object[] { new Guid("8b2d5f0e-2a4b-4c8e-9f10-000000000100"), true, "Marcador técnico para baterías generales.", new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000401"), "Puesto general (batería sin puesto específico)" });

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
                table: "Bateria",
                columns: new[] { "Id", "Activa", "Nombre", "PuestoId" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000090"), true, "Batería Inicial de Competencias (Ficticia)", new Guid("8b2d5f0e-2a4b-4c8e-9f10-000000000100") });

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

            migrationBuilder.InsertData(
                schema: "psicometria",
                table: "BateriaInstrumento",
                columns: new[] { "BateriaId", "InstrumentoId", "Orden" },
                values: new object[] { new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000090"), new Guid("7a1d5f0e-2a4b-4c8e-9f10-000000000001"), 1 });

            migrationBuilder.CreateIndex(
                name: "IX_Baremo_DimensionId",
                schema: "psicometria",
                table: "Baremo",
                column: "DimensionId");

            migrationBuilder.CreateIndex(
                name: "IX_Bateria_PuestoId",
                schema: "psicometria",
                table: "Bateria",
                column: "PuestoId");

            migrationBuilder.CreateIndex(
                name: "IX_BateriaInstrumento_InstrumentoId",
                schema: "psicometria",
                table: "BateriaInstrumento",
                column: "InstrumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraAuditoria_Entidad_FechaHora",
                schema: "auditoria",
                table: "BitacoraAuditoria",
                columns: new[] { "Entidad", "FechaHora" });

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

            migrationBuilder.CreateIndex(
                name: "IX_Candidato_TipoDocumento_NumeroDocumento",
                schema: "gestion",
                table: "Candidato",
                columns: new[] { "TipoDocumento", "NumeroDocumento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Candidato_UsuarioId",
                schema: "gestion",
                table: "Candidato",
                column: "UsuarioId",
                unique: true);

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
                name: "IX_Evaluacion_BateriaId",
                schema: "psicometria",
                table: "Evaluacion",
                column: "BateriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluacion_PostulacionId_Estado",
                schema: "psicometria",
                table: "Evaluacion",
                columns: new[] { "PostulacionId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_EvaluacionInstrumento_InstrumentoId",
                schema: "psicometria",
                table: "EvaluacionInstrumento",
                column: "InstrumentoId");

            migrationBuilder.CreateIndex(
                name: "IX_InformeIA_EvaluacionId_FechaGeneracion",
                schema: "ia",
                table: "InformeIA",
                columns: new[] { "EvaluacionId", "FechaGeneracion" });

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
                name: "IX_Postulacion_PuestoId_CandidatoId",
                schema: "gestion",
                table: "Postulacion",
                columns: new[] { "PuestoId", "CandidatoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_PuestoId_Estado",
                schema: "gestion",
                table: "Postulacion",
                columns: new[] { "PuestoId", "Estado" });

            migrationBuilder.CreateIndex(
                name: "IX_Postulacion_ReclutadorId",
                schema: "gestion",
                table: "Postulacion",
                column: "ReclutadorId");

            migrationBuilder.CreateIndex(
                name: "IX_Puesto_EmpresaId",
                schema: "gestion",
                table: "Puesto",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_Puntaje_EvaluacionId",
                schema: "psicometria",
                table: "Puntaje",
                column: "EvaluacionId");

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

            migrationBuilder.CreateIndex(
                name: "IX_ReporteDevolutivo_EvaluacionId_FechaGeneracion",
                schema: "ia",
                table: "ReporteDevolutivo",
                columns: new[] { "EvaluacionId", "FechaGeneracion" });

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
                name: "IX_ResultadoValidez_EvaluacionId",
                schema: "psicometria",
                table: "ResultadoValidez",
                column: "EvaluacionId");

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

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "gestion",
                table: "Rol",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolClaim_RoleId",
                schema: "gestion",
                table: "RolClaim",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudDerechos_CandidatoId",
                schema: "gestion",
                table: "SolicitudDerechos",
                column: "CandidatoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudDerechos_Estado",
                schema: "gestion",
                table: "SolicitudDerechos",
                column: "Estado");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_EvaluacionId_Tipo_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                columns: new[] { "EvaluacionId", "Tipo", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudIA_FechaHora",
                schema: "ia",
                table: "SolicitudIA",
                column: "FechaHora");

            migrationBuilder.CreateIndex(
                name: "IX_UmbralValidez_InstrumentoId",
                schema: "psicometria",
                table: "UmbralValidez",
                column: "InstrumentoId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "gestion",
                table: "Usuario",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "gestion",
                table: "Usuario",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioClaim_UserId",
                schema: "gestion",
                table: "UsuarioClaim",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioLogin_UserId",
                schema: "gestion",
                table: "UsuarioLogin",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UsuarioRol_RoleId",
                schema: "gestion",
                table: "UsuarioRol",
                column: "RoleId");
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
                name: "BitacoraAuditoria",
                schema: "auditoria");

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
                name: "InformeIA",
                schema: "ia");

            migrationBuilder.DropTable(
                name: "PuestoDimension",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Puntaje",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Reclutador",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "ReporteDevolutivo",
                schema: "ia");

            migrationBuilder.DropTable(
                name: "Respuesta",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "ResultadoValidez",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "ReunionParticipante",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "RolClaim",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "SolicitudDerechos",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "SolicitudIA",
                schema: "ia");

            migrationBuilder.DropTable(
                name: "UmbralValidez",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "UsuarioClaim",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "UsuarioLogin",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "UsuarioRol",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "UsuarioToken",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Dimension",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "OpcionRespuesta",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Reunion",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Evaluacion",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Rol",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Item",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Bateria",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Postulacion",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Instrumento",
                schema: "psicometria");

            migrationBuilder.DropTable(
                name: "Puesto",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Candidato",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Empresa",
                schema: "gestion");

            migrationBuilder.DropTable(
                name: "Usuario",
                schema: "gestion");
        }
    }
}
