using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AppRoles = TestRH.Domain.Roles;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;
using TestRH.Domain.IA;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Identity;

namespace TestRH.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    private const string Gestion = "gestion";
    private const string Psicometria = "psicometria";
    private const string IA = "ia";
    private const string Auditoria = "auditoria";

    private static readonly Guid EmpresaCatalogoGeneralId = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000401");

    internal bool EnUnidadDeTrabajo { get; set; }

    // Esquema gestion
    public DbSet<Empresa> Empresas => Set<Empresa>();
    public DbSet<Reclutador> Reclutadores => Set<Reclutador>();
    public DbSet<InvitacionReclutador> InvitacionesReclutador => Set<InvitacionReclutador>();
    public DbSet<Puesto> Puestos => Set<Puesto>();
    public DbSet<PuestoDimension> PuestosDimensiones => Set<PuestoDimension>();
    public DbSet<Candidato> Candidatos => Set<Candidato>();
    public DbSet<Postulacion> Postulaciones => Set<Postulacion>();
    public DbSet<ConsentimientoInformado> Consentimientos => Set<ConsentimientoInformado>();
    public DbSet<SolicitudDerechos> SolicitudesDerechos => Set<SolicitudDerechos>();
    public DbSet<Reunion> Reuniones => Set<Reunion>();
    public DbSet<ReunionParticipante> ReunionesParticipantes => Set<ReunionParticipante>();

    // Esquema psicometria (sin columnas de identificación - ADR 0001)
    public DbSet<Instrumento> Instrumentos => Set<Instrumento>();
    public DbSet<Dimension> Dimensiones => Set<Dimension>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<OpcionRespuesta> OpcionesRespuesta => Set<OpcionRespuesta>();
    public DbSet<ClaveCorreccion> ClavesCorreccion => Set<ClaveCorreccion>();
    public DbSet<Baremo> Baremos => Set<Baremo>();
    public DbSet<UmbralValidez> UmbralesValidez => Set<UmbralValidez>();
    public DbSet<Bateria> Baterias => Set<Bateria>();
    public DbSet<BateriaInstrumento> BateriasInstrumentos => Set<BateriaInstrumento>();
    public DbSet<Evaluacion> Evaluaciones => Set<Evaluacion>();
    public DbSet<EvaluacionInstrumento> EvaluacionesInstrumentos => Set<EvaluacionInstrumento>();
    public DbSet<Respuesta> Respuestas => Set<Respuesta>();
    public DbSet<Puntaje> Puntajes => Set<Puntaje>();
    public DbSet<ResultadoValidez> ResultadosValidez => Set<ResultadoValidez>();

    // Esquema ia (solo datos anonimizados y metadatos - ADR 0007)
    public DbSet<InformeIA> InformesIA => Set<InformeIA>();
    public DbSet<SolicitudIA> SolicitudesIA => Set<SolicitudIA>();
    public DbSet<ReporteDevolutivo> ReportesDevolutivos => Set<ReporteDevolutivo>();

    // Esquema auditoria (bitácora de solo inserción - RF-13)
    public DbSet<BitacoraAuditoria> BitacorasAuditoria => Set<BitacoraAuditoria>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identidad en el esquema gestion, nunca en psicometria (ADR 0001).
        builder.Entity<Usuario>().ToTable("Usuario", Gestion);
        builder.Entity<Usuario>().HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
        builder.Entity<IdentityRole<Guid>>().ToTable("Rol", Gestion);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UsuarioRol", Gestion);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UsuarioClaim", Gestion);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UsuarioLogin", Gestion);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UsuarioToken", Gestion);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RolClaim", Gestion);

        builder.Entity<IdentityRole<Guid>>().HasData(
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000001", AppRoles.Administrador),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000002", AppRoles.Empresa),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000003", AppRoles.Reclutador),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000004", AppRoles.Candidato));

        builder.Entity<Empresa>(e =>
        {
            e.ToTable("Empresa", Gestion);
            e.HasKey(x => x.Id);
            e.Property(x => x.RazonSocial).HasMaxLength(200);
            e.Property(x => x.Cuit).HasMaxLength(15);
            e.HasIndex(x => x.Cuit).IsUnique();
            e.HasIndex(x => x.UsuarioId).IsUnique();
            e.HasQueryFilter(x => x.Id != EmpresaCatalogoGeneralId);
            e.HasOne<Usuario>().WithOne().HasForeignKey<Empresa>(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reclutador>(e =>
        {
            e.ToTable("Reclutador", Gestion);
            e.HasKey(r => r.Id);
            e.Property(r => r.Nombre).HasMaxLength(100);
            e.Property(r => r.Apellido).HasMaxLength(100);
            e.HasIndex(r => r.UsuarioId).IsUnique();
            e.Property(r => r.RolEnEmpresa).HasMaxLength(30).HasDefaultValue(TestRH.Domain.RolesEnEmpresa.Reclutador);
            e.HasIndex(r => r.EmpresaId);
            e.HasOne<Usuario>().WithOne().HasForeignKey<Reclutador>(r => r.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Empresa>().WithMany().HasForeignKey(r => r.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InvitacionReclutador>(i =>
        {
            i.ToTable("InvitacionReclutador", Gestion);
            i.HasKey(x => x.Id);
            i.Property(x => x.Email).HasMaxLength(256);
            i.Property(x => x.NombreSugerido).HasMaxLength(100);
            i.Property(x => x.ApellidoSugerido).HasMaxLength(100);
            i.Property(x => x.Codigo).HasMaxLength(40);
            i.Property(x => x.RolEnEmpresa).HasMaxLength(30).HasDefaultValue(TestRH.Domain.RolesEnEmpresa.Reclutador);
            i.Property(x => x.Estado).HasMaxLength(20);
            i.HasIndex(x => x.Codigo).IsUnique();
            i.HasIndex(x => new { x.EmpresaId, x.Email });
            i.HasOne<Empresa>().WithMany().HasForeignKey(x => x.EmpresaId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Puesto>(e =>
        {
            e.ToTable("Puesto", Gestion);
            e.HasKey(p => p.Id);
            e.Property(p => p.Titulo).HasMaxLength(200);
            e.Property(p => p.Descripcion).HasMaxLength(2000);
            e.HasIndex(p => p.EmpresaId);
            e.HasQueryFilter(p => p.Id != Bateria.PuestoGeneralId); // fila técnica de la FK de Bateria: invisible para la aplicación
            e.HasOne<Empresa>().WithMany().HasForeignKey(p => p.EmpresaId).OnDelete(DeleteBehavior.Restrict);

            e.HasMany(p => p.Dimensiones)
                .WithOne()
                .HasForeignKey(d => d.PuestoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(p => p.Dimensiones).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<PuestoDimension>(e =>
        {
            // ADR 0002: se vincula por código (sin FK a psicometria.Dimension) para sobrevivir a nuevas versiones del instrumento.
            e.ToTable("PuestoDimension", Gestion);
            e.HasKey(d => new { d.PuestoId, d.InstrumentoCodigo, d.DimensionCodigo });
            e.Property(d => d.InstrumentoCodigo).HasMaxLength(40);
            e.Property(d => d.DimensionCodigo).HasMaxLength(40);
            e.Property(d => d.ValorMin).HasPrecision(10, 2);
            e.Property(d => d.ValorMax).HasPrecision(10, 2);
        });

        builder.Entity<Candidato>(e =>
        {
            e.ToTable("Candidato", Gestion);
            e.HasKey(c => c.Id);
            e.Property(c => c.Nombre).HasMaxLength(100);
            e.Property(c => c.Apellido).HasMaxLength(100);
            e.Property(c => c.TipoDocumento).HasMaxLength(20);
            e.Property(c => c.NumeroDocumento).HasMaxLength(20);
            e.Property(c => c.Telefono).HasMaxLength(30);
            e.HasIndex(c => c.UsuarioId).IsUnique();
            e.HasIndex(c => new { c.TipoDocumento, c.NumeroDocumento }).IsUnique();
            e.HasOne<Usuario>().WithOne().HasForeignKey<Candidato>(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Postulacion>(e =>
        {
            e.ToTable("Postulacion", Gestion);
            e.HasKey(p => p.Id);
            e.Property(p => p.Estado).HasMaxLength(40);
            e.HasIndex(p => new { p.PuestoId, p.CandidatoId }).IsUnique();
            e.HasIndex(p => p.PuestoId);
            e.HasIndex(p => p.CandidatoId);
            e.HasIndex(p => p.ReclutadorId);
            e.HasIndex(p => p.Estado);
            e.HasIndex(p => new { p.PuestoId, p.Estado }); // tablero: postulaciones por puesto y estado (RF-14, RNF-03)
            e.HasOne<Candidato>().WithMany().HasForeignKey(p => p.CandidatoId).OnDelete(DeleteBehavior.Restrict);
            // Sin FK a Puesto ni a Reclutador: el flujo "sin puesto" usa PuestoGeneralId y, en el autodesbloqueo, el usuario del candidato como ReclutadorId.
        });

        builder.Entity<ConsentimientoInformado>(e =>
        {
            e.ToTable("ConsentimientoInformado", Gestion);
            e.HasKey(c => c.Id);
            e.Property(c => c.VersionTexto).HasMaxLength(20);
            e.HasIndex(c => c.CandidatoId);
            e.HasOne<Candidato>().WithMany().HasForeignKey(c => c.CandidatoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SolicitudDerechos>(e =>
        {
            e.ToTable("SolicitudDerechos", Gestion);
            e.HasKey(s => s.Id);
            e.Property(s => s.Tipo).HasMaxLength(30);
            e.Property(s => s.Estado).HasMaxLength(30);
            e.Property(s => s.Observaciones).HasMaxLength(1000);
            e.HasIndex(s => s.CandidatoId);
            e.HasIndex(s => s.Estado);
            e.HasOne<Candidato>().WithMany().HasForeignKey(s => s.CandidatoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Reunion>(e =>
        {
            e.ToTable("Reunion", Gestion);
            e.HasKey(r => r.Id);
            e.Property(r => r.Modalidad).HasMaxLength(30);
            e.Property(r => r.Estado).HasMaxLength(30);
            e.HasIndex(r => r.PostulacionId);
            e.HasIndex(r => r.FechaHora);
            e.HasOne<Postulacion>().WithMany().HasForeignKey(r => r.PostulacionId).OnDelete(DeleteBehavior.Restrict);

            e.HasMany(r => r.Participantes)
                .WithOne()
                .HasForeignKey(rp => rp.ReunionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(r => r.Participantes).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<ReunionParticipante>(e =>
        {
            e.ToTable("ReunionParticipante", Gestion);
            e.HasKey(rp => new { rp.ReunionId, rp.UsuarioId });
            e.HasOne<Usuario>().WithMany().HasForeignKey(rp => rp.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        ConfigurarPsicometria(builder);
        SembrarInstrumentoFicticio(builder);

                builder.Entity<InformeIA>(e =>
        {
            e.ToTable("InformeIA", IA);
            e.HasKey(i => i.Id);
            e.Property(i => i.ModeloVersion).HasMaxLength(100);
            e.HasIndex(i => new { i.EvaluacionId, i.FechaGeneracion });
            e.HasOne<Evaluacion>().WithMany().HasForeignKey(i => i.EvaluacionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BitacoraAuditoria>(e =>
        {
            e.ToTable("BitacoraAuditoria", Auditoria);
            e.HasKey(b => b.Id);
            e.Property(b => b.Accion).HasMaxLength(100);
            e.Property(b => b.Entidad).HasMaxLength(100);
            e.Property(b => b.Detalle).HasMaxLength(1000);
            e.HasIndex(b => b.FechaHora);
            e.HasIndex(b => b.UsuarioId);
            e.HasIndex(b => new { b.Entidad, b.FechaHora }); // consulta por entidad y rango de fechas (RF-13)
            // La bitácora sobrevive a la baja del usuario: queda sin autor, nunca se borra.
            e.HasOne<Usuario>().WithMany().HasForeignKey(b => b.UsuarioId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<SolicitudIA>(e =>
        {
            e.ToTable("SolicitudIA", IA);
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).ValueGeneratedNever(); // es el id del intento, el mismo que queda en auditoría
            e.Property(s => s.Tipo).HasMaxLength(40);
            e.Property(s => s.Resultado).HasMaxLength(40);
            e.Property(s => s.ModeloVersion).HasMaxLength(100);
            e.HasIndex(s => new { s.EvaluacionId, s.Tipo, s.FechaHora });
            e.HasIndex(s => s.FechaHora); // consulta del Administrador por rango de fechas (IA-05)
            e.HasOne<Evaluacion>().WithMany().HasForeignKey(s => s.EvaluacionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ReporteDevolutivo>(e =>
        {
            e.ToTable("ReporteDevolutivo", IA);
            e.HasKey(r => r.Id);
            e.HasIndex(r => new { r.EvaluacionId, r.FechaGeneracion });
            e.HasOne<Evaluacion>().WithMany().HasForeignKey(r => r.EvaluacionId).OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigurarPsicometria(ModelBuilder builder)
    {
        builder.Entity<Instrumento>(e =>
        {
            e.ToTable("Instrumento", Psicometria);
            e.HasKey(i => i.Id);
            e.Property(i => i.Codigo).HasMaxLength(40);
            e.Property(i => i.Nombre).HasMaxLength(200);
            e.Property(i => i.TipoCorreccion).HasMaxLength(40);
            e.HasIndex(i => new { i.Codigo, i.Version }).IsUnique();

            e.HasMany(i => i.Dimensiones)
                .WithOne()
                .HasForeignKey(d => d.InstrumentoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(i => i.Dimensiones).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(i => i.Items)
                .WithOne()
                .HasForeignKey(x => x.InstrumentoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(i => i.Items).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(i => i.Umbrales)
                .WithOne()
                .HasForeignKey(u => u.InstrumentoId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(i => i.Umbrales).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<Dimension>(e =>
        {
            e.ToTable("Dimension", Psicometria);
            e.HasKey(d => d.Id);
            e.Property(d => d.Codigo).HasMaxLength(40);
            e.Property(d => d.Nombre).HasMaxLength(150);
            e.HasIndex(d => new { d.InstrumentoId, d.Codigo }).IsUnique();

            e.HasMany(d => d.Baremos)
                .WithOne()
                .HasForeignKey(b => b.DimensionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(d => d.Baremos).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<Item>(e =>
        {
            e.ToTable("Item", Psicometria);
            e.HasKey(i => i.Id);
            e.Property(i => i.Enunciado).HasMaxLength(1000);
            e.HasIndex(i => new { i.InstrumentoId, i.Orden }).IsUnique();

            e.HasMany(i => i.Opciones)
                .WithOne()
                .HasForeignKey(o => o.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(i => i.Opciones).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(i => i.Claves)
                .WithOne()
                .HasForeignKey(c => c.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(i => i.Claves).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<OpcionRespuesta>(e =>
        {
            e.ToTable("OpcionRespuesta", Psicometria);
            e.HasKey(o => o.Id);
            e.Property(o => o.Texto).HasMaxLength(500);
            e.Property(o => o.Valor).HasPrecision(10, 2);
            e.HasIndex(o => new { o.ItemId, o.Orden }).IsUnique();
        });

        builder.Entity<ClaveCorreccion>(e =>
        {
            e.ToTable("ClaveCorreccion", Psicometria);
            e.HasKey(c => c.Id);
            e.Property(c => c.Peso).HasPrecision(10, 2);
            e.HasOne<Dimension>()
                .WithMany()
                .HasForeignKey(c => c.DimensionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Baremo>(e =>
        {
            e.ToTable("Baremo", Psicometria);
            e.HasKey(b => b.Id);
            e.Property(b => b.PuntajeDesde).HasPrecision(10, 2);
            e.Property(b => b.PuntajeHasta).HasPrecision(10, 2);
            e.Property(b => b.Percentil).HasPrecision(10, 2);
            e.Property(b => b.Descriptor).HasMaxLength(120);
        });

        builder.Entity<UmbralValidez>(e =>
        {
            e.ToTable("UmbralValidez", Psicometria);
            e.HasKey(u => u.Id);
            e.Property(u => u.Tipo).HasMaxLength(60);
            e.Property(u => u.Valor).HasPrecision(10, 2);
        });

        builder.Entity<Bateria>(e =>
        {
            e.ToTable("Bateria", Psicometria);
            e.HasKey(b => b.Id);
            e.Property(b => b.Nombre).HasMaxLength(200);
            e.HasIndex(b => b.PuestoId);
            // PuestoId es referencia lógica al esquema gestion (sin FK; se activa en INT-01). Se valida por C-2.

            e.HasMany(b => b.Instrumentos)
                .WithOne()
                .HasForeignKey(bi => bi.BateriaId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(b => b.Instrumentos).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<BateriaInstrumento>(e =>
        {
            e.ToTable("BateriaInstrumento", Psicometria);
            e.HasKey(bi => new { bi.BateriaId, bi.InstrumentoId });
            e.HasOne<Instrumento>()
                .WithMany()
                .HasForeignKey(bi => bi.InstrumentoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Evaluacion>(e =>
        {
            e.ToTable("Evaluacion", Psicometria);
            e.HasKey(ev => ev.Id);
            e.Property(ev => ev.Estado).HasMaxLength(40);
            e.HasIndex(ev => new { ev.PostulacionId, ev.Estado }); // evaluación por postulación y estado
            e.Ignore(ev => ev.EstadoActual);
            e.HasOne<Postulacion>().WithMany().HasForeignKey(ev => ev.PostulacionId).OnDelete(DeleteBehavior.Restrict);

            e.HasOne<Bateria>()
                .WithMany()
                .HasForeignKey(ev => ev.BateriaId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasMany(ev => ev.Instrumentos)
                .WithOne()
                .HasForeignKey(ei => ei.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(ev => ev.Instrumentos).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(ev => ev.Respuestas)
                .WithOne()
                .HasForeignKey(r => r.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(ev => ev.Respuestas).UsePropertyAccessMode(PropertyAccessMode.Field);

            e.HasMany(ev => ev.Puntajes)
                .WithOne()
                .HasForeignKey(p => p.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Navigation(ev => ev.Puntajes).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<EvaluacionInstrumento>(e =>
        {
            e.ToTable("EvaluacionInstrumento", Psicometria);
            e.HasKey(ei => new { ei.EvaluacionId, ei.InstrumentoId });
            e.HasOne<Instrumento>()
                .WithMany()
                .HasForeignKey(ei => ei.InstrumentoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Respuesta>(e =>
        {
            e.ToTable("Respuesta", Psicometria);
            e.HasKey(r => r.Id);
            e.HasIndex(r => new { r.EvaluacionId, r.ItemId }).IsUnique();
            e.HasOne<Item>()
                .WithMany()
                .HasForeignKey(r => r.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<OpcionRespuesta>()
                .WithMany()
                .HasForeignKey(r => r.OpcionRespuestaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Puntaje>(e =>
        {
            e.ToTable("Puntaje", Psicometria);
            e.HasKey(p => p.Id);
            e.Property(p => p.Nivel).HasMaxLength(40);
            e.Property(p => p.ValorBruto).HasPrecision(10, 2);
            e.Property(p => p.Percentil).HasPrecision(10, 2);
            e.HasIndex(p => p.EvaluacionId);
        });

        // RF-07: un resultado por detector; solo marca para revisión, nunca invalida (ADR 0006).
        builder.Entity<ResultadoValidez>(e =>
        {
            e.ToTable("ResultadoValidez", Psicometria);
            e.HasKey(r => r.Id);
            e.Property(r => r.Detector).HasMaxLength(ResultadoValidez.LargoMaximoDetector);
            e.Property(r => r.Valor).HasPrecision(10, 4);
            e.Property(r => r.Umbral).HasPrecision(10, 4);
            e.Property(r => r.Detalle).HasMaxLength(ResultadoValidez.LargoMaximoDetalle);
            e.HasIndex(r => r.EvaluacionId);
            e.HasOne<Evaluacion>()
                .WithMany()
                .HasForeignKey(r => r.EvaluacionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // Datos semilla FICTICIOS determinísticos para que el sistema arranque con un cuestionario y batería listos.
    private static void SembrarInstrumentoFicticio(ModelBuilder builder)
    {
        var instId = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000001");
        var dimEquipoId = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000011");
        var dimResultadosId = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000012");

        var item1Id = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000021");
        var item2Id = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000022");
        var item3Id = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000023");
        var item4Id = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000024");

        var batId = Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000090");

        builder.Entity<Instrumento>().HasData(
            Instrumento.Crear(
                "CPS-FICT",
                "Cuestionario Ficticio de Competencias Laborales",
                version: 1,
                TiposCorreccion.SumaSimple,
                activo: true,
                id: instId));

        builder.Entity<Dimension>().HasData(
            Dimension.Crear(instId, "TRAB_EQUIPO", "Trabajo en equipo y colaboración", dimEquipoId),
            Dimension.Crear(instId, "ORIENT_RES", "Orientación a resultados y planificación", dimResultadosId));

        builder.Entity<Item>().HasData(
            Item.Crear(instId, 1, "Cuando surge un imprevisto en el equipo, comparto información de inmediato para coordinar la solución.", false, item1Id),
            Item.Crear(instId, 2, "Prefiero escuchar los puntos de vista de mis compañeros antes de cerrar una propuesta técnica.", false, item2Id),
            Item.Crear(instId, 3, "Organizo mis tareas semanales con prioridades claras y verifico el avance de cada entregable.", false, item3Id),
            Item.Crear(instId, 4, "Me cuesta sostener el seguimiento de un objetivo cuando aparecen varias tareas en simultáneo.", false, item4Id));

        builder.Entity<OpcionRespuesta>().HasData(
            OpcionesLikert(item1Id, "7a1d5f0e-2a4b-4c8e-9f10-00000000011")
                .Concat(OpcionesLikert(item2Id, "7a1d5f0e-2a4b-4c8e-9f10-00000000012"))
                .Concat(OpcionesLikert(item3Id, "7a1d5f0e-2a4b-4c8e-9f10-00000000013"))
                .Concat(OpcionesLikert(item4Id, "7a1d5f0e-2a4b-4c8e-9f10-00000000014"))
                .ToArray());

        builder.Entity<ClaveCorreccion>().HasData(
            ClaveCorreccion.Crear(item1Id, dimEquipoId, 1m, invertido: false, Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000201")),
            ClaveCorreccion.Crear(item2Id, dimEquipoId, 1m, invertido: false, Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000202")),
            ClaveCorreccion.Crear(item3Id, dimResultadosId, 1m, invertido: false, Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000203")),
            ClaveCorreccion.Crear(item4Id, dimResultadosId, 1m, invertido: true, Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000204")));

        builder.Entity<Baremo>().HasData(
            Baremo.Crear(dimEquipoId, 2m, 4m, 25m, "En desarrollo", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000301")),
            Baremo.Crear(dimEquipoId, 5m, 6m, 60m, "Esperado para el rol", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000302")),
            Baremo.Crear(dimEquipoId, 7m, 8m, 90m, "Destacado", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000303")),
            Baremo.Crear(dimResultadosId, 2m, 4m, 25m, "En desarrollo", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000304")),
            Baremo.Crear(dimResultadosId, 5m, 6m, 60m, "Esperado para el rol", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000305")),
            Baremo.Crear(dimResultadosId, 7m, 8m, 90m, "Destacado", Guid.Parse("7a1d5f0e-2a4b-4c8e-9f10-000000000306")));

        // La batería general apunta a Bateria.PuestoGeneralId: con la FK activa ese puesto debe existir.
        builder.Entity<Empresa>().HasData(
            Empresa.Crear("Catálogo general (ficticia)", "30-11111111-8", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                usuarioId: null, id: EmpresaCatalogoGeneralId));
        builder.Entity<Puesto>().HasData(
            Puesto.Crear(EmpresaCatalogoGeneralId, "Puesto general (batería sin puesto específico)",
                "Marcador técnico para baterías generales.", Bateria.PuestoGeneralId));

        builder.Entity<Bateria>().HasData(
            Bateria.Crear("Batería Inicial de Competencias (Ficticia)", Bateria.PuestoGeneralId, activa: true, id: batId));

        builder.Entity<BateriaInstrumento>().HasData(
            new BateriaInstrumento(batId, instId, 1));
    }

    private static IEnumerable<OpcionRespuesta> OpcionesLikert(Guid itemId, string prefijoGuid) =>
    [
        OpcionRespuesta.Crear(itemId, 1, "En desacuerdo", 1m, Guid.Parse($"{prefijoGuid}1")),
        OpcionRespuesta.Crear(itemId, 2, "Parcialmente en desacuerdo", 2m, Guid.Parse($"{prefijoGuid}2")),
        OpcionRespuesta.Crear(itemId, 3, "Parcialmente de acuerdo", 3m, Guid.Parse($"{prefijoGuid}3")),
        OpcionRespuesta.Crear(itemId, 4, "Totalmente de acuerdo", 4m, Guid.Parse($"{prefijoGuid}4")),
    ];

    private static IdentityRole<Guid> Rol(string id, string nombre) => new()
    {
        Id = Guid.Parse(id),
        Name = nombre,
        NormalizedName = nombre.ToUpperInvariant(),
        ConcurrencyStamp = id,
    };
}
