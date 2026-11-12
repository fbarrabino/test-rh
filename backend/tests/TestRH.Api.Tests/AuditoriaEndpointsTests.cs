using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auditoria;
using TestRH.Application.Persistencia;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Auditoria;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Api.Tests;

// Datos ficticios (GES-06).
public class AuditoriaEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    [Fact]
    public async Task Operacion_sensible_persiste_entrada_y_solo_administrador_puede_consultar_bitacora()
    {
        var (reclutador, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (candidato, sesionCandidato) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);

        var asignada = await EscenarioEvaluaciones.AsignarAsync(reclutador, sesionCandidato.Usuario.Id);
        var url = $"/api/mis-evaluaciones/{asignada.Id}";

        var iniciada = await (await candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(true, true)))
            .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
        foreach (var item in iniciada!.Items)
        {
            await candidato.PutAsJsonAsync($"{url}/respuestas", new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 800));
        }

        var envio = await candidato.PostAsync($"{url}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, envio.StatusCode);

        // Reclutador y Candidato reciben 403 al intentar leer la bitácora; sin sesión recibe 401.
        Assert.Equal(HttpStatusCode.Forbidden, (await reclutador.GetAsync("/api/auditoria")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await candidato.GetAsync("/api/auditoria")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/auditoria")).StatusCode);

        // Administrador consulta la bitácora filtrada por usuario y entidad.
        var consulta = await admin.GetFromJsonAsync<PaginadoAuditoriaDto>(
            $"/api/auditoria?entidad=Evaluacion&usuarioId={sesionCandidato.Usuario.Id}");
        Assert.NotNull(consulta);
        var entrada = Assert.Single(consulta.Items, i => i.EntidadId == asignada.Id);
        Assert.Equal(sesionCandidato.Usuario.Id, entrada.UsuarioId);
        Assert.Equal(AccionesAuditoria.EvaluacionEnviadaYCorregida, entrada.Accion);
    }

    [Fact]
    public async Task Si_la_transaccion_de_unidad_de_trabajo_falla_no_queda_entrada_huerfana_en_auditoria()
    {
        var entidadId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var uow = scope.ServiceProvider.GetRequiredService<IUnidadDeTrabajo>();
            var auditoria = scope.ServiceProvider.GetRequiredService<IAuditoriaRegistro>();

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                uow.EjecutarAsync(async ct =>
                {
                    await auditoria.RegistrarAsync(AccionesAuditoria.Modificacion, "Candidato", entidadId, "Cambio=Telefono", ct);
                    throw new InvalidOperationException("Falla posterior a registrar auditoría.");
                }));
        }

        using var verificacion = factory.Services.CreateScope();
        var db = verificacion.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.BitacorasAuditoria.AnyAsync(b => b.EntidadId == entidadId));
    }
}
