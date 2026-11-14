using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TestRH.Domain;
using TestRH.Domain.Gestion;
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
/// INT-01: empresa ficticia con su reclutador, un puesto con perfil, dos instrumentos de ejemplo
/// (el tercero, CPS-FICT, ya viene en la migración) y una batería para el puesto. Idempotente.
/// El administrador lo siembra AdminInicialSeeder desde configuración.
/// </summary>
public sealed class DemoSeeder(
    IServiceScopeFactory scopes,
    IOptions<DemoOptions> opciones,
    TimeProvider reloj,
    ILogger<DemoSeeder> log) : IHostedService
{
    private const string CuitDemo = "30-71234567-1";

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
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

        var empresaExistente = await db.Empresas.FirstOrDefaultAsync(e => e.Cuit == CuitDemo, ct);
        if (empresaExistente is not null)
        {
            await CompletarOperacionDemoSiFaltaAsync(db, usuarios, empresaExistente.Id, reloj.GetUtcNow().UtcDateTime, ct);
            return;
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var uEmpresa = await CrearUsuarioAsync(usuarios, "empresa.demo@ejemplo.test", Roles.Empresa);
        var uReclutador = await CrearUsuarioAsync(usuarios, "reclutador.demo@ejemplo.test", Roles.Reclutador);
        if (uEmpresa is null || uReclutador is null) return;

        var empresa = Empresa.Crear("Empresa Demo S.A. (ficticia)", CuitDemo, ahora, uEmpresa.Id);
        var reclutador = Reclutador.Crear(uReclutador.Id, empresa.Id, "Reclutadora", "Demo");
        var puesto = Puesto.Crear(empresa.Id, "Analista de Operaciones (demo)", "Puesto ficticio para demostración.");
        puesto.ReemplazarPerfil([
            ("CPS-FICT", "TRAB_EQUIPO", 5m, 8m),
            ("CPS-FICT", "ORIENT_RES", 5m, 8m),
            ("DEMO-AUTOG", "AUTOGESTION", 5m, 8m),
        ]);

        var instrumentos = new[]
        {
            Instrumento("DEMO-AUTOG", "Cuestionario Ficticio de Autogestión", "AUTOGESTION", "Autogestión y organización",
                "Planifico mi jornada antes de empezar a trabajar.", "Cumplo los plazos que acordé con mi equipo."),
            Instrumento("DEMO-COMUN", "Cuestionario Ficticio de Comunicación", "COMUNICACION", "Comunicación interpersonal",
                "Explico mis ideas de forma clara a personas de otras áreas.", "Pido aclaraciones cuando una consigna no me queda clara."),
        };

        var cpsFict = await db.Instrumentos.FirstAsync(i => i.Codigo == "CPS-FICT" && i.Version == 1, ct);
        var bateria = Bateria.Crear("Batería Demo para Analista de Operaciones (ficticia)", puesto.Id);
        bateria.AgregarInstrumento(cpsFict, 1);
        bateria.AgregarInstrumento(instrumentos[0], 2);
        bateria.AgregarInstrumento(instrumentos[1], 3);

        db.Empresas.Add(empresa);
        db.Reclutadores.Add(reclutador);
        db.Puestos.Add(puesto);
        db.Instrumentos.AddRange(instrumentos);
        db.Baterias.Add(bateria);
        await db.SaveChangesAsync(ct);

        await CompletarOperacionDemoSiFaltaAsync(db, usuarios, empresa.Id, ahora, ct);
        log.LogInformation("Datos de demo ficticios sembrados.");
    }

    private async Task CompletarOperacionDemoSiFaltaAsync(
        AppDbContext db,
        UserManager<Usuario> usuarios,
        Guid empresaId,
        DateTime ahora,
        CancellationToken ct)
    {
        var puesto = await db.Puestos.FirstOrDefaultAsync(p => p.EmpresaId == empresaId && p.Activo, ct);
        var reclutador = await db.Reclutadores.FirstOrDefaultAsync(r => r.EmpresaId == empresaId && r.Activo, ct);
        if (puesto is null || reclutador is null) return;

        if (await db.Postulaciones.AnyAsync(p => p.PuestoId == puesto.Id, ct)) return;

        var uCamila = await CrearUsuarioAsync(usuarios, "camila.demo@ejemplo.test", Roles.Candidato);
        var uValentina = await CrearUsuarioAsync(usuarios, "valentina.demo@ejemplo.test", Roles.Candidato);
        if (uCamila is null || uValentina is null) return;

        var camila = await db.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == uCamila.Id, ct)
            ?? Candidato.RegistrarCompleto(uCamila.Id, "Camila", "Ortiz", "DNI", "38111222", "11-4000-1111");
        if (await db.Candidatos.AllAsync(c => c.Id != camila.Id, ct)) db.Candidatos.Add(camila);

        var valentina = await db.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == uValentina.Id, ct)
            ?? Candidato.RegistrarCompleto(uValentina.Id, "Valentina", "Suárez", "DNI", "39444555", "11-4000-2222");
        if (await db.Candidatos.AllAsync(c => c.Id != valentina.Id, ct)) db.Candidatos.Add(valentina);

        var postCamila = Postulacion.Crear(puesto.Id, camila.Id, reclutador.Id, ahora);
        var postValentina = Postulacion.Registrar(puesto.Id, valentina.Id, reclutador.Id, ahora);
        db.Postulaciones.AddRange(postCamila, postValentina);

        var bateria = await db.Baterias
            .Include(b => b.Instrumentos)
            .FirstOrDefaultAsync(b => b.PuestoId == puesto.Id && b.Activa, ct);
        if (bateria is not null && bateria.Instrumentos.Count > 0)
        {
            var eval = Evaluacion.Asignar(
                postCamila.Id,
                bateria.Id,
                bateria.Instrumentos.Select(i => (i.InstrumentoId, i.Orden)).ToList(),
                ahora);
            db.Evaluaciones.Add(eval);
        }

        var (reunion, _) = Reunion.Programar(
            postCamila.Id,
            ahora.AddDays(2),
            ModalidadesReunion.Virtual,
            [reclutador.UsuarioId, uCamila.Id]);
        db.Reuniones.Add(reunion);

        await db.SaveChangesAsync(ct);
    }

    private static Instrumento Instrumento(string codigo, string nombre, string dimCodigo, string dimNombre, params string[] enunciados)
    {
        var inst = Domain.Psicometria.Instrumento.Crear(codigo, nombre, 1, TiposCorreccion.SumaSimple);
        var dim = inst.AgregarDimension(dimCodigo, dimNombre);
        dim.AgregarBaremo(2m, 4m, 25m, "En desarrollo");
        dim.AgregarBaremo(5m, 6m, 60m, "Esperado para el rol");
        dim.AgregarBaremo(7m, 8m, 90m, "Destacado");
        for (var i = 0; i < enunciados.Length; i++)
        {
            var item = inst.AgregarItem(i + 1, enunciados[i]);
            item.AgregarOpcion(1, "En desacuerdo", 1m);
            item.AgregarOpcion(2, "Parcialmente en desacuerdo", 2m);
            item.AgregarOpcion(3, "Parcialmente de acuerdo", 3m);
            item.AgregarOpcion(4, "Totalmente de acuerdo", 4m);
            item.AgregarClave(dim.Id);
        }
        return inst;
    }

    private async Task<Usuario?> CrearUsuarioAsync(UserManager<Usuario> usuarios, string email, string rol)
    {
        var existente = await usuarios.FindByEmailAsync(email);
        if (existente is not null) return existente;
        var u = new Usuario { UserName = email, Email = email, EmailConfirmed = true };
        var res = await usuarios.CreateAsync(u, opciones.Value.Password!);
        if (!res.Succeeded)
        {
            log.LogWarning("No se pudo crear el usuario demo {Rol}: {Errores}", rol, string.Join("; ", res.Errors.Select(e => e.Description)));
            return null;
        }
        await usuarios.AddToRoleAsync(u, rol);
        return u;
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
