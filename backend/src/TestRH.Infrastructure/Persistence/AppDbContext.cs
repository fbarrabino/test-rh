using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AppRoles = TestRH.Domain.Roles;
using TestRH.Domain.Gestion;
using TestRH.Infrastructure.Identity;

namespace TestRH.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<Usuario, IdentityRole<Guid>, Guid>(options)
{
    private const string Gestion = "gestion";

    public DbSet<Candidato> Candidatos => Set<Candidato>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Identidad en el esquema gestion, nunca en psicometria (ADR 0001).
        builder.Entity<Usuario>().ToTable("Usuario", Gestion);
        builder.Entity<Usuario>().HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique(); // Email es UK en el diccionario
        builder.Entity<IdentityRole<Guid>>().ToTable("Rol", Gestion);
        builder.Entity<IdentityUserRole<Guid>>().ToTable("UsuarioRol", Gestion);
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("UsuarioClaim", Gestion);
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("UsuarioLogin", Gestion);
        builder.Entity<IdentityUserToken<Guid>>().ToTable("UsuarioToken", Gestion);
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RolClaim", Gestion);

        // Valores fijos: HasData necesita datos deterministas entre migraciones.
        builder.Entity<IdentityRole<Guid>>().HasData(
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000001", AppRoles.Administrador),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000002", AppRoles.Empresa),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000003", AppRoles.Reclutador),
            Rol("6c1d5f0e-2a4b-4c8e-9f10-000000000004", AppRoles.Candidato));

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
    }

    private static IdentityRole<Guid> Rol(string id, string nombre) => new()
    {
        Id = Guid.Parse(id),
        Name = nombre,
        NormalizedName = nombre.ToUpperInvariant(),
        ConcurrencyStamp = id,
    };
}
