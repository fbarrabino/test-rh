using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TestRH.Application.Auth;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

// Datos ficticios. Edición y activación de baterías (EVA-01, RF-03). Las escrituras siguen como hoy
// (Reclutador y Administrador): la restricción al Administrador (D-07) quedó pospuesta.
public class BateriasEndpointsTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private sealed record EstadoRequest(bool Activo);

    private static async Task<InstrumentoDetalleDto> CrearInstrumentoAsync(HttpClient gestion, string prefijo = "BAT")
    {
        var codigo = $"{prefijo}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var r = await gestion.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio(codigo));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
    }

    private static async Task<BateriaDto> CrearBateriaAsync(HttpClient gestion, params Guid[] instrumentos)
    {
        var r = await gestion.PostAsJsonAsync("/api/baterias", new CrearBateriaRequest(
            "Batería Ficticia Original", null, instrumentos.Select((id, i) => new BateriaInstrumentoEntradaDto(id, i + 1)).ToList()));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<BateriaDto>())!;
    }

    private static Task<HttpResponseMessage> EditarAsync(HttpClient gestion, Guid bateriaId, string nombre, params (Guid Id, int Orden)[] instrumentos) =>
        gestion.PutAsJsonAsync($"/api/baterias/{bateriaId}",
            new EditarBateriaRequest(nombre, instrumentos.Select(i => new BateriaInstrumentoEntradaDto(i.Id, i.Orden)).ToList()));

    private static Task<HttpResponseMessage> CambiarEstadoAsync(HttpClient gestion, Guid bateriaId, bool activa) =>
        gestion.PatchAsJsonAsync($"/api/baterias/{bateriaId}/estado", new CambiarEstadoBateriaRequest(activa));

    private static async Task<BateriaDto> LeerAsync(HttpClient gestion, Guid bateriaId) =>
        (await gestion.GetFromJsonAsync<List<BateriaDto>>("/api/baterias"))!.Single(b => b.Id == bateriaId);

    private HttpClient ClienteConToken(string rol)
    {
        using var scope = factory.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<ITokenService>()
            .Emitir(new UsuarioDto(Guid.NewGuid(), $"{rol.ToLowerInvariant()}-ficticio@example.com", rol, "Usuario Ficticio"));
        var cliente = factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return cliente;
    }

    [Fact]
    public async Task Editar_cambia_nombre_instrumentos_y_orden_sin_cambiar_el_puesto()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var a = await CrearInstrumentoAsync(gestion);
        var b = await CrearInstrumentoAsync(gestion);
        var c = await CrearInstrumentoAsync(gestion);
        var bateria = await CrearBateriaAsync(gestion, a.Id, b.Id);

        var r = await EditarAsync(gestion, bateria.Id, "  Batería Ficticia Editada ", (c.Id, 1), (a.Id, 2));

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var leida = await LeerAsync(gestion, bateria.Id);
        Assert.Equal("Batería Ficticia Editada", leida.Nombre);
        Assert.Equal([(c.Id, 1), (a.Id, 2)], leida.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)));
        Assert.Equal(Bateria.PuestoGeneralId, leida.PuestoId);
        Assert.Equal(bateria.CodigoAcceso, leida.CodigoAcceso);
        Assert.True(leida.Activa);
    }

    [Fact]
    public async Task Editar_con_datos_invalidos_responde_400_y_no_cambia_nada()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var a = await CrearInstrumentoAsync(gestion);
        var inactivo = await CrearInstrumentoAsync(gestion);
        Assert.Equal(HttpStatusCode.OK, (await gestion.PatchAsJsonAsync($"/api/instrumentos/{inactivo.Id}/estado", new EstadoRequest(false))).StatusCode);
        var bateria = await CrearBateriaAsync(gestion, a.Id);

        var respuestas = new[]
        {
            await EditarAsync(gestion, bateria.Id, "Con inactivo", (a.Id, 1), (inactivo.Id, 2)),
            await EditarAsync(gestion, bateria.Id, "Con inexistente", (a.Id, 1), (Guid.NewGuid(), 2)),
            await EditarAsync(gestion, bateria.Id, "Sin instrumentos"),
            await EditarAsync(gestion, bateria.Id, "Orden repetido", (a.Id, 1), (inactivo.Id, 1)),
            await EditarAsync(gestion, bateria.Id, "   ", (a.Id, 1)),
        };

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Contains("está inactivo", await respuestas[0].Content.ReadAsStringAsync());
        var leida = await LeerAsync(gestion, bateria.Id);
        Assert.Equal("Batería Ficticia Original", leida.Nombre);
        Assert.Equal([(a.Id, 1)], leida.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)));
    }

    [Fact]
    public async Task Una_bateria_inexistente_responde_404()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var a = await CrearInstrumentoAsync(gestion);

        Assert.Equal(HttpStatusCode.NotFound, (await EditarAsync(gestion, Guid.NewGuid(), "Nombre", (a.Id, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CambiarEstadoAsync(gestion, Guid.NewGuid(), false)).StatusCode);
    }

    [Fact]
    public async Task Una_bateria_desactivada_no_se_puede_asignar_ni_desbloquear_y_se_puede_reactivar()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var candidatoId = sesion.Usuario.CandidatoId!.Value;
        var a = await CrearInstrumentoAsync(gestion);
        var bateria = await CrearBateriaAsync(gestion, a.Id);

        var desactivar = await CambiarEstadoAsync(gestion, bateria.Id, false);
        Assert.Equal(HttpStatusCode.OK, desactivar.StatusCode);
        Assert.False((await desactivar.Content.ReadFromJsonAsync<BateriaDto>())!.Activa);

        var asignar = await gestion.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, BateriaId: bateria.Id));
        var desbloquear = await candidato.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear", new DesbloquearEvaluacionRequest(bateria.CodigoAcceso));
        Assert.Equal(HttpStatusCode.BadRequest, asignar.StatusCode);
        Assert.Contains("inactiva", await asignar.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, desbloquear.StatusCode);
        Assert.False((await LeerAsync(gestion, bateria.Id)).Activa);

        Assert.Equal(HttpStatusCode.OK, (await CambiarEstadoAsync(gestion, bateria.Id, true)).StatusCode);
        var asignarDeNuevo = await gestion.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, BateriaId: bateria.Id));
        Assert.Equal(HttpStatusCode.Created, asignarDeNuevo.StatusCode);
    }

    [Fact]
    public async Task No_se_activa_una_bateria_con_un_instrumento_inactivo()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var a = await CrearInstrumentoAsync(gestion);
        var b = await CrearInstrumentoAsync(gestion);
        var bateria = await CrearBateriaAsync(gestion, a.Id, b.Id);
        Assert.Equal(HttpStatusCode.OK, (await CambiarEstadoAsync(gestion, bateria.Id, false)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await gestion.PatchAsJsonAsync($"/api/instrumentos/{b.Id}/estado", new EstadoRequest(false))).StatusCode);

        var activar = await CambiarEstadoAsync(gestion, bateria.Id, true);

        Assert.Equal(HttpStatusCode.BadRequest, activar.StatusCode);
        var cuerpo = await activar.Content.ReadAsStringAsync();
        Assert.Contains("instrumentos inactivos", cuerpo);
        Assert.Contains(b.Nombre, cuerpo);
        Assert.False((await LeerAsync(gestion, bateria.Id)).Activa);
    }

    [Fact]
    public async Task Editar_una_bateria_en_uso_no_altera_las_evaluaciones_ya_asignadas()
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (candidato, sesion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        var candidatoId = sesion.Usuario.CandidatoId!.Value;
        var v1 = await CrearInstrumentoAsync(gestion);
        var bateria = await CrearBateriaAsync(gestion, v1.Id);

        var rAsignar = await gestion.PostAsJsonAsync("/api/evaluaciones", new AsignarEvaluacionRequest(candidatoId, BateriaId: bateria.Id));
        Assert.Equal(HttpStatusCode.Created, rAsignar.StatusCode);
        var asignada = (await rAsignar.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;

        // La v1 ya está en uso: editarla crea la v2. La batería pasa a la v2 más otro instrumento, en otro orden.
        var rV2 = await gestion.PutAsJsonAsync($"/api/instrumentos/{v1.Id}", EscenarioEvaluaciones.InstrumentoFicticio(v1.Codigo) with
        {
            Items =
            [
                new ItemEntradaDto(1, "Enunciado ficticio de la versión dos.", false,
                    [new OpcionEntradaDto(1, "Rara vez", 1m), new OpcionEntradaDto(2, "Frecuentemente", 2m)],
                    [new ClaveEntradaDto("ORDEN", 1m, false)]),
            ],
        });
        var v2 = (await rV2.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
        Assert.Equal(v1.Version + 1, v2.Version);
        var otro = await CrearInstrumentoAsync(gestion);
        Assert.Equal(HttpStatusCode.OK, (await EditarAsync(gestion, bateria.Id, "Batería Ficticia Editada", (otro.Id, 1), (v2.Id, 2))).StatusCode);

        // La evaluación asignada conserva la v1 y sus dos ítems.
        var vista = await candidato.GetFromJsonAsync<EvaluacionParaRendirDto>($"/api/mis-evaluaciones/{asignada.Id}");
        Assert.Equal(v1.Items.Select(i => i.Id), vista!.Items.Select(i => i.Id));
        Assert.All(vista.Items, i => Assert.Equal(v1.Id, i.InstrumentoId));
        var resumen = (await gestion.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones"))!.Single(e => e.Id == asignada.Id);
        Assert.Equal(v1.Items.Count, resumen.TotalItems);
    }

    [Theory]
    [InlineData(Roles.Candidato)]
    [InlineData(Roles.Empresa)]
    public async Task Candidato_y_empresa_reciben_403_al_editar_o_cambiar_el_estado(string rol)
    {
        var (gestion, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var a = await CrearInstrumentoAsync(gestion);
        var bateria = await CrearBateriaAsync(gestion, a.Id);
        var otro = ClienteConToken(rol);

        Assert.Equal(HttpStatusCode.Forbidden, (await EditarAsync(otro, bateria.Id, "Intento", (a.Id, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await CambiarEstadoAsync(otro, bateria.Id, false)).StatusCode);
        Assert.True((await LeerAsync(gestion, bateria.Id)).Activa);
    }

    [Fact]
    public async Task Reclutador_no_escribe_catalogo_403_y_puesto_inexistente_400_D07_C2()
    {
        var (rec, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        rec.DefaultRequestHeaders.Add("NoElevar", "1");
        Assert.Equal(HttpStatusCode.Forbidden,
            (await rec.PostAsJsonAsync("/api/instrumentos", EscenarioEvaluaciones.InstrumentoFicticio("D07-X"))).StatusCode);

        var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var inst = await CrearInstrumentoAsync(admin);
        var r = await admin.PostAsJsonAsync("/api/baterias", new CrearBateriaRequest(
            "Batería puesto inexistente", Guid.NewGuid(), [new BateriaInstrumentoEntradaDto(inst.Id, 1)]));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}
