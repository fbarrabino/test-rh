using TestRH.Application.Auth;
using TestRH.Domain;

namespace TestRH.Application.Tests;

// Datos ficticios.
public class AuthServiceTests
{
    private readonly IdentidadFalsa identidad = new();
    private readonly AuthService servicio;

    public AuthServiceTests() => servicio = new AuthService(identidad, new TokenFalso());

    private static RegistroRequest Registro(bool aceptaTerminos = true, string? rol = null) =>
        new("  Ficticia ", " Prueba  ", "  ficticia@example.com ", "Prueba123", aceptaTerminos, rol);

    [Fact]
    public async Task Registrar_sin_aceptar_terminos_falla_y_no_crea_el_usuario()
    {
        var resultado = await servicio.RegistrarAsync(Registro(aceptaTerminos: false));

        Assert.False(resultado.Exito);
        Assert.Equal([AuthService.ErrorTerminos], resultado.Errores);
        Assert.Equal(0, identidad.Registros);
    }

    [Fact]
    public async Task Registrar_crea_candidato_con_datos_recortados_y_devuelve_token()
    {
        var resultado = await servicio.RegistrarAsync(Registro());

        Assert.True(resultado.Exito);
        Assert.Equal(("ficticia@example.com", "Ficticia", "Prueba"), identidad.UltimoRegistro);
        Assert.Equal(Roles.Candidato, resultado.Respuesta!.Usuario.Rol);
        Assert.Equal($"token-{resultado.Respuesta.Usuario.Id}", resultado.Respuesta.Token);
    }

    [Fact]
    public async Task Registrar_con_rol_reclutador_crea_reclutador_y_devuelve_token()
    {
        var resultado = await servicio.RegistrarAsync(Registro(rol: " Reclutador "));

        Assert.True(resultado.Exito);
        Assert.Equal(("ficticia@example.com", "Ficticia", "Prueba"), identidad.UltimoRegistro);
        Assert.Equal(Roles.Reclutador, resultado.Respuesta!.Usuario.Rol);
        Assert.Equal("Ficticia", resultado.Respuesta.Usuario.Nombre);
    }

    [Fact]
    public async Task Registrar_con_rol_no_permitido_falla_y_no_crea_el_usuario()
    {
        var resultado = await servicio.RegistrarAsync(Registro(rol: Roles.Administrador));

        Assert.False(resultado.Exito);
        Assert.Equal([AuthService.ErrorRolNoPermitido], resultado.Errores);
        Assert.Equal(0, identidad.Registros);
    }

    [Fact]
    public async Task Registrar_propaga_los_errores_de_identidad()
    {
        identidad.ErroresAlRegistrar = ["Ya existe una cuenta con ese correo."];

        var resultado = await servicio.RegistrarAsync(Registro());

        Assert.False(resultado.Exito);
        Assert.Null(resultado.Respuesta);
        Assert.Equal(["Ya existe una cuenta con ese correo."], resultado.Errores);
    }

    [Fact]
    public async Task Login_con_credenciales_invalidas_devuelve_null()
    {
        var respuesta = await servicio.LoginAsync(new LoginRequest("ficticia@example.com", "Incorrecta1"));

        Assert.Null(respuesta);
    }

    [Fact]
    public async Task Login_valido_recorta_el_correo_y_devuelve_token_con_el_usuario()
    {
        identidad.Existente = new UsuarioDto(Guid.NewGuid(), "ficticia@example.com", Roles.Reclutador, null);

        var respuesta = await servicio.LoginAsync(new LoginRequest(" ficticia@example.com ", "Prueba123"));

        Assert.NotNull(respuesta);
        Assert.Equal(identidad.Existente, respuesta.Usuario);
        Assert.Equal($"token-{identidad.Existente.Id}", respuesta.Token);
    }

    [Fact]
    public async Task ObtenerUsuario_delega_en_identidad()
    {
        identidad.Existente = new UsuarioDto(Guid.NewGuid(), "ficticia@example.com", Roles.Candidato, "Ficticia");

        Assert.Equal(identidad.Existente, await servicio.ObtenerUsuarioAsync(identidad.Existente.Id));
        Assert.Null(await servicio.ObtenerUsuarioAsync(Guid.NewGuid()));
    }

    private sealed class IdentidadFalsa : IIdentidadService
    {
        public int Registros;
        public (string Email, string Nombre, string Apellido) UltimoRegistro;
        public IReadOnlyList<string> ErroresAlRegistrar = [];
        public UsuarioDto? Existente;

        public Task<ResultadoCreacion> RegistrarCandidatoAsync(string email, string password, string nombre, string apellido, CancellationToken ct) =>
            Crear(email, nombre, apellido, Roles.Candidato);

        public Task<ResultadoCreacion> RegistrarReclutadorAsync(string email, string password, string nombre, string apellido, CancellationToken ct) =>
            Crear(email, nombre, apellido, Roles.Reclutador);

        public Task<ResultadoCreacion> CrearCuentaConRolAsync(string email, string password, string rol, CancellationToken ct) =>
            Crear(email, "", "", rol);

        private Task<ResultadoCreacion> Crear(string email, string nombre, string apellido, string rol)
        {
            Registros++;
            UltimoRegistro = (email, nombre, apellido);
            return Task.FromResult(ErroresAlRegistrar.Count > 0
                ? new ResultadoCreacion(null, ErroresAlRegistrar)
                : new ResultadoCreacion(new UsuarioDto(Guid.NewGuid(), email, rol, nombre), []));
        }

        public Task<UsuarioDto?> ValidarCredencialesAsync(string email, string password, CancellationToken ct) =>
            Task.FromResult(Existente is not null && Existente.Email == email && password == "Prueba123" ? Existente : null);

        public Task<UsuarioDto?> ObtenerAsync(Guid usuarioId, CancellationToken ct) =>
            Task.FromResult(Existente?.Id == usuarioId ? Existente : null);
    }

    private sealed class TokenFalso : ITokenService
    {
        public TokenEmitido Emitir(UsuarioDto usuario) => new($"token-{usuario.Id}", DateTime.UtcNow.AddHours(1));
    }
}
