using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auth;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Identity;

namespace TestRH.Api.Tests;

// Datos ficticios. La API de tests usa el adaptador Fake: no hay red ni clave.
public class ReportesIAEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private const string Password = "Prueba123";

    private async Task<(HttpClient Cliente, AuthResponse Sesion)> ClienteConRolAsync(string rol)
    {
        var c = factory.CreateClient();
        var resp = await c.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Ficticia", "Prueba", $"{rol.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com", Password, true, rol));
        resp.EnsureSuccessStatusCode();
        var sesion = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", sesion.Token);
        return (c, sesion);
    }

    /// <summary>El registro público no crea administradores: se crea directo con Identity y se inicia sesión.</summary>
    private async Task<HttpClient> AdministradorAsync()
    {
        var email = $"admin-{Guid.NewGuid():N}@example.com";
        using (var scope = factory.Services.CreateScope())
        {
            var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
            var usuario = new Usuario { UserName = email, Email = email };
            Assert.True((await usuarios.CreateAsync(usuario, Password)).Succeeded);
            Assert.True((await usuarios.AddToRoleAsync(usuario, Roles.Administrador)).Succeeded);
        }

        var c = factory.CreateClient();
        var resp = await c.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        resp.EnsureSuccessStatusCode();
        c.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", (await resp.Content.ReadFromJsonAsync<AuthResponse>())!.Token);
        return c;
    }

    /// <summary>Un reclutador asigna un cuestionario FICTICIO de una dimensión y el candidato lo completa.</summary>
    private async Task<(HttpClient Reclutador, HttpClient Candidato, Guid EvaluacionId)> EvaluacionCorregidaAsync()
    {
        var (reclutador, _) = await ClienteConRolAsync(Roles.Reclutador);
        var (candidato, sesion) = await ClienteConRolAsync(Roles.Candidato);
        var candidatos = await reclutador.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");
        var candidatoId = candidatos!.Single(c => c.UsuarioId == sesion.Usuario.Id).Id;

        var codigo = $"RD-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        var instrumento = await (await reclutador.PostAsJsonAsync("/api/instrumentos", new GuardarInstrumentoRequest(
            codigo, "Cuestionario Ficticio", TiposCorreccion.SumaSimple, true,
            [new DimensionEntradaDto("ORG", "Organización", [new BaremoDto(0m, 1m, 30m, "Inicial"), new BaremoDto(2m, 9m, 80m, "Consolidado")])],
            [new ItemEntradaDto(1, "Planifico mis entregas.", false,
                [new OpcionEntradaDto(1, "Rara vez", 1m), new OpcionEntradaDto(2, "Frecuentemente", 2m)],
                [new ClaveEntradaDto("ORG", 1m, false)])])))
            .Content.ReadFromJsonAsync<InstrumentoDetalleDto>();
        var asignada = await (await reclutador.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, InstrumentoId: instrumento!.Id)))
            .Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>();

        var paraRendir = await (await candidato.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada!.Id}/iniciar", new IniciarEvaluacionRequest(true, true)))
            .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
        var item = paraRendir!.Items[0];
        (await candidato.PutAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[1].Id, 1200)))
            .EnsureSuccessStatusCode();
        (await candidato.PostAsync($"/api/mis-evaluaciones/{asignada.Id}/enviar", null)).EnsureSuccessStatusCode();

        return (reclutador, candidato, asignada.Id);
    }

    [Fact]
    public async Task Ciclo_completo_generar_revisar_y_que_el_candidato_lo_vea()
    {
        var (_, candidato, evaluacionId) = await EvaluacionCorregidaAsync();
        var admin = await AdministradorAsync();

        var revisionAntes = await admin.PutAsync($"/api/evaluaciones/{evaluacionId}/reporte/revision", null);
        var generar = await admin.PostAsync($"/api/evaluaciones/{evaluacionId}/reporte", null);
        var candidatoAntes = await candidato.GetFromJsonAsync<ReporteCandidatoDto>($"/api/mis-evaluaciones/{evaluacionId}/reporte");
        var revision = await admin.PutAsync($"/api/evaluaciones/{evaluacionId}/reporte/revision", null);
        var paraAdmin = await admin.GetFromJsonAsync<ReporteRevisionDto>($"/api/evaluaciones/{evaluacionId}/reporte");
        var candidatoDespues = await candidato.GetFromJsonAsync<ReporteCandidatoDto>($"/api/mis-evaluaciones/{evaluacionId}/reporte");

        Assert.Equal(HttpStatusCode.Conflict, revisionAntes.StatusCode);
        Assert.Equal(HttpStatusCode.OK, generar.StatusCode);
        var generado = (await generar.Content.ReadFromJsonAsync<ReporteRevisionDto>())!;
        Assert.Equal((EstadosInformeIA.Generado, false), (generado.Estado, generado.RevisadoPorProfesional));
        Assert.NotEmpty(generado.Contenido!.Fortalezas);
        Assert.Equal((EstadosInformeIA.Pendiente, null), (candidatoAntes!.Estado, candidatoAntes.Contenido));
        Assert.Equal(HttpStatusCode.NoContent, revision.StatusCode);
        Assert.True(paraAdmin!.RevisadoPorProfesional);
        Assert.Equal(EstadosInformeIA.Generado, candidatoDespues!.Estado);
        Assert.Equal(generado.Contenido.EstiloDeTrabajo, candidatoDespues.Contenido!.EstiloDeTrabajo);
    }

    [Fact]
    public async Task Reclutador_y_candidato_no_acceden_a_las_rutas_del_administrador()
    {
        var (reclutador, candidato, evaluacionId) = await EvaluacionCorregidaAsync();

        foreach (var cliente in new[] { reclutador, candidato })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PostAsync($"/api/evaluaciones/{evaluacionId}/reporte", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await cliente.GetAsync($"/api/evaluaciones/{evaluacionId}/reporte")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await cliente.PutAsync($"/api/evaluaciones/{evaluacionId}/reporte/revision", null)).StatusCode);
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.GetAsync($"/api/mis-evaluaciones/{evaluacionId}/reporte")).StatusCode);
    }

    [Fact]
    public async Task Otro_candidato_recibe_404_por_un_reporte_ajeno()
    {
        var (_, _, evaluacionId) = await EvaluacionCorregidaAsync();
        var (otroCandidato, _) = await ClienteConRolAsync(Roles.Candidato);

        Assert.Equal(HttpStatusCode.NotFound, (await otroCandidato.GetAsync($"/api/mis-evaluaciones/{evaluacionId}/reporte")).StatusCode);
    }

    [Fact]
    public async Task Una_evaluacion_inexistente_devuelve_404_al_administrador()
    {
        var admin = await AdministradorAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"/api/evaluaciones/{Guid.NewGuid()}/reporte", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/api/evaluaciones/{Guid.NewGuid()}/reporte")).StatusCode);
    }
}
