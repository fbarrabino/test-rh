using System.Net;
using System.Net.Http.Json;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios. Consentimiento informado y aviso de uso de IA antes de iniciar (RNF-02).
public class AvisoUsoIATests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task Iniciar_sin_aceptar_ambos_avisos_se_rechaza_y_no_inicia(bool aceptaDatos, bool aceptaIA)
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var asignada = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesion.Usuario.Id);

        var respuesta = await candidato.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/iniciar",
            new IniciarEvaluacionRequest(aceptaDatos, aceptaIA));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var vista = await candidato.GetFromJsonAsync<EvaluacionParaRendirDto>($"/api/mis-evaluaciones/{asignada.Id}");
        Assert.Equal(EstadosEvaluacion.Asignada, vista!.Estado);
        Assert.False(vista.ConsentimientoAceptado);
        Assert.Contains("inteligencia artificial", vista.TextoConsentimiento);
    }

    [Fact]
    public async Task Iniciar_aceptando_ambos_avisos_registra_el_consentimiento_y_pasa_a_en_curso()
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var asignada = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesion.Usuario.Id);

        var respuesta = await candidato.PostAsJsonAsync($"/api/mis-evaluaciones/{asignada.Id}/iniciar",
            new IniciarEvaluacionRequest(true, true));

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var vista = (await respuesta.Content.ReadFromJsonAsync<EvaluacionParaRendirDto>())!;
        Assert.Equal(EstadosEvaluacion.EnCurso, vista.Estado);
        Assert.True(vista.ConsentimientoAceptado);
    }
}
