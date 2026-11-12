using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios. Lectura de resultados de validez (EVA-05, RF-07, RNF-01): solo Reclutador dueño y Administrador.
public class ValidezEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private static string Url(Guid evaluacionId) => $"/api/evaluaciones/{evaluacionId}/validez";

    private HttpClient ClienteConRol(string rol)
    {
        // El registro público no crea administradores ni empresas: el token lo emite el servicio real de la app.
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>()
            .Emitir(new UsuarioDto(Guid.NewGuid(), $"{rol.ToLowerInvariant()}-ficticio@example.com", rol, "Usuario Ficticio"));
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return cliente;
    }

    private async Task<EscenarioValidez.Escenario> EnviadaAsync()
    {
        var e = await EscenarioValidez.AsignarAsync(factory.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);
        Assert.Equal(HttpStatusCode.OK, (await EscenarioValidez.EnviarAsync(e)).StatusCode);
        return e;
    }

    [Fact]
    public async Task El_reclutador_que_asigno_ve_los_resultados_marcados_para_revision()
    {
        var e = await EnviadaAsync();

        var dto = await e.Reclutador.GetFromJsonAsync<ValidezEvaluacionDto>(Url(e.Asignada.Id));

        Assert.Equal(e.Asignada.Id, dto!.EvaluacionId);
        Assert.Equal(EstadosEvaluacion.Corregida, dto.Estado);
        Assert.True(dto.TieneMarcasValidez);
        Assert.Equal(EvaluacionService.AvisoValidez, dto.Aviso);
        Assert.Equal(4, dto.Resultados.Count);
        Assert.Equal(
            [CodigosDetectorValidez.Latencia, CodigosDetectorValidez.PatronMecanico],
            dto.Resultados.Where(r => r.Marcado).Select(r => r.Detector).Order(StringComparer.Ordinal));
        var consistencia = dto.Resultados.Single(r => r.Detector == CodigosDetectorValidez.ConsistenciaInterna);
        Assert.False(consistencia.Marcado);
        Assert.Contains("pendiente de definición profesional", consistencia.Detalle);

        foreach (var texto in dto.Resultados.Select(r => r.Detalle).Append(dto.Aviso).Select(t => t.ToLowerInvariant()))
            foreach (var prohibida in new[] { "inválid", "invalidad", "descart", "apto", "rechaz" })
                Assert.DoesNotContain(prohibida, texto);
    }

    [Fact]
    public async Task Antes_del_envio_definitivo_no_hay_resultados_ni_marcas()
    {
        var e = await EscenarioValidez.AsignarAsync(factory.CreateClient);

        var dto = await e.Reclutador.GetFromJsonAsync<ValidezEvaluacionDto>(Url(e.Asignada.Id));

        Assert.Equal(EstadosEvaluacion.Asignada, dto!.Estado);
        Assert.False(dto.TieneMarcasValidez);
        Assert.Empty(dto.Resultados);
    }

    [Fact]
    public async Task Un_reclutador_ajeno_recibe_404_igual_que_con_una_evaluacion_inexistente()
    {
        var e = await EnviadaAsync();
        var (ajeno, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);

        var deOtro = await ajeno.GetAsync(Url(e.Asignada.Id));
        var inexistente = await e.Reclutador.GetAsync(Url(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, deOtro.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
    }

    [Fact]
    public async Task El_administrador_ve_la_validez_de_cualquier_reclutador()
    {
        var e = await EnviadaAsync();

        var dto = await ClienteConRol(Roles.Administrador).GetFromJsonAsync<ValidezEvaluacionDto>(Url(e.Asignada.Id));

        Assert.True(dto!.TieneMarcasValidez);
        Assert.Equal(4, dto.Resultados.Count);
    }

    [Fact]
    public async Task Una_empresa_no_accede_a_la_validez()
    {
        var e = await EnviadaAsync();

        var r = await ClienteConRol(Roles.Empresa).GetAsync(Url(e.Asignada.Id));

        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }

    [Fact]
    public async Task El_candidato_no_ve_la_validez_ni_por_el_endpoint_ni_en_sus_propias_respuestas()
    {
        var e = await EscenarioValidez.AsignarAsync(factory.CreateClient);
        await EscenarioValidez.ResponderTodoAsync(e);
        var envio = await EscenarioValidez.EnviarAsync(e);
        Assert.Equal(HttpStatusCode.OK, envio.StatusCode);

        // 1. El endpoint de validez rechaza al candidato, aun sobre su propia evaluación.
        var directo = await e.Candidato.GetAsync(Url(e.Asignada.Id));
        Assert.Equal(HttpStatusCode.Forbidden, directo.StatusCode);

        // 2. Ninguna respuesta de sus endpoints menciona validez ni marcas, aunque el protocolo quedó marcado.
        var cuerpos = new[]
        {
            await envio.Content.ReadAsStringAsync(),
            await e.Candidato.GetStringAsync("/api/mis-evaluaciones"),
            await e.Candidato.GetStringAsync($"/api/mis-evaluaciones/{e.Asignada.Id}"),
            await (await EscenarioValidez.EnviarAsync(e)).Content.ReadAsStringAsync(), // reenvío
        };
        foreach (var cuerpo in cuerpos.Select(c => c.ToLowerInvariant()))
        {
            Assert.DoesNotContain("validez", cuerpo);
            Assert.DoesNotContain("marca", cuerpo);
            Assert.DoesNotContain("detector", cuerpo);
            Assert.DoesNotContain("umbral", cuerpo);
        }
    }

    [Theory]
    [InlineData(typeof(EvaluacionCandidatoResumenDto))]
    [InlineData(typeof(EvaluacionParaRendirDto))]
    [InlineData(typeof(ItemParaRendirDto))]
    [InlineData(typeof(OpcionParaRendirDto))]
    [InlineData(typeof(RespuestaGuardadaDto))]
    public void Ningun_dto_del_candidato_tiene_campos_de_validez(Type dto)
    {
        var nombres = dto.GetProperties().Select(p => p.Name.ToLowerInvariant()).ToList();

        Assert.DoesNotContain(nombres, n => n.Contains("validez") || n.Contains("marca") || n.Contains("umbral") || n.Contains("detector"));
    }
}
