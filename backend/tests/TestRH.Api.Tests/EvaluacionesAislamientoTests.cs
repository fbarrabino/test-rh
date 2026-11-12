using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;

namespace TestRH.Api.Tests;

// Datos ficticios. Aislamiento provisorio por reclutador (EVA-04) hasta que Gestión tenga empresas.
public class EvaluacionesAislamientoTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Fact]
    public async Task Un_reclutador_solo_lista_las_evaluaciones_que_asigno()
    {
        var (reclutadorA, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (reclutadorB, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (_, candidato1) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var (_, candidato2) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);

        // Un candidato por reclutador: hoy la postulación se reutiliza por (puesto fijo, candidato).
        var deA = await EscenarioEvaluaciones.AsignarAsync(reclutadorA, candidato1.Usuario.Id);
        var deB = await EscenarioEvaluaciones.AsignarAsync(reclutadorB, candidato2.Usuario.Id);

        var listaA = await reclutadorA.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        var listaB = await reclutadorB.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");

        Assert.Contains(listaA!, e => e.Id == deA.Id);
        Assert.DoesNotContain(listaA!, e => e.Id == deB.Id);
        Assert.Contains(listaB!, e => e.Id == deB.Id);
        Assert.DoesNotContain(listaB!, e => e.Id == deA.Id);
    }

    [Fact]
    public async Task Un_reclutador_sin_asignaciones_recibe_una_lista_vacia()
    {
        var (reclutadorA, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (_, sesionCandidato) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        await EscenarioEvaluaciones.AsignarAsync(reclutadorA, sesionCandidato.Usuario.Id);

        var (reclutadorNuevo, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var lista = await reclutadorNuevo.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");

        Assert.Empty(lista!);
    }

    [Fact]
    public async Task Un_reclutador_no_abre_por_id_el_informe_de_una_evaluacion_ajena()
    {
        var (reclutadorA, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (reclutadorB, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (_, sesionCandidato) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var deA = await EscenarioEvaluaciones.AsignarAsync(reclutadorA, sesionCandidato.Usuario.Id);

        var consulta = await reclutadorB.GetAsync($"/api/evaluaciones/{deA.Id}/informe");
        var generacion = await reclutadorB.PostAsync($"/api/evaluaciones/{deA.Id}/informe", null);

        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, generacion.StatusCode);
    }

    [Fact]
    public async Task El_administrador_ve_las_evaluaciones_de_todos_los_reclutadores()
    {
        var (reclutadorA, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (reclutadorB, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (_, candidato1) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var (_, candidato2) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var deA = await EscenarioEvaluaciones.AsignarAsync(reclutadorA, candidato1.Usuario.Id);
        var deB = await EscenarioEvaluaciones.AsignarAsync(reclutadorB, candidato2.Usuario.Id);

        // El registro público no crea administradores: el token lo emite el servicio real de la app.
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>()
            .Emitir(new UsuarioDto(Guid.NewGuid(), "admin-ficticio@example.com", Roles.Administrador, "Admin Ficticio"));
        var admin = factory.CreateClient();
        admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);

        var lista = await admin.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");

        Assert.Contains(lista!, e => e.Id == deA.Id);
        Assert.Contains(lista!, e => e.Id == deB.Id);
    }

    [Fact]
    public async Task Un_candidato_no_puede_listar_las_evaluaciones_de_gestion()
    {
        var (candidato, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);

        var respuesta = await candidato.GetAsync("/api/evaluaciones");

        Assert.Equal(HttpStatusCode.Forbidden, respuesta.StatusCode);
    }
}
