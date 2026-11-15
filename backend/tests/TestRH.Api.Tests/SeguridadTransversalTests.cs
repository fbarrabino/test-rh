using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using TestRH.Api.Controllers;
using TestRH.Application.Gestion;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Gestion;
using TestRH.Domain.IA;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

/// <summary>SEG-01 (RNF-01): matriz rol × endpoint, IDOR entre empresas y entre candidatos, JWT y entradas. Datos ficticios.</summary>
public class SeguridadTransversalTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private static readonly string[] TodosLosRoles = [Roles.Administrador, Roles.Empresa, Roles.Reclutador, Roles.Candidato];

    private static string CuitUnico() =>
        Empresa.FormatearConDigitoVerificador("30", Random.Shared.Next(10_000_000, 99_999_999).ToString());

    private sealed record Endpoint(string Metodo, string Plantilla, string[]? RolesPermitidos, bool Anonimo);

    /// <summary>Inventario (SEG-01 §1) leído por reflexión: es la misma fuente que Swagger/OpenAPI.</summary>
    private static List<Endpoint> Inventario()
    {
        var lista = new List<Endpoint>();
        foreach (var tipo in typeof(AuthController).Assembly.GetTypes().Where(t => typeof(ControllerBase).IsAssignableFrom(t) && !t.IsAbstract))
        {
            var rutaBase = tipo.GetCustomAttribute<RouteAttribute>()?.Template ?? "";
            foreach (var m in tipo.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                if (m.GetCustomAttributes().OfType<HttpMethodAttribute>().FirstOrDefault() is not { } http) continue;
                var ruta = string.IsNullOrEmpty(http.Template) ? rutaBase
                    : http.Template.StartsWith("api/") ? http.Template : $"{rutaBase}/{http.Template}";
                var anonimo = m.GetCustomAttribute<AllowAnonymousAttribute>() is not null;
                // Las políticas de clase y método se combinan con AND: se intersectan los roles.
                IEnumerable<string>? permitidos = null;
                foreach (var a in m.GetCustomAttributes<AuthorizeAttribute>().Concat(tipo.GetCustomAttributes<AuthorizeAttribute>()))
                {
                    if (string.IsNullOrWhiteSpace(a.Roles)) continue;
                    var roles = a.Roles.Split(',').Select(r => r.Trim());
                    permitidos = permitidos is null ? roles : permitidos.Intersect(roles);
                }
                lista.Add(new Endpoint(http.HttpMethods.First(), ruta, permitidos?.ToArray(), anonimo));
            }
        }
        return lista;
    }

    private static HttpRequestMessage Pedido(Endpoint e)
    {
        var url = "/" + System.Text.RegularExpressions.Regex.Replace(e.Plantilla.TrimStart('/'), @"\{[^}]+\}", _ => Guid.NewGuid().ToString());
        var req = new HttpRequestMessage(new HttpMethod(e.Metodo), url);
        if (e.Metodo is "POST" or "PUT" or "PATCH") req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        return req;
    }

    [Fact]
    public async Task Matriz_sin_token_da_401_y_rol_no_permitido_da_403_en_cada_endpoint()
    {
        var fallos = new List<string>();
        var inventario = Inventario().Where(e => !e.Anonimo).ToList();
        Assert.True(inventario.Count >= 60, $"Inventario sospechosamente chico: {inventario.Count}");

        foreach (var e in inventario)
        {
            var rSin = await factory.CreateClient().SendAsync(Pedido(e));
            if (rSin.StatusCode != HttpStatusCode.Unauthorized) fallos.Add($"{e.Metodo} {e.Plantilla} sin token → {(int)rSin.StatusCode}");

            foreach (var rol in TodosLosRoles.Except(e.RolesPermitidos ?? []))
            {
                if (e.RolesPermitidos is null) break; // cualquier usuario autenticado
                var cliente = EscenarioEvaluaciones.ClienteConRol(factory, rol);
                cliente.DefaultRequestHeaders.Add("NoElevar", "1"); // la matriz verifica el rol real (D-07)
                var r = await cliente.SendAsync(Pedido(e));
                if (r.StatusCode != HttpStatusCode.Forbidden) fallos.Add($"{e.Metodo} {e.Plantilla} como {rol} → {(int)r.StatusCode}");
            }
        }
        Assert.True(fallos.Count == 0, string.Join(Environment.NewLine, fallos));
    }

    [Fact]
    public async Task Idor_una_empresa_no_ve_ni_modifica_puestos_ajenos()
    {
        var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var empA = (await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest("Empresa A Ficticia SRL", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>())!;
        var empB = (await (await admin.PostAsJsonAsync("/api/empresas", new GuardarEmpresaRequest("Empresa B Ficticia SRL", CuitUnico()))).Content.ReadFromJsonAsync<EmpresaDto>())!;
        var a = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Empresa, empresaId: empA.Id);
        var b = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Empresa, empresaId: empB.Id);

        var rPuesto = await admin.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(empA.Id, "Puesto ficticio", "Descripción ficticia"));
        Assert.True(rPuesto.StatusCode == HttpStatusCode.Created, await rPuesto.Content.ReadAsStringAsync());
        var puesto = (await rPuesto.Content.ReadFromJsonAsync<PuestoDto>())!;
        var url = $"/api/puestos/{puesto.Id}";
        Assert.Equal(HttpStatusCode.OK, (await a.GetAsync(url)).StatusCode); // el dueño sí accede

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync(url + "/perfil")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync(url, new EditarPuestoRequest("Hackeado", "x"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PatchAsJsonAsync(url + "/estado", new CambiarEstadoPuestoRequest(false))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync(url)).StatusCode);

        var listaB = await b.GetFromJsonAsync<JsonElement>("/api/puestos");
        Assert.DoesNotContain(puesto.Id.ToString(), listaB.GetRawText());

        // B tampoco crea puestos a nombre de A.
        var rCruzado = await b.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(empA.Id, "Cruzado", "x"));
        // Mass assignment: el empresaId del body se ignora; el puesto queda en la empresa del token.
        if (rCruzado.StatusCode == HttpStatusCode.Created)
            Assert.Equal(empB.Id, (await rCruzado.Content.ReadFromJsonAsync<PuestoDto>())!.EmpresaId);
        // Ni lista reclutadores ajenos ni abre la empresa de otro.
        Assert.Equal(HttpStatusCode.Forbidden, (await b.GetAsync($"/api/empresas/{empA.Id}")).StatusCode);
    }

    [Fact]
    public async Task Idor_un_candidato_no_accede_a_la_evaluacion_ni_al_reporte_de_otro()
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (clienteA, sesionA) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var (clienteB, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var evA = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesionA.Usuario);
        var baseUrl = $"/api/mis-evaluaciones/{evA.Id}";

        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.GetAsync(baseUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.PostAsJsonAsync(baseUrl + "/iniciar", new IniciarEvaluacionRequest(true, true))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.PutAsJsonAsync(baseUrl + "/respuestas", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.PostAsync(baseUrl + "/enviar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.GetAsync(baseUrl + "/reporte")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await clienteB.GetAsync(baseUrl + "/reporte/descarga")).StatusCode);

        var misB = await clienteB.GetFromJsonAsync<JsonElement>("/api/mis-evaluaciones");
        Assert.DoesNotContain(evA.Id.ToString(), misB.GetRawText());
        // El dueño sí accede: la prueba no pasa por estar todo bloqueado.
        Assert.Equal(HttpStatusCode.OK, (await clienteA.GetAsync(baseUrl)).StatusCode);
    }

    [Fact]
    public async Task Jwt_expirado_firma_alterada_y_claims_manipulados_dan_401()
    {
        var url = "/api/puestos";
        var cfg = factory.Services.GetRequiredService<IConfiguration>();
        var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(cfg["Jwt:Key"]!));
        string Emitir(SecurityKey k, DateTime expira, string rol)
        {
            var t = new JwtSecurityToken(cfg["Jwt:Issuer"], cfg["Jwt:Audience"],
                [new Claim("sub", Guid.NewGuid().ToString()), new Claim("role", rol)],
                expires: expira, signingCredentials: new SigningCredentials(k, SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(t);
        }
        async Task<HttpStatusCode> Con(string token)
        {
            var c = factory.CreateClient();
            c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return (await c.GetAsync(url)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.OK, await Con(Emitir(clave, DateTime.UtcNow.AddMinutes(5), Roles.Administrador))); // control
        Assert.Equal(HttpStatusCode.Unauthorized, await Con(Emitir(clave, DateTime.UtcNow.AddMinutes(-10), Roles.Administrador)));
        Assert.Equal(HttpStatusCode.Unauthorized, await Con(Emitir(new SymmetricSecurityKey(Encoding.UTF8.GetBytes("otra-clave-que-no-es-la-del-servidor-0123456789")), DateTime.UtcNow.AddMinutes(5), Roles.Administrador)));

        // Payload editado (rol) conservando la firma original.
        var partes = Emitir(clave, DateTime.UtcNow.AddMinutes(5), Roles.Candidato).Split('.');
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(partes[1])).Replace(Roles.Candidato, Roles.Administrador);
        Assert.Equal(HttpStatusCode.Unauthorized, await Con($"{partes[0]}.{Base64UrlEncoder.Encode(payload)}.{partes[2]}"));
        // alg=none.
        var cab = Base64UrlEncoder.Encode("{\"alg\":\"none\",\"typ\":\"JWT\"}");
        Assert.Equal(HttpStatusCode.Unauthorized, await Con($"{cab}.{partes[1]}."));
    }

    [Fact]
    public async Task Entradas_con_campos_de_mas_o_caracteres_especiales_no_escalan_privilegios_ni_rompen()
    {
        // Mass assignment: el registro público ignora/rechaza "rol": Administrador.
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/auth/registro", new
        {
            nombre = "Ficticia", apellido = "Prueba", email = $"mass-{Guid.NewGuid():N}@example.com",
            password = "Prueba123", aceptaTerminos = true, rol = Roles.Administrador, empresaId = Guid.NewGuid(),
        });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);

        // Filtros con caracteres especiales / inyección: nunca 500.
        var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        foreach (var q in new[] { "'; DROP TABLE x;--", "%27%20OR%201%3D1", "<script>alert(1)</script>", "%00", "..%2f..%2f" })
        {
            foreach (var ruta in new[] { "/api/puestos?busqueda=", "/api/candidatos?page=1&busqueda=", "/api/empresas?busqueda=", "/api/auditoria?accion=" })
                Assert.True((int)(await admin.GetAsync(ruta + q)).StatusCode < 500, $"{ruta}{q}");
        }
        // Valores fuera de rango.
        Assert.True((int)(await admin.GetAsync("/api/candidatos?page=-1&pageSize=999999999")).StatusCode < 500);
        Assert.True((int)(await admin.GetAsync("/api/candidatos?page=0&pageSize=0")).StatusCode < 500);
    }

    [Fact]
    public async Task Las_respuestas_de_psicometria_para_el_candidato_no_filtran_identidad()
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (cliente, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var ev = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesion.Usuario);

        var cuerpo = await (await cliente.GetAsync($"/api/mis-evaluaciones/{ev.Id}")).Content.ReadAsStringAsync();
        Assert.DoesNotContain(sesion.Usuario.Email, cuerpo, StringComparison.OrdinalIgnoreCase);
        foreach (var campo in new[] { "\"email\"", "\"nombre", "\"apellido\"", "\"documento", "\"numeroDocumento\"", "\"telefono\"" })
            Assert.DoesNotContain(campo, cuerpo.Replace("\"nombre\":\"Cuestionario", ""), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cors_no_autoriza_origenes_ajenos()
    {
        var req = new HttpRequestMessage(HttpMethod.Get, "/api/auth/usuario-actual");
        req.Headers.Add("Origin", "https://sitio-malicioso.example");
        var r = await factory.CreateClient().SendAsync(req);
        Assert.False(r.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Respuestas_incluyen_cabeceras_de_seguridad_y_swagger_en_desarrollo()
    {
        var r = await factory.CreateClient().GetAsync("/api/auth/usuario-actual");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", r.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("default-src 'none'; frame-ancestors 'none'",
            r.Headers.GetValues("Content-Security-Policy").Single());

        using var devFactory = factory.WithWebHostBuilder(b => b.UseEnvironment("Development"));
        using var devClient = devFactory.CreateClient();
        var openApi = await devClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApi.StatusCode);

        var swagger = await devClient.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
    }

    [Fact]
    public void Esquemas_psicometria_e_ia_no_contienen_columnas_ni_claves_de_identidad_RNF01()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var propiedadesProhibidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Email", "NormalizedEmail", "UserName", "NormalizedUserName", "PasswordHash",
            "Apellido", "Documento", "TipoDocumento", "NumeroDocumento", "Telefono",
            "UsuarioId", "CandidatoId",
        };
        var entidadesConTituloCatalogo = new HashSet<Type>
        {
            typeof(Instrumento), typeof(Dimension), typeof(Bateria),
        };
        var entidadesIdentidad = new HashSet<Type>
        {
            typeof(TestRH.Infrastructure.Identity.Usuario),
            typeof(Candidato),
            typeof(Reclutador),
            typeof(Empresa),
        };

        var entidadesAisladas = db.Model.GetEntityTypes()
            .Where(t => t.GetSchema() is "psicometria" or "ia")
            .ToList();

        Assert.Contains(entidadesAisladas, t => t.GetSchema() == "psicometria");
        Assert.Contains(entidadesAisladas, t => t.GetSchema() == "ia");

        foreach (var entidad in entidadesAisladas)
        {
            foreach (var prop in entidad.GetProperties())
            {
                Assert.False(propiedadesProhibidas.Contains(prop.Name),
                    $"La entidad {entidad.ClrType.Name} ({entidad.GetSchema()}) expone columna prohibida de identidad: {prop.Name}");

                if (!entidadesConTituloCatalogo.Contains(entidad.ClrType))
                {
                    Assert.False(string.Equals(prop.Name, "Nombre", StringComparison.OrdinalIgnoreCase),
                        $"La entidad operativa {entidad.ClrType.Name} ({entidad.GetSchema()}) no debe almacenar Nombre.");
                }
            }

            foreach (var fk in entidad.GetForeignKeys())
            {
                Assert.False(entidadesIdentidad.Contains(fk.PrincipalEntityType.ClrType),
                    $"La entidad {entidad.ClrType.Name} ({entidad.GetSchema()}) no puede tener FK hacia {fk.PrincipalEntityType.ClrType.Name}.");
            }
        }
    }
}
