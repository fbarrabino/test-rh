using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.IA;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Auth;
using TestRH.Infrastructure.IA;
using TestRH.Infrastructure.Identity;
using TestRH.Infrastructure.Notificaciones;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Cadena de conexión en user-secrets o variables de entorno (RNF-10).
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(config.GetConnectionString("TestRH")));

        services.AddIdentityCore<Usuario>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.MaxFailedAccessAttempts = 5;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddErrorDescriber<IdentityErrorDescriberEs>();

        services.AddOptions<JwtOptions>()
            .Bind(config.GetSection(JwtOptions.Seccion))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IRegistroTokensRevocados, RegistroTokensRevocados>();
        services.AddHttpContextAccessor();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, IRegistroTokensRevocados>((bearer, jwt, revocados) =>
            {
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = jwt.Value.ClaveFirma(),
                    NameClaimType = JwtRegisteredClaimNames.Email,
                    RoleClaimType = JwtTokenService.ClaimRol,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ctx =>
                    {
                        var jti = ctx.Principal?.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                        if (!string.IsNullOrWhiteSpace(jti) && revocados.EstaRevocado(jti))
                            ctx.Fail("La sesión fue cerrada.");
                        return Task.CompletedTask;
                    }
                };
            });
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IIdentidadService, IdentidadService>();
        services.Configure<AdminInicialOptions>(config.GetSection(AdminInicialOptions.Seccion));
        services.AddHostedService<AdminInicialSeeder>();
        services.Configure<Persistence.DemoOptions>(config.GetSection(Persistence.DemoOptions.Seccion));
        services.AddHostedService<Persistence.DemoSeeder>();

        // Motor de corrección determinístico (Strategy + Factory Method) y repositorio de psicometría.
        services.AddSingleton<ICorrectorStrategy, CorrectorSumaSimpleStrategy>();
        services.AddSingleton<ICorrectorStrategy, CorrectorSumaPonderadaStrategy>();
        services.AddSingleton<ICorrectorStrategy, CorrectorPromedioDimensionStrategy>();
        services.AddSingleton<ICorrectorFactory, CorrectorFactory>();
        services.AddScoped<IPsicometriaRepositorio, PsicometriaRepositorio>();
        services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
        services.AddScoped<IContratoPuestos, ContratoPuestos>();
        services.AddScoped<IAuditoriaRepositorio, AuditoriaRepositorio>();
        services.AddScoped<AuditoriaService>();
        services.AddScoped<IAuditoriaRegistro>(sp => sp.GetRequiredService<AuditoriaService>());
        services.AddScoped<IGestionRepositorio, GestionRepositorio>();
        services.AddScoped<GestionService>();
        services.AddScoped<IPerfilRequeridoLectura>(sp => sp.GetRequiredService<GestionService>());
        services.AddScoped<IPostulacionLectura>(sp => sp.GetRequiredService<GestionService>());
        services.AddScoped<ICandidatoDelUsuarioLectura>(sp => sp.GetRequiredService<GestionService>());
        services.Configure<ConsentimientoOptions>(config.GetSection(ConsentimientoOptions.Seccion));
        services.AddScoped<ConsentimientoOptions>(sp => sp.GetRequiredService<IOptions<ConsentimientoOptions>>().Value);
        services.AddScoped<ConsentimientoService>();
        services.AddScoped<IConsentimientoVerificador>(sp => sp.GetRequiredService<ConsentimientoService>());
        services.AddScoped<TableroService>();
        services.AddScoped<DerechosDatosService>();
        services.Configure<SmtpOptions>(config.GetSection(SmtpOptions.Seccion));
        services.AddScoped<IObservadorReunion, NotificadorCorreoReunion>();
        services.AddScoped<IObservadorReunion, RegistradorBitacoraReunion>();
        services.AddScoped<PublicadorEventosReunion>();
        services.AddScoped<ReunionesService>();

        // Cadena de detectores de validez (Chain of Responsibility, RF-07): el orden de registro es el orden de la cadena.
        // Transitorios porque cada eslabón guarda su siguiente. Un detector nuevo es una clase y una línea más.
        services.AddTransient<IDetectorValidez, DetectorDeseabilidadSocial>();
        services.AddTransient<IDetectorValidez, DetectorLatencia>();
        services.AddTransient<IDetectorValidez, DetectorPatronMecanico>();
        services.AddTransient<IDetectorValidez, DetectorConsistenciaInterna>();
        services.AddScoped<IResultadoValidezRepositorio, ResultadoValidezRepositorio>();

        // Módulo de IA: proveedor por configuración, siempre detrás del decorador de anonimización (ADR 0007).
        services.AgregarIA(config);

        return services;
    }
}
