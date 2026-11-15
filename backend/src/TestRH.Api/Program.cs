using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Infrastructure;
using TestRH.Infrastructure.Auth;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
var origenesCors = builder.Configuration.GetSection("Cors:OrigenesPermitidos").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
{
    if (origenesCors.Length > 0)
        p.WithOrigins(origenesCors).AllowAnyHeader().AllowAnyMethod();
}));
builder.Services.AddInfrastructure(builder.Configuration);
// Seguro por defecto (RNF-01): todo endpoint exige usuario autenticado salvo [AllowAnonymous] explícito.
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(PoliticasAutorizacion.GestionEquipoEmpresa, p => p.RequireAssertion(ctx =>
        ctx.User.IsInRole(Roles.Administrador)
        || ctx.User.IsInRole(Roles.Empresa)
        || (ctx.User.IsInRole(Roles.Reclutador)
            && RolesEnEmpresa.PuedeGestionarEquipo(
                ctx.User.FindFirst(JwtTokenService.ClaimRolEnEmpresa)?.Value))))
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<InstrumentoService>();
builder.Services.AddScoped<ICatalogoInstrumentos>(sp => sp.GetRequiredService<InstrumentoService>());
builder.Services.AddScoped<ServicioValidez>();
builder.Services.AddScoped<ServicioPerfil>();
builder.Services.AddScoped<IPerfilCalculadoLectura>(sp => sp.GetRequiredService<ServicioPerfil>());
builder.Services.AddScoped<EvaluacionService>();
builder.Services.AddScoped<IEstadoEvaluacionLectura>(sp => sp.GetRequiredService<EvaluacionService>());
builder.Services.AddScoped<IAnalisisIA>(sp => ActivatorUtilities.CreateInstance<ServicioAnalisisIA>(
    sp, builder.Configuration.GetValue("IA:MaxRegeneraciones", 1)));
builder.Services.AddScoped<IConsultaSolicitudesIA, ServicioConsultaSolicitudesIA>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "TEST RH API v1"));
}
else
{
    app.UseHsts();
}

// Cabeceras defensivas (H-03 / #40). En respuestas de API agregamos CSP restrictiva; Swagger UI en Dev usa sus propios scripts.
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    ctx.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation()";
    if (!ctx.Request.Path.StartsWithSegments("/swagger"))
        ctx.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    await next();
});

app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Visible para WebApplicationFactory en los tests de integración.
public partial class Program;
