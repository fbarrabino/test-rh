using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TestRH.Application.Auth;
using TestRH.Application.Gestion;
using TestRH.Application.Psicometria;
using TestRH.Domain;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Api.Tests;

/// <summary>
/// EVA-04: asignación contra el puesto de la postulación (C-2), aislamiento entre empresas en asignación,
/// listado de candidatos, autodesbloqueo, validez e informe, y sin postulación compartida.
/// Datos FICTICIOS: dos empresas inventadas, cada una con un reclutador, un puesto y un candidato.
/// </summary>
public sealed class AsignacionEmpresaTests(TestRHFactory factory) : IClassFixture<TestRHFactory>
{
    private const string Password = "FicticiaSegura123";

    private sealed record EmpresaFicticia(
        HttpClient Reclutador,
        PuestoDto Puesto,
        CandidatoDto Candidato,
        string EmailCandidato,
        PostulacionDto Postulacion,
        InstrumentoDetalleDto Instrumento,
        BateriaDto Bateria);

    private static string CuitUnico() =>
        Empresa.FormatearConDigitoVerificador("30", Random.Shared.Next(10_000_000, 99_999_999).ToString());

    private async Task<HttpClient> LoginAsync(string email)
    {
        var cliente = factory.CreateClient();
        var resp = await cliente.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        resp.EnsureSuccessStatusCode();
        var auth = (await resp.Content.ReadFromJsonAsync<AuthResponse>())!;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return cliente;
    }

    /// <summary>
    /// Empresa FICTICIA con su cuenta, un reclutador, un puesto, un candidato con postulación a ese puesto,
    /// un cuestionario y una batería del puesto.
    /// </summary>
    private async Task<EmpresaFicticia> CrearEmpresaAsync(HttpClient admin, string nombre)
    {
        var sufijo = Guid.NewGuid().ToString("N")[..8];
        var emailEmpresa = $"empresa-{sufijo}@example.com";
        var rEmpresa = await admin.PostAsJsonAsync("/api/empresas",
            new GuardarEmpresaRequest($"{nombre} S.A. (FICTICIA)", CuitUnico(), emailEmpresa, Password));
        Assert.Equal(HttpStatusCode.Created, rEmpresa.StatusCode);
        using var empresa = await LoginAsync(emailEmpresa);

        var emailReclutador = $"reclutador-{sufijo}@example.com";
        var rReclutador = await empresa.PostAsJsonAsync("/api/reclutadores",
            new CrearReclutadorRequest(null, "Reclutadora", "Ficticia", emailReclutador, Password));
        Assert.Equal(HttpStatusCode.Created, rReclutador.StatusCode);
        var reclutador = await LoginAsync(emailReclutador);

        var puesto = await CrearPuestoAsync(reclutador, $"Analista ficticio {sufijo}");

        var emailCandidato = $"candidato-{sufijo}@example.com";
        var documento = Random.Shared.Next(30_000_000, 45_000_000).ToString();
        var rCandidato = await reclutador.PostAsJsonAsync("/api/candidatos",
            new CrearCandidatoRequest("Candidata", "Ficticia", emailCandidato, Password, "DNI", documento, "1100000000", puesto.Id));
        Assert.Equal(HttpStatusCode.Created, rCandidato.StatusCode);
        var candidato = (await rCandidato.Content.ReadFromJsonAsync<CandidatoDto>())!;

        var postulaciones = await reclutador.GetFromJsonAsync<PaginadoDto<PostulacionDto>>($"/api/postulaciones?puestoId={puesto.Id}");
        var postulacion = Assert.Single(postulaciones!.Items);

        var rInst = await reclutador.PostAsJsonAsync("/api/instrumentos",
            EscenarioEvaluaciones.InstrumentoFicticio($"EMP-{sufijo.ToUpperInvariant()}"));
        Assert.Equal(HttpStatusCode.Created, rInst.StatusCode);
        var instrumento = (await rInst.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;

        var bateria = await CrearBateriaAsync(reclutador, puesto.Id, instrumento.Id, $"Batería ficticia {sufijo}");

        return new EmpresaFicticia(reclutador, puesto, candidato, emailCandidato, postulacion, instrumento, bateria);
    }

    private static async Task<PuestoDto> CrearPuestoAsync(HttpClient cliente, string titulo)
    {
        var resp = await cliente.PostAsJsonAsync("/api/puestos", new CrearPuestoRequest(null, titulo, "Puesto FICTICIO"));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<PuestoDto>())!;
    }

    private static async Task<BateriaDto> CrearBateriaAsync(HttpClient cliente, Guid puestoId, Guid instrumentoId, string nombre)
    {
        var resp = await cliente.PostAsJsonAsync("/api/baterias",
            new CrearBateriaRequest(nombre, puestoId, [new BateriaInstrumentoEntradaDto(instrumentoId, 1)]));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<BateriaDto>())!;
    }

    [Fact]
    public async Task Con_postulacion_y_bateria_del_mismo_puesto_se_asigna_en_esa_postulacion()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");

        var resp = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: a.Bateria.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var evaluacion = (await resp.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;
        Assert.Equal(a.Postulacion.Id, evaluacion.PostulacionId);
        Assert.Equal(EstadosEvaluacion.Asignada, evaluacion.Estado);
    }

    [Fact]
    public async Task Una_bateria_de_otro_puesto_no_se_asigna_a_la_postulacion()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var otroPuesto = await CrearPuestoAsync(a.Reclutador, "Otro puesto ficticio");
        var bateriaDeOtroPuesto = await CrearBateriaAsync(a.Reclutador, otroPuesto.Id, a.Instrumento.Id, "Batería de otro puesto");

        var resp = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: bateriaDeOtroPuesto.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("no corresponde al puesto de la postulación", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_cuestionario_suelto_con_postulacion_viaja_en_una_bateria_del_puesto_de_la_postulacion()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");

        var resp = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, InstrumentoId: a.Instrumento.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var evaluacion = (await resp.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;
        Assert.Equal(a.Postulacion.Id, evaluacion.PostulacionId);

        var baterias = await a.Reclutador.GetFromJsonAsync<List<BateriaDto>>("/api/baterias");
        var usada = baterias!.Single(b => b.Id == evaluacion.BateriaId);
        Assert.Equal(a.Puesto.Id, usada.PuestoId);
    }

    [Fact]
    public async Task Un_reclutador_no_asigna_sobre_la_postulacion_de_otra_empresa_y_recibe_404()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var b = await CrearEmpresaAsync(admin, "Servicios del Litoral");

        var resp = await b.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: b.Bateria.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        var evaluacionesDeA = await a.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        Assert.Empty(evaluacionesDeA!);
    }

    [Fact]
    public async Task Una_postulacion_inexistente_o_de_otro_candidato_responde_404()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var (_, otroCandidato) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);

        var inexistente = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: a.Bateria.Id, PostulacionId: Guid.NewGuid()));
        var deOtroCandidato = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(otroCandidato.Usuario.CandidatoId!.Value, BateriaId: a.Bateria.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.NotFound, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deOtroCandidato.StatusCode);
    }

    [Fact]
    public async Task Sin_postulacion_no_se_usa_la_bateria_del_puesto_de_otra_empresa()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var b = await CrearEmpresaAsync(admin, "Servicios del Litoral");

        var resp = await b.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(b.Candidato.Id, BateriaId: a.Bateria.Id));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("puesto inactivo o de otra empresa", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Sin_postulacion_no_se_reutiliza_la_postulacion_de_otro_reclutador()
    {
        // Postulación general creada por el reclutador A; el reclutador B no puede sumarle evaluaciones.
        var (reclutadorA, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (reclutadorB, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Reclutador);
        var (_, candidato) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);
        await EscenarioEvaluaciones.AsignarAsync(reclutadorA, candidato.Usuario);

        var rInst = await reclutadorB.PostAsJsonAsync("/api/instrumentos",
            EscenarioEvaluaciones.InstrumentoFicticio($"COMP-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}"));
        var instrumento = (await rInst.Content.ReadFromJsonAsync<InstrumentoDetalleDto>())!;
        var resp = await reclutadorB.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(candidato.Usuario.CandidatoId!.Value, InstrumentoId: instrumento.Id));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("a cargo de otro reclutador", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task No_se_asigna_sobre_un_puesto_inactivo()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var baja = await a.Reclutador.PatchAsJsonAsync($"/api/puestos/{a.Puesto.Id}/estado", new CambiarEstadoPuestoRequest(false));
        Assert.Equal(HttpStatusCode.OK, baja.StatusCode);

        var resp = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: a.Bateria.Id, PostulacionId: a.Postulacion.Id));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Contains("no está activo", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task El_listado_para_asignar_muestra_solo_candidatos_de_la_empresa_y_el_administrador_ve_todos()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var b = await CrearEmpresaAsync(admin, "Servicios del Litoral");
        var (_, sinPostulacion) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);

        var deA = await a.Reclutador.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");
        var deAdmin = await admin.GetFromJsonAsync<List<CandidatoAsignableDto>>("/api/candidatos");

        Assert.Contains(deA!, c => c.Id == a.Candidato.Id);
        Assert.DoesNotContain(deA!, c => c.Id == b.Candidato.Id);
        Assert.DoesNotContain(deA!, c => c.Id == sinPostulacion.Usuario.CandidatoId);
        Assert.Contains(deAdmin!, c => c.Id == a.Candidato.Id);
        Assert.Contains(deAdmin!, c => c.Id == b.Candidato.Id);
        Assert.Contains(deAdmin!, c => c.Id == sinPostulacion.Usuario.CandidatoId);
    }

    [Fact]
    public async Task Un_autodesbloqueo_con_bateria_de_puesto_lo_ve_solo_la_empresa_duena_del_puesto()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var b = await CrearEmpresaAsync(admin, "Servicios del Litoral");
        var (candidato, _) = await EscenarioEvaluaciones.CrearClienteAsync(factory.CreateClient(), Roles.Candidato);

        var rDesbloqueo = await candidato.PostAsJsonAsync("/api/mis-evaluaciones/desbloquear",
            new DesbloquearEvaluacionRequest(a.Bateria.CodigoAcceso));
        Assert.Equal(HttpStatusCode.Created, rDesbloqueo.StatusCode);
        var evaluacion = (await rDesbloqueo.Content.ReadFromJsonAsync<EvaluacionCandidatoResumenDto>())!;

        var deA = await a.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        var deB = await b.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");

        Assert.Contains(deA!, e => e.Id == evaluacion.Id);
        Assert.DoesNotContain(deB!, e => e.Id == evaluacion.Id);
        Assert.Equal(HttpStatusCode.OK, (await a.Reclutador.GetAsync($"/api/evaluaciones/{evaluacion.Id}/validez")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.Reclutador.GetAsync($"/api/evaluaciones/{evaluacion.Id}/validez")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.Reclutador.GetAsync($"/api/evaluaciones/{evaluacion.Id}/informe")).StatusCode);
    }

    [Fact]
    public async Task Un_candidato_rinde_de_punta_a_punta_la_evaluacion_de_su_postulacion_y_queda_corregida()
    {
        using var admin = EscenarioEvaluaciones.ClienteConRol(factory, Roles.Administrador);
        var a = await CrearEmpresaAsync(admin, "Logística Andina");
        var rAsignar = await a.Reclutador.PostAsJsonAsync("/api/evaluaciones",
            new AsignarEvaluacionRequest(a.Candidato.Id, BateriaId: a.Bateria.Id, PostulacionId: a.Postulacion.Id));
        var asignada = (await rAsignar.Content.ReadFromJsonAsync<EvaluacionResumenReclutadorDto>())!;

        using var candidato = await LoginAsync(a.EmailCandidato);
        var url = $"/api/mis-evaluaciones/{asignada.Id}";

        // Sin consentimiento no inicia.
        var sinConsentimiento = await candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(false, false));
        Assert.Equal(HttpStatusCode.BadRequest, sinConsentimiento.StatusCode);

        var iniciada = await (await candidato.PostAsJsonAsync($"{url}/iniciar", new IniciarEvaluacionRequest(true, true)))
            .Content.ReadFromJsonAsync<EvaluacionParaRendirDto>();
        Assert.Equal(EstadosEvaluacion.EnCurso, iniciada!.Estado);

        foreach (var item in iniciada.Items)
        {
            var guardada = await candidato.PutAsJsonAsync($"{url}/respuestas",
                new GuardarRespuestaRequest(item.Id, item.Opciones[0].Id, 1500));
            Assert.Equal(HttpStatusCode.OK, guardada.StatusCode);
        }

        var enviada = await candidato.PostAsync($"{url}/enviar", null);
        Assert.Equal(HttpStatusCode.OK, enviada.StatusCode);

        var seguimiento = await a.Reclutador.GetFromJsonAsync<List<EvaluacionResumenReclutadorDto>>("/api/evaluaciones");
        var corregida = seguimiento!.Single(e => e.Id == asignada.Id);
        Assert.Equal(EstadosEvaluacion.Corregida, corregida.Estado);
        Assert.NotEmpty(corregida.PuntajesDimension);
    }
}
