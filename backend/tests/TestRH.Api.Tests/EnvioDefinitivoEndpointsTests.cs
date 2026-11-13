using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TestRH.Application.Auditoria;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios. Envío definitivo de punta a punta: si la operación falla, la evaluación sigue EnCurso,
// sin puntajes, y el candidato puede reintentar (EVA-04).
public class EnvioDefinitivoEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Fact]
    public async Task Si_el_envio_falla_queda_en_curso_sin_puntajes_y_el_reintento_corrige_una_sola_vez()
    {
        var auditoria = new AuditoriaControlada { Fallar = true };
        var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IAuditoriaRegistro>();
            s.AddSingleton<IAuditoriaRegistro>(auditoria);
        }));

        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(app.CreateClient(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(app.CreateClient(), Roles.Candidato);
        var asignada = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesion.Usuario.Id);
        var url = $"/api/mis-evaluaciones/{asignada.Id}";

        var iniciada = await (await candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(true, true)))
            .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
        foreach (var item in iniciada!.Items)
        {
            var r = await candidato.PutAsJsonAsync($"{url}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[1].Id, 900));
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        }

        // 1. La auditoría falla dentro de la unidad de trabajo: 400 y nada confirmado.
        var fallido = await candidato.PostAsync($"{url}/enviar", null);
        Assert.Equal(HttpStatusCode.BadRequest, fallido.StatusCode);

        var tras = await candidato.GetFromJsonAsync<EvaluacionParaRendirDto>(url);
        Assert.Equal(EstadosEvaluacion.EnCurso, tras!.Estado);
        Assert.Equal(2, tras.Respuestas.Count);
        var vistaReclutador = (await reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!
            .Single(e => e.Id == asignada.Id);
        Assert.Equal(EstadosEvaluacion.EnCurso, vistaReclutador.Estado);
        Assert.Null(vistaReclutador.PuntajeTotal);
        Assert.Null(vistaReclutador.FechaEnvio);
        Assert.Empty(auditoria.Registros);

        // 2. Sigue pudiendo modificar respuestas mientras está EnCurso.
        var item1 = iniciada.Items[0];
        var cambio = await candidato.PutAsJsonAsync($"{url}/respuestas", new GuardarRespuestaRequest(item1.Id, item1.Opciones[0].Id, 950));
        Assert.Equal(HttpStatusCode.OK, cambio.StatusCode);

        // 3. Reintento con la auditoría operativa: corrige y audita una sola vez.
        auditoria.Fallar = false;
        var ok = await candidato.PostAsync($"{url}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var reenvio = await candidato.PostAsync($"{url}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, reenvio.StatusCode);

        var corregida = (await reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!
            .Single(e => e.Id == asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, corregida.Estado);
        Assert.Equal(3m, corregida.PuntajeTotal); // 1 + 2 tras el cambio de respuesta, sin duplicar
        Assert.Single(corregida.PuntajesDimension);
        var registro = Assert.Single(auditoria.Registros);
        Assert.Equal(asignada.Id, registro.EntidadId);

        // 4. Ya corregida, no admite más respuestas.
        var tarde = await candidato.PutAsJsonAsync($"{url}/respuestas", new GuardarRespuestaRequest(item1.Id, item1.Opciones[1].Id, 800));
        Assert.Equal(HttpStatusCode.BadRequest, tarde.StatusCode);
    }

    private sealed class AuditoriaControlada : IAuditoriaRegistro
    {
        public bool Fallar { get; set; }
        public List<(string Accion, Guid EntidadId)> Registros { get; } = [];

        public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
        {
            if (Fallar) throw new InvalidOperationException("Falla ficticia de auditoría.");
            lock (Registros) Registros.Add((accion, entidadId));
            return Task.CompletedTask;
        }
    }
}
