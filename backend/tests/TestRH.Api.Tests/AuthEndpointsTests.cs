using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Api.Controllers;
using TestRH.Application.Auth;
using TestRH.Domain;
using TestRH.Infrastructure.Identity;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios.
public class AuthEndpointsTests : IClassFixture<TestRHFactory>
{
    private const string Password = "Prueba123";
    private readonly TestRHFactory factory;
    private readonly HttpClient client;

    public AuthEndpointsTests(TestRHFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    private static string EmailUnico() => $"ficticio-{Guid.NewGuid():N}@example.com";

    private Task<HttpResponseMessage> Registrar(string email, string password = Password, bool aceptaTerminos = true, string? rol = null) =>
        client.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Ficticia", "Prueba", email, password, aceptaTerminos, rol));

    private static async Task<string[]> Errores(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.SelectMany(e => e.Value).ToArray();

    [Fact]
    public async Task Registro_crea_un_candidato_y_devuelve_token()
    {
        var email = EmailUnico();

        var r = await Registrar(email);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(body!.Token));
        Assert.Equal(email, body.Usuario.Email);
        Assert.Equal(Roles.Candidato, body.Usuario.Rol);
        Assert.Equal("Ficticia", body.Usuario.Nombre);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Candidatos.AnyAsync(c => c.UsuarioId == body.Usuario.Id && c.Apellido == "Prueba"));
    }

    [Fact]
    public async Task Registro_de_reclutador_crea_cuenta_con_rol_reclutador_y_permite_login()
    {
        var email = EmailUnico();

        var r = await Registrar(email, rol: Roles.Reclutador);

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(Roles.Reclutador, body!.Usuario.Rol);
        Assert.Equal("Ficticia", body.Usuario.Nombre);

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginBody = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(Roles.Reclutador, loginBody!.Usuario.Rol);
        Assert.Equal("Ficticia", loginBody.Usuario.Nombre);
    }

    [Fact]
    public async Task La_contrasena_se_guarda_con_hash_y_no_en_texto_plano()
    {
        var email = EmailUnico();
        await Registrar(email);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = await db.Users.Where(u => u.Email == email).Select(u => u.PasswordHash).SingleAsync();
        Assert.False(string.IsNullOrEmpty(hash));
        Assert.DoesNotContain(Password, hash);
    }

    [Fact]
    public async Task Registro_con_correo_existente_devuelve_400_con_mensaje()
    {
        var email = EmailUnico();
        await Registrar(email);

        var r = await Registrar(email);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal([IdentityErrorDescriberEs.CorreoDuplicado], await Errores(r));
    }

    [Fact]
    public async Task Registro_sin_aceptar_terminos_devuelve_400()
    {
        var r = await Registrar(EmailUnico(), aceptaTerminos: false);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(AuthService.ErrorTerminos, await Errores(r));
    }

    [Theory]
    [InlineData("corta1A", "La contraseña debe tener al menos 8 caracteres.")]
    [InlineData("sinnumeroA", "La contraseña debe incluir al menos un número.")]
    [InlineData("sinmayuscula1", "La contraseña debe incluir al menos una mayúscula.")]
    public async Task Registro_con_contrasena_debil_devuelve_400_y_no_crea_nada(string password, string mensaje)
    {
        var email = EmailUnico();

        var r = await Registrar(email, password);

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains(mensaje, await Errores(r));
        using var scope = factory.Services.CreateScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.AnyAsync(u => u.Email == email));
    }

    [Fact]
    public async Task Registro_con_datos_faltantes_devuelve_400()
    {
        var r = await client.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("", "Prueba", "no-es-un-correo", Password, true));

        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        var errores = await Errores(r);
        Assert.Contains("El nombre es obligatorio.", errores);
        Assert.Contains("El correo no es válido.", errores);
    }

    [Fact]
    public async Task Login_valido_devuelve_token()
    {
        var email = EmailUnico();
        await Registrar(email);

        var r = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(email, body!.Usuario.Email);
        Assert.True(body.ExpiraEn > DateTime.UtcNow);
    }

    [Theory]
    [InlineData(true)]   // contraseña incorrecta
    [InlineData(false)]  // correo inexistente
    public async Task Login_invalido_devuelve_401_con_el_mismo_mensaje(bool correoExistente)
    {
        var email = EmailUnico();
        if (correoExistente) await Registrar(email);

        var r = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Incorrecta1"));

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        var problema = await r.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(AuthController.CredencialesInvalidas, problema!.Detail);
    }

    [Fact]
    public async Task Cinco_intentos_fallidos_bloquean_la_cuenta_aunque_luego_la_contrasena_sea_correcta()
    {
        var email = EmailUnico();
        await Registrar(email);
        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Incorrecta1"));

        var r = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task UsuarioActual_sin_token_devuelve_401()
    {
        var r = await client.GetAsync("/api/auth/usuario-actual");

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task UsuarioActual_con_token_invalido_devuelve_401()
    {
        using var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/auth/usuario-actual");
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "no.es.un-token");

        var r = await client.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task UsuarioActual_con_token_devuelve_el_usuario_resuelto_en_el_servidor()
    {
        var email = EmailUnico();
        var registro = await (await Registrar(email)).Content.ReadFromJsonAsync<AuthResponse>();

        using var pedido = new HttpRequestMessage(HttpMethod.Get, "/api/auth/usuario-actual");
        pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", registro!.Token);
        var r = await client.SendAsync(pedido);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var usuario = await r.Content.ReadFromJsonAsync<UsuarioDto>();
        Assert.Equal(registro.Usuario, usuario);
        Assert.NotNull(usuario!.CandidatoId);
    }

    [Fact]
    public async Task CurrentUser_resuelve_claims_por_rol_y_anonimo()
    {
        var usuarioId = Guid.NewGuid();
        var empresaId = Guid.NewGuid();
        var reclutadorId = Guid.NewGuid();
        var candidatoId = Guid.NewGuid();

        using var scope = factory.Services.CreateScope();
        var tokenService = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var tokenEmitido = tokenService.Emitir(new UsuarioDto(
            usuarioId,
            "reclutador-ficticio@example.com",
            Roles.Reclutador,
            "Ficticio",
            EmpresaId: empresaId,
            ReclutadorId: reclutadorId,
            CandidatoId: candidatoId));

        var validacion = await new Microsoft.IdentityModel.JsonWebTokens.JsonWebTokenHandler().ValidateTokenAsync(
            tokenEmitido.Token,
            new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = false,
                ValidateIssuerSigningKey = false,
                SignatureValidator = (t, _) => new Microsoft.IdentityModel.JsonWebTokens.JsonWebToken(t),
            });

        var contexto = new Microsoft.AspNetCore.Http.DefaultHttpContext
        {
            User = new System.Security.Claims.ClaimsPrincipal(validacion.ClaimsIdentity),
        };
        var accessor = new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = contexto };
        var currentUser = new TestRH.Infrastructure.Auth.CurrentUser(accessor);

        Assert.True(currentUser.EstaAutenticado);
        Assert.Equal(usuarioId, currentUser.UsuarioId);
        Assert.Equal(Roles.Reclutador, currentUser.Rol);
        Assert.Equal(empresaId, currentUser.EmpresaId);
        Assert.Equal(reclutadorId, currentUser.ReclutadorId);
        Assert.Equal(candidatoId, currentUser.CandidatoId);

        var anonimo = new TestRH.Infrastructure.Auth.CurrentUser(
            new Microsoft.AspNetCore.Http.HttpContextAccessor { HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext() });
        Assert.False(anonimo.EstaAutenticado);
        Assert.Null(anonimo.UsuarioId);
    }

    [Fact]
    public async Task AdminInicialSeeder_crea_administrador_desde_configuracion_y_permite_login()
    {
        var adminEmail = $"admin-{Guid.NewGuid():N}@example.com";
        var seeder = new TestRH.Infrastructure.Auth.AdminInicialSeeder(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(new TestRH.Infrastructure.Auth.AdminInicialOptions
            {
                Email = adminEmail,
                Password = Password,
            }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<TestRH.Infrastructure.Auth.AdminInicialSeeder>.Instance);

        await seeder.StartAsync(CancellationToken.None);

        var loginResp = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(adminEmail, Password));
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var body = await loginResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(Roles.Administrador, body!.Usuario.Rol);

        // Resembrar con una nueva contraseña debe sincronizar la clave del usuario existente.
        var nuevaClave = "Hola1234";
        var seederActualizado = new TestRH.Infrastructure.Auth.AdminInicialSeeder(
            factory.Services.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(new TestRH.Infrastructure.Auth.AdminInicialOptions
            {
                Email = adminEmail,
                Password = nuevaClave,
            }),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<TestRH.Infrastructure.Auth.AdminInicialSeeder>.Instance);
        await seederActualizado.StartAsync(CancellationToken.None);

        var loginNuevo = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(adminEmail, nuevaClave));
        Assert.Equal(HttpStatusCode.OK, loginNuevo.StatusCode);
    }

    [Fact]
    public async Task Logout_revoca_el_token_actual_y_permite_nuevo_login()
    {
        var email = EmailUnico();
        var reg = await Registrar(email);
        var auth1 = (await reg.Content.ReadFromJsonAsync<AuthResponse>())!;

        var c = factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth1.Token);

        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/usuario-actual")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/usuario-actual")).StatusCode);

        var login2 = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.OK, login2.StatusCode);
        var auth2 = (await login2.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth2.Token);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/usuario-actual")).StatusCode);
    }
}
