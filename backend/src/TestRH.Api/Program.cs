using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
// Seguro por defecto (RNF-01): todo endpoint exige usuario autenticado salvo [AllowAnonymous] explícito.
builder.Services.AddAuthorizationBuilder()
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
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Visible para WebApplicationFactory en los tests de integración.
public partial class Program;
