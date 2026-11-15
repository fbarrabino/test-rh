using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TestRH.Application.IA;
using TestRH.Domain;
using TestRH.Domain.Gestion;
using TestRH.Domain.IA;
using TestRH.Domain.Psicometria;
using TestRH.Infrastructure.Identity;

namespace TestRH.Infrastructure.Persistence;

/// <summary>Datos de demo FICTICIOS. Se activan con Demo:Sembrar=true; la contraseña viene de user-secrets o entorno (RNF-10).</summary>
public sealed class DemoOptions
{
    public const string Seccion = "Demo";
    public bool Sembrar { get; set; }
    public string? Password { get; set; }
}

/// <summary>
/// INT-01: conjunto completo de datos ficticios para demostrar el flujo por rol:
/// 1 Administrador de demo, 3 empresas (una inactiva), múltiples reclutadores de empresa + 1 reclutador independiente,
/// puestos con perfiles calibrados en percentiles (0-100), instrumentos con umbrales de validez,
/// baterías y 8 perfiles de candidatos cubriendo todos los estados (asignada, en curso, evaluada,
/// con marcas de validez, en entrevista, cerrada, informe IA, reporte devolutivo revisado y solicitud ARCO).
/// Completamente idempotente y capaz de migrar correos o sincronizar la contraseña configurada en Demo:Password.
/// </summary>
public sealed class DemoSeeder(
    IServiceScopeFactory scopes,
    IOptions<DemoOptions> opciones,
    TimeProvider reloj,
    ILogger<DemoSeeder> log) : IHostedService
{
    private const string CuitEmpresaDemo = "30-71234567-1";
    private static readonly string CuitNorte = Empresa.FormatearConDigitoVerificador("30", "72345678");
    private static readonly string CuitAustralInactiva = Empresa.FormatearConDigitoVerificador("30", "73456789");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task StartAsync(CancellationToken ct)
    {
        if (!opciones.Value.Sembrar) return;
        if (string.IsNullOrWhiteSpace(opciones.Value.Password))
        {
            log.LogWarning("Demo:Sembrar está activo pero falta Demo:Password; no se siembra la demo.");
            return;
        }

        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var correctores = scope.ServiceProvider.GetRequiredService<ICorrectorFactory>();
        var ahora = reloj.GetUtcNow().UtcDateTime;

        if (!await roles.RoleExistsAsync(Roles.Administrador))
            await roles.CreateAsync(new IdentityRole<Guid>(Roles.Administrador));

        await AsegurarAdminDemoAsync(usuarios, "admindemo@gmail.com", "admin.demo@ejemplo.test", "Admin", "Demo");

        var empDemo = await AsegurarEmpresaAsync(
            db, usuarios, "Empresa Demo S.A. (ficticia)", CuitEmpresaDemo, "empresademo@gmail.com", "empresa.demo@ejemplo.test", activa: true, ahora, ct);
        var empNorte = await AsegurarEmpresaAsync(
            db, usuarios, "Norte Logística Demo S.R.L. (ficticia)", CuitNorte, "nortedemo@gmail.com", "norte.demo@ejemplo.test", activa: true, ahora, ct);
        await AsegurarEmpresaAsync(
            db, usuarios, "Austral Servicios Demo S.A. (ficticia)", CuitAustralInactiva, "australdemo@gmail.com", "austral.demo@ejemplo.test", activa: false, ahora, ct);
        if (empDemo is null || empNorte is null) return;

        var recPrincipal = await AsegurarReclutadorAsync(db, usuarios, empDemo.Id, "reclutadordemo@gmail.com", "reclutador.demo@ejemplo.test", "Reclutadora", "Demo", ct, RolesEnEmpresa.Dueno);
        var recMarcos = await AsegurarReclutadorAsync(db, usuarios, empDemo.Id, "marcosdemo@gmail.com", "marcos.demo@ejemplo.test", "Marcos", "Paz", ct, RolesEnEmpresa.Reclutador);
        var recLucia = await AsegurarReclutadorAsync(db, usuarios, empNorte.Id, "luciademo@gmail.com", "lucia.demo@ejemplo.test", "Lucía", "Vera", ct, RolesEnEmpresa.Dueno);
        var uIndependiente = await AsegurarReclutadorIndependienteAsync(usuarios, "independientedemo@gmail.com", "independiente.demo@ejemplo.test", "Sofía", "Méndez");
        if (recPrincipal is null || recMarcos is null || recLucia is null || uIndependiente is null) return;

        var autog = await AsegurarInstrumentoAsync(
            db, "DEMO-AUTOG", "Cuestionario Ficticio de Autogestión", "AUTOGESTION", "Autogestión y organización",
            "Planifico mi jornada antes de empezar a trabajar.", "Cumplo los plazos que acordé con mi equipo.", ct);
        var comun = await AsegurarInstrumentoAsync(
            db, "DEMO-COMUN", "Cuestionario Ficticio de Comunicación", "COMUNICACION", "Comunicación interpersonal",
            "Explico mis ideas de forma clara a personas de otras áreas.", "Pido aclaraciones cuando una consigna no me queda clara.", ct);
        var cpsFict = await CargarInstrumentoAsync(db, "CPS-FICT", ct);

        var pAnalista = await AsegurarPuestoAsync(
            db,
            empDemo.Id,
            "Analista de Operaciones (demo)",
            "Puesto ficticio para análisis operativo, seguimiento de tableros e informes.",
            [("CPS-FICT", "TRAB_EQUIPO", 45m, 90m), ("CPS-FICT", "ORIENT_RES", 50m, 90m), ("DEMO-AUTOG", "AUTOGESTION", 40m, 80m)],
            corregirRangosLegacy: true,
            ct);
        var pAtencion = await AsegurarPuestoAsync(
            db,
            empDemo.Id,
            "Especialista de Atención al Cliente (demo)",
            "Puesto ficticio enfocado en comunicación clara y trabajo colaborativo.",
            [("DEMO-COMUN", "COMUNICACION", 50m, 95m), ("CPS-FICT", "TRAB_EQUIPO", 50m, 95m)],
            corregirRangosLegacy: false,
            ct);
        var pSupervisor = await AsegurarPuestoAsync(
            db,
            empNorte.Id,
            "Supervisor de Depósito (demo)",
            "Puesto ficticio de coordinación logística para demostrar aislamiento entre empresas.",
            [("CPS-FICT", "ORIENT_RES", 55m, 95m), ("DEMO-AUTOG", "AUTOGESTION", 45m, 90m)],
            corregirRangosLegacy: false,
            ct);

        var batAnalista = await AsegurarBateriaAsync(db, "Batería Demo para Analista de Operaciones (ficticia)", pAnalista.Id, [cpsFict, autog, comun], ct);
        var batAtencion = await AsegurarBateriaAsync(db, "Batería Demo Atención al Cliente (ficticia)", pAtencion.Id, [comun, cpsFict], ct);
        var batSupervisor = await AsegurarBateriaAsync(db, "Batería Demo Supervisión (ficticia)", pSupervisor.Id, [cpsFict, autog], ct);
        var batGeneral = await db.Baterias.Include(b => b.Instrumentos)
            .FirstOrDefaultAsync(b => b.PuestoId == Bateria.PuestoGeneralId && b.Activa, ct);

        // 1. Camila Ortiz (Evaluada, evaluación corregida sin alertas, Informe IA + Reporte devolutivo revisado + Reunión virtual)
        await SembrarCamilaAsync(db, usuarios, correctores, pAnalista, recPrincipal, batAnalista, [cpsFict, autog, comun], ahora, ct);
        // 2. Valentina Suárez (Evaluada, evaluación corregida con brechas y marcas de validez + Solicitud ARCO pendiente)
        await SembrarValentinaAsync(db, usuarios, correctores, pAnalista, recPrincipal, batAnalista, [cpsFict, autog, comun], ahora, ct);
        // 3. Mateo Pereyra (En entrevista, evaluación corregida equilibrada + Reunión presencial con Marcos Paz)
        await SembrarMateoAsync(db, usuarios, correctores, pAnalista, recMarcos, batAnalista, [cpsFict, autog, comun], ahora, ct);
        // 4. Julieta Navarro (En evaluación, evaluación EnCurso con respuestas parciales para retomar)
        await SembrarJulietaAsync(db, usuarios, pAnalista, recPrincipal, batAnalista, cpsFict, ahora, ct);
        // 5. Tomás Romero (Registrada, evaluación Asignada pendiente de inicio)
        await SembrarTomasAsync(db, usuarios, pAtencion, recMarcos, batAtencion, ahora, ct);
        // 6. Laura Benítez (Cerrada, proceso finalizado con evaluación corregida)
        await SembrarLauraAsync(db, usuarios, correctores, pAnalista, recPrincipal, batAnalista, [cpsFict, autog, comun], ahora, ct);
        // 7. Diego Acosta (Norte Logística Demo — aislamiento entre empresas + Reunión virtual con Lucía Vera)
        await SembrarDiegoAsync(db, usuarios, pSupervisor, recLucia, batSupervisor, ahora, ct);
        // 8. Bruno Silva (Reclutador independiente Sofía Méndez en Puesto general + Reunión virtual)
        await SembrarBrunoIndependienteAsync(db, usuarios, uIndependiente, batGeneral, ahora, ct);

        if (!await db.Reclutadores.AnyAsync(r => r.UsuarioId == uIndependiente.Id, ct)
            && !await db.InvitacionesReclutador.AnyAsync(i => i.Codigo == "INV-DEMO2026", ct))
        {
            db.InvitacionesReclutador.Add(InvitacionReclutador.Crear(
                empDemo.Id,
                "independientedemo@gmail.com",
                "Sofía",
                "Méndez",
                ahora,
                codigo: "INV-DEMO2026",
                diasValidez: 30));
            await db.SaveChangesAsync(ct);
        }

        log.LogInformation("Datos de demo ficticios verificados/sembrados correctamente.");
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

    private async Task SembrarCamilaAsync(
        AppDbContext db, UserManager<Usuario> usuarios, ICorrectorFactory correctores,
        Puesto puesto, Reclutador rec, Bateria bateria, IReadOnlyList<Instrumento> insts, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "camilademo@gmail.com", "camila.demo@ejemplo.test", "Camila", "Ortiz", "38111222", "11-4000-1111", ahora, ct);
        if (par is null) return;
        var (uCand, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-5));
        db.Postulaciones.Add(post);

        var respuestasPorInst = new Dictionary<string, int[]>
        {
            ["CPS-FICT"] = [4, 3, 4, 1],     // TRAB_EQUIPO=7 (90), ORIENT_RES=8 (90)
            ["DEMO-AUTOG"] = [4, 3],         // AUTOGESTION=7 (90, por encima de 40..80)
            ["DEMO-COMUN"] = [3, 3],         // COMUNICACION=6 (60)
        };
        var eval = SembrarEvaluacionCorregida(
            db, correctores, post, bateria, insts, respuestasPorInst, latenciaMs: 3600, ahora.AddDays(-4),
            [("LATENCIA", 0.0m, 0.5m, false, "Tiempo de respuesta consistente con lectura reflexiva.")]);

        var contenidoInforme = new ContenidoInformeIA(
            Resumen: "Perfil ficticio orientado a la colaboración activa, planificación estructurada y cumplimiento de objetivos.",
            Dimensiones:
            [
                new("TRAB_EQUIPO", "Trabajo en equipo y colaboración", "Tiende a compartir información oportunamente y coordinar soluciones con pares."),
                new("ORIENT_RES", "Orientación a resultados y planificación", "Suele organizar prioridades con foco en el seguimiento de entregables."),
                new("AUTOGESTION", "Autogestión y organización", "Muestra muy alta autonomía para planificar su jornada y sostener plazos."),
                new("COMUNICACION", "Comunicación interpersonal", "Suele expresar consignas con claridad entre áreas."),
            ],
            Coincidencias:
            [
                "Trabajo en equipo y colaboración dentro del rango requerido (percentil 90).",
                "Orientación a resultados y planificación dentro del rango requerido (percentil 90).",
            ],
            Brechas:
            [
                "Autogestión y organización por encima del rango esperado (percentil 90 vs. máximo 80).",
            ],
            AspectosAProfundizar:
            [
                "Explorar si prefiere esquemas muy autónomos frente a tareas con supervisión frecuente.",
            ]);
        var guia = new List<string>
        {
            "Contanos una situación laboral en la que coordinaste imprevistos con otras áreas.",
            "¿Cómo organizás tu trabajo cuando tenés prioridades simultáneas y plazos ajustados?",
            "¿Cómo te sentís trabajando en procesos con pautas operativas muy definidas?",
        };
        db.InformesIA.Add(InformeIA.Crear(
            eval.Id,
            JsonSerializer.Serialize(contenidoInforme, Json),
            JsonSerializer.Serialize(guia, Json),
            "demo-seed-1",
            duracionMs: 180,
            fechaGeneracion: ahora.AddDays(-3)));

        var contenidoReporte = new ContenidoReporteIA(
            Fortalezas:
            [
                "Capacidad destacada para organizar prioridades y sostener el avance de tus tareas.",
                "Disposición colaborativa para compartir información y acordar soluciones en equipo.",
                "Comunicación clara con interlocutores de distintos sectores.",
            ],
            EstiloDeTrabajo: "Tu estilo combina planificación metódica con apertura al intercambio con otras personas, favoreciendo el seguimiento ordenado de compromisos.",
            RolesAfines: ["Análisis operativo", "Coordinación de proyectos", "Soporte metodológico"]);
        var rep = ReporteDevolutivo.Crear(Guid.NewGuid(), eval.Id, JsonSerializer.Serialize(contenidoReporte, Json), ahora.AddDays(-3));
        rep.MarcarRevisado();
        db.ReportesDevolutivos.Add(rep);

        var (reunion, _) = Reunion.Programar(post.Id, ahora.AddDays(2), ModalidadesReunion.Virtual, [rec.UsuarioId, uCand.Id]);
        db.Reuniones.Add(reunion);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarValentinaAsync(
        AppDbContext db, UserManager<Usuario> usuarios, ICorrectorFactory correctores,
        Puesto puesto, Reclutador rec, Bateria bateria, IReadOnlyList<Instrumento> insts, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "valentinademo@gmail.com", "valentina.demo@ejemplo.test", "Valentina", "Suárez", "39444555", "11-4000-2222", ahora, ct);
        if (par is null) return;
        var (_, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-4));
        db.Postulaciones.Add(post);

        var respuestasPorInst = new Dictionary<string, int[]>
        {
            ["CPS-FICT"] = [1, 1, 1, 4],     // 2 (25), 2 (25) -> brecha por debajo en todas
            ["DEMO-AUTOG"] = [1, 2],         // 3 (25)
            ["DEMO-COMUN"] = [2, 2],         // 4 (25)
        };
        SembrarEvaluacionCorregida(
            db, correctores, post, bateria, insts, respuestasPorInst, latenciaMs: 320, ahora.AddDays(-3),
            [
                ("LATENCIA", 0.8750m, 0.5000m, true, "87,5 % de ítems respondidos por debajo de 800 ms (revisar lectura)."),
                ("PATRON_MECANICO", 5m, 3m, true, "Racha de respuestas repetidas en la primera opción; requiere verificación en entrevista."),
            ]);

        db.SolicitudesDerechos.Add(SolicitudDerechos.Crear(
            cand.Id,
            TiposSolicitudDerechos.Acceso,
            ahora.AddDays(-1),
            "Solicito copia del detalle de mis datos personales y consentimientos registrados (demo)."));
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarMateoAsync(
        AppDbContext db, UserManager<Usuario> usuarios, ICorrectorFactory correctores,
        Puesto puesto, Reclutador rec, Bateria bateria, IReadOnlyList<Instrumento> insts, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "mateodemo@gmail.com", "mateo.demo@ejemplo.test", "Mateo", "Pereyra", "40123456", "11-4000-3333", ahora, ct);
        if (par is null) return;
        var (uCand, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-6));
        db.Postulaciones.Add(post);

        var respuestasPorInst = new Dictionary<string, int[]>
        {
            ["CPS-FICT"] = [3, 3, 3, 2],     // 6 (60), 6 (60)
            ["DEMO-AUTOG"] = [3, 3],         // 6 (60)
            ["DEMO-COMUN"] = [3, 4],         // 7 (90)
        };
        SembrarEvaluacionCorregida(db, correctores, post, bateria, insts, respuestasPorInst, latenciaMs: 4100, ahora.AddDays(-5), []);
        post.CambiarEstado(Postulacion.EnEntrevista);

        var (reunion, _) = Reunion.Programar(post.Id, ahora.AddDays(3), ModalidadesReunion.Presencial, [rec.UsuarioId, uCand.Id]);
        db.Reuniones.Add(reunion);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarJulietaAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        Puesto puesto, Reclutador rec, Bateria bateria, Instrumento cpsFict, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "julietademo@gmail.com", "julieta.demo@ejemplo.test", "Julieta", "Navarro", "41222333", "11-4000-4444", ahora, ct);
        if (par is null) return;
        var (_, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-2));
        var eval = Evaluacion.Asignar(
            post.Id,
            bateria.Id,
            bateria.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
            ahora.AddDays(-2));
        eval.Iniciar(ahora.AddDays(-1));
        var itemsCps = cpsFict.Items.OrderBy(i => i.Orden).Take(2).ToList();
        foreach (var item in itemsCps)
        {
            var opcion = item.Opciones.OrderBy(o => o.Orden).Skip(2).First();
            eval.RegistrarRespuesta(item.Id, opcion.Id, 2800, ahora.AddDays(-1));
        }
        db.Postulaciones.Add(post);
        db.Evaluaciones.Add(eval);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarTomasAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        Puesto puesto, Reclutador rec, Bateria bateria, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "tomasdemo@gmail.com", "tomas.demo@ejemplo.test", "Tomás", "Romero", "42333444", "11-4000-5555", ahora, ct, registrarConsentimiento: false);
        if (par is null) return;
        var (_, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Registrar(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-1));
        var eval = Evaluacion.Asignar(
            post.Id,
            bateria.Id,
            bateria.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
            ahora.AddDays(-1));
        db.Postulaciones.Add(post);
        db.Evaluaciones.Add(eval);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarLauraAsync(
        AppDbContext db, UserManager<Usuario> usuarios, ICorrectorFactory correctores,
        Puesto puesto, Reclutador rec, Bateria bateria, IReadOnlyList<Instrumento> insts, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "laurademo@gmail.com", "laura.demo@ejemplo.test", "Laura", "Benítez", "37999888", "11-4000-6666", ahora, ct);
        if (par is null) return;
        var (_, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-10));
        db.Postulaciones.Add(post);
        var respuestasPorInst = new Dictionary<string, int[]>
        {
            ["CPS-FICT"] = [2, 3, 3, 3],     // 5 (60), 5 (60)
            ["DEMO-AUTOG"] = [3, 2],         // 5 (60)
            ["DEMO-COMUN"] = [4, 3],         // 7 (90)
        };
        SembrarEvaluacionCorregida(db, correctores, post, bateria, insts, respuestasPorInst, latenciaMs: 3900, ahora.AddDays(-8), []);
        post.CambiarEstado(Postulacion.Cerrada);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarDiegoAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        Puesto puesto, Reclutador rec, Bateria bateria, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "diegodemo@gmail.com", "diego.demo@ejemplo.test", "Diego", "Acosta", "36888777", "11-4000-7777", ahora, ct);
        if (par is null) return;
        var (uCand, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p => p.CandidatoId == cand.Id && p.PuestoId == puesto.Id, ct)) return;

        var post = Postulacion.Crear(puesto.Id, cand.Id, rec.Id, ahora.AddDays(-2));
        var eval = Evaluacion.Asignar(
            post.Id,
            bateria.Id,
            bateria.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
            ahora.AddDays(-2));
        var (reunion, _) = Reunion.Programar(post.Id, ahora.AddDays(4), ModalidadesReunion.Virtual, [rec.UsuarioId, uCand.Id]);
        db.Postulaciones.Add(post);
        db.Evaluaciones.Add(eval);
        db.Reuniones.Add(reunion);
        await db.SaveChangesAsync(ct);
    }

    private async Task SembrarBrunoIndependienteAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        Usuario uIndependiente, Bateria? batGeneral, DateTime ahora, CancellationToken ct)
    {
        var par = await AsegurarCandidatoAsync(db, usuarios, "brunodemo@gmail.com", "bruno.demo@ejemplo.test", "Bruno", "Silva", "43555666", "11-4000-8888", ahora, ct, registrarConsentimiento: false);
        if (par is null) return;
        var (uCand, cand) = par.Value;
        if (await db.Postulaciones.AnyAsync(p =>
            p.CandidatoId == cand.Id && p.PuestoId == Bateria.PuestoGeneralId && p.ReclutadorId == uIndependiente.Id, ct))
            return;

        var post = Postulacion.Registrar(Bateria.PuestoGeneralId, cand.Id, uIndependiente.Id, ahora.AddDays(-1));
        db.Postulaciones.Add(post);

        if (batGeneral is not null && batGeneral.Instrumentos.Count > 0)
        {
            var eval = Evaluacion.Asignar(
                post.Id,
                batGeneral.Id,
                batGeneral.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
                ahora.AddDays(-1));
            db.Evaluaciones.Add(eval);
        }

        var (reunion, _) = Reunion.Programar(post.Id, ahora.AddDays(5), ModalidadesReunion.Virtual, [uIndependiente.Id, uCand.Id]);
        db.Reuniones.Add(reunion);
        await db.SaveChangesAsync(ct);
    }

    private static Evaluacion SembrarEvaluacionCorregida(
        AppDbContext db,
        ICorrectorFactory correctores,
        Postulacion postulacion,
        Bateria bateria,
        IReadOnlyList<Instrumento> instrumentos,
        IReadOnlyDictionary<string, int[]> eleccionesPorCodigo,
        int latenciaMs,
        DateTime fecha,
        IReadOnlyList<(string Detector, decimal Valor, decimal Umbral, bool Marcado, string Detalle)> validez)
    {
        var mapaInst = instrumentos.ToDictionary(i => i.Id);
        var eval = Evaluacion.Asignar(
            postulacion.Id,
            bateria.Id,
            bateria.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
            fecha.AddMinutes(-20));
        eval.Iniciar(fecha.AddMinutes(-15));

        var puntajes = new List<Puntaje>();
        foreach (var evInst in eval.Instrumentos.OrderBy(i => i.Orden))
        {
            var inst = mapaInst[evInst.InstrumentoId];
            var elecciones = eleccionesPorCodigo[inst.Codigo];
            var items = inst.Items.OrderBy(i => i.Orden).ToList();
            var entradas = new List<RespuestaEntrada>();
            for (var idx = 0; idx < items.Count; idx++)
            {
                var item = items[idx];
                var ordenOpcion = elecciones[idx];
                var opcion = item.Opciones.First(o => o.Orden == ordenOpcion);
                eval.RegistrarRespuesta(item.Id, opcion.Id, latenciaMs + idx * 150, fecha.AddMinutes(-10 + idx));
                entradas.Add(new RespuestaEntrada(item.Id, opcion.Id));
            }
            var estrategia = correctores.Resolver(inst.TipoCorreccion);
            puntajes.AddRange(estrategia.Corregir(eval.Id, inst, entradas, fecha).Puntajes);
        }

        eval.MarcarCompletada(fecha);
        eval.RegistrarCorreccion(puntajes, fecha);
        postulacion.MarcarEvaluada();

        db.Evaluaciones.Add(eval);
        db.Puntajes.AddRange(puntajes);
        foreach (var v in validez)
        {
            db.ResultadosValidez.Add(ResultadoValidez.Crear(eval.Id, v.Detector, v.Valor, v.Umbral, v.Marcado, v.Detalle));
        }

        return eval;
    }

    private Task<Usuario?> AsegurarAdminDemoAsync(
        UserManager<Usuario> usuarios, string email, string emailLegacy, string nombre, string apellido)
        => AsegurarUsuarioConNombreAsync(usuarios, email, Roles.Administrador, emailLegacy, nombre, apellido);

    private async Task<Usuario?> AsegurarUsuarioConNombreAsync(
        UserManager<Usuario> usuarios, string email, string rol, string emailLegacy, string nombre, string apellido)
    {
        var u = await SeederUsuariosHelper.AsegurarUsuarioAsync(
            usuarios, email, rol, opciones.Value.Password!, log, emailLegacy: emailLegacy);
        if (u is null) return null;

        await SeederUsuariosHelper.AsegurarClaimsNombreAsync(usuarios, u, nombre, apellido);
        return u;
    }

    private async Task<Empresa?> AsegurarEmpresaAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        string razonSocial, string cuit, string emailCuenta, string emailLegacy, bool activa, DateTime ahora, CancellationToken ct)
    {
        var existente = await db.Empresas.FirstOrDefaultAsync(e => e.Cuit == cuit, ct);
        if (existente is not null)
        {
            await SeederUsuariosHelper.AsegurarUsuarioAsync(
                usuarios, emailCuenta, Roles.Empresa, opciones.Value.Password!, log,
                usuarioExistenteId: existente.UsuarioId, emailLegacy: emailLegacy);
            return existente;
        }

        var uEmp = await SeederUsuariosHelper.AsegurarUsuarioAsync(
            usuarios, emailCuenta, Roles.Empresa, opciones.Value.Password!, log, emailLegacy: emailLegacy);
        if (uEmp is null) return null;

        var emp = Empresa.Crear(razonSocial, cuit, ahora, uEmp.Id);
        if (!activa) emp.CambiarEstado(false);
        db.Empresas.Add(emp);
        await db.SaveChangesAsync(ct);
        return emp;
    }

    private async Task<Reclutador?> AsegurarReclutadorAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        Guid empresaId, string email, string emailLegacy, string nombre, string apellido, CancellationToken ct,
        string rolEnEmpresa = RolesEnEmpresa.Reclutador)
    {
        var existente = await db.Reclutadores.FirstOrDefaultAsync(
            r => r.EmpresaId == empresaId && r.Nombre == nombre && r.Apellido == apellido, ct);
        var uRec = await SeederUsuariosHelper.AsegurarUsuarioAsync(
            usuarios, email, Roles.Reclutador, opciones.Value.Password!, log,
            usuarioExistenteId: existente?.UsuarioId, emailLegacy: emailLegacy);
        if (uRec is null) return null;

        existente ??= await db.Reclutadores.FirstOrDefaultAsync(r => r.UsuarioId == uRec.Id, ct);
        if (existente is not null)
        {
            if (existente.RolEnEmpresa != rolEnEmpresa
                && RolesEnEmpresa.EsDueno(rolEnEmpresa)
                && !RolesEnEmpresa.EsDueno(existente.RolEnEmpresa))
            {
                existente.CambiarRolEnEmpresa(rolEnEmpresa);
                await db.SaveChangesAsync(ct);
            }
            return existente;
        }

        var rec = Reclutador.Crear(uRec.Id, empresaId, nombre, apellido, rolEnEmpresa: rolEnEmpresa);
        db.Reclutadores.Add(rec);
        await db.SaveChangesAsync(ct);
        return rec;
    }

    private Task<Usuario?> AsegurarReclutadorIndependienteAsync(
        UserManager<Usuario> usuarios, string email, string emailLegacy, string nombre, string apellido)
        => AsegurarUsuarioConNombreAsync(usuarios, email, Roles.Reclutador, emailLegacy, nombre, apellido);

    private async Task<(Usuario Usuario, Candidato Candidato)?> AsegurarCandidatoAsync(
        AppDbContext db, UserManager<Usuario> usuarios,
        string email, string emailLegacy, string nombre, string apellido, string dni, string tel, DateTime ahora, CancellationToken ct,
        bool registrarConsentimiento = true)
    {
        var cand = await db.Candidatos.FirstOrDefaultAsync(c => c.TipoDocumento == "DNI" && c.NumeroDocumento == dni, ct);
        var u = await SeederUsuariosHelper.AsegurarUsuarioAsync(
            usuarios, email, Roles.Candidato, opciones.Value.Password!, log,
            usuarioExistenteId: cand?.UsuarioId, emailLegacy: emailLegacy);
        if (u is null) return null;

        cand ??= await db.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == u.Id, ct);
        if (cand is null)
        {
            cand = Candidato.RegistrarCompleto(u.Id, nombre, apellido, "DNI", dni, tel);
            db.Candidatos.Add(cand);
            await db.SaveChangesAsync(ct);
        }

        if (registrarConsentimiento &&
            !await db.Consentimientos.AnyAsync(c => c.CandidatoId == cand.Id && c.VersionTexto == ConsentimientoInformado.VersionVigente, ct))
        {
            db.Consentimientos.Add(ConsentimientoInformado.Registrar(cand.Id, true, true, ahora.AddDays(-5)));
            await db.SaveChangesAsync(ct);
        }

        return (u, cand);
    }

    private static async Task<Puesto> AsegurarPuestoAsync(
        AppDbContext db,
        Guid empresaId,
        string titulo,
        string descripcion,
        IReadOnlyList<(string InstrumentoCodigo, string DimensionCodigo, decimal ValorMin, decimal ValorMax)> perfil,
        bool corregirRangosLegacy,
        CancellationToken ct)
    {
        var existente = await db.Puestos.Include(p => p.Dimensiones)
            .FirstOrDefaultAsync(p => p.EmpresaId == empresaId && p.Titulo == titulo, ct);
        if (existente is not null)
        {
            // Corrige semillas previas que guardaban puntajes brutos (5..8) en lugar de percentiles (0..100).
            if (corregirRangosLegacy && existente.Dimensiones.Count > 0 && existente.Dimensiones.All(d => d.ValorMax <= 10m))
            {
                db.PuestosDimensiones.RemoveRange(existente.Dimensiones);
                existente.ReemplazarPerfil(perfil);
                await db.SaveChangesAsync(ct);
            }
            return existente;
        }

        var puesto = Puesto.Crear(empresaId, titulo, descripcion);
        puesto.ReemplazarPerfil(perfil);
        db.Puestos.Add(puesto);
        await db.SaveChangesAsync(ct);
        return puesto;
    }

    private static async Task<Bateria> AsegurarBateriaAsync(
        AppDbContext db, string nombre, Guid puestoId, IReadOnlyList<Instrumento> insts, CancellationToken ct)
    {
        var existente = await db.Baterias.Include(b => b.Instrumentos)
            .FirstOrDefaultAsync(b => b.PuestoId == puestoId && b.Nombre == nombre, ct);
        if (existente is not null) return existente;

        var bateria = Bateria.Crear(nombre, puestoId);
        for (var i = 0; i < insts.Count; i++) bateria.AgregarInstrumento(insts[i], i + 1);
        db.Baterias.Add(bateria);
        await db.SaveChangesAsync(ct);
        return bateria;
    }

    private static async Task<Instrumento> AsegurarInstrumentoAsync(
        AppDbContext db, string codigo, string nombre, string dimCodigo, string dimNombre,
        string enunciado1, string enunciado2, CancellationToken ct)
    {
        if (await db.Instrumentos.AnyAsync(i => i.Codigo == codigo && i.Version == 1, ct))
            return await CargarInstrumentoAsync(db, codigo, ct);

        var inst = Domain.Psicometria.Instrumento.Crear(codigo, nombre, 1, TiposCorreccion.SumaSimple);
        var dim = inst.AgregarDimension(dimCodigo, dimNombre);
        dim.AgregarBaremo(2m, 4m, 25m, "En desarrollo");
        dim.AgregarBaremo(5m, 6m, 60m, "Esperado para el rol");
        dim.AgregarBaremo(7m, 8m, 90m, "Destacado");
        inst.AgregarUmbral(TiposUmbralValidez.LatenciaMinMs, 800m);
        inst.AgregarUmbral(TiposUmbralValidez.LatenciaPropMax, 0.50m);
        var orden = 1;
        foreach (var enunc in new[] { enunciado1, enunciado2 })
        {
            var item = inst.AgregarItem(orden++, enunc);
            item.AgregarOpcion(1, "En desacuerdo", 1m);
            item.AgregarOpcion(2, "Parcialmente en desacuerdo", 2m);
            item.AgregarOpcion(3, "Parcialmente de acuerdo", 3m);
            item.AgregarOpcion(4, "Totalmente de acuerdo", 4m);
            item.AgregarClave(dim.Id);
        }

        db.Instrumentos.Add(inst);
        await db.SaveChangesAsync(ct);
        return inst;
    }

    private static Task<Instrumento> CargarInstrumentoAsync(AppDbContext db, string codigo, CancellationToken ct) =>
        db.Instrumentos
            .Include(i => i.Dimensiones).ThenInclude(d => d.Baremos)
            .Include(i => i.Items).ThenInclude(it => it.Opciones)
            .Include(i => i.Items).ThenInclude(it => it.Claves)
            .Include(i => i.Umbrales)
            .AsSplitQuery()
            .FirstAsync(i => i.Codigo == codigo && i.Version == 1, ct);
}
