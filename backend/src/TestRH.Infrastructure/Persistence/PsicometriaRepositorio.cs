using Microsoft.EntityFrameworkCore;
using TestRH.Application.Psicometria;
using TestRH.Domain.Gestion;
using TestRH.Domain.Psicometria;

namespace TestRH.Infrastructure.Persistence;

public sealed class PsicometriaRepositorio(AppDbContext db, TimeProvider reloj) : IPsicometriaRepositorio
{
    public async Task<IReadOnlyList<Instrumento>> ListarInstrumentosAsync(CancellationToken ct = default) =>
        await ConsultaInstrumentoCompleto()
            .OrderBy(i => i.Codigo)
            .ThenByDescending(i => i.Version)
            .ToListAsync(ct);

    public Task<Instrumento?> ObtenerInstrumentoCompletoAsync(Guid id, CancellationToken ct = default) =>
        ConsultaInstrumentoCompleto().FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<IReadOnlyList<Instrumento>> ObtenerInstrumentosCompletosAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default) =>
        ids.Count == 0
            ? []
            : await ConsultaInstrumentoCompleto().Where(i => ids.Contains(i.Id)).ToListAsync(ct);

    public async Task<int> ObtenerUltimaVersionAsync(string codigo, CancellationToken ct = default)
    {
        var cod = codigo.Trim().ToUpperInvariant();
        return await db.Instrumentos
            .Where(i => i.Codigo == cod)
            .Select(i => (int?)i.Version)
            .MaxAsync(ct) ?? 0;
    }

    public Task<bool> FueUsadoEnEvaluacionAsync(Guid instrumentoId, CancellationToken ct = default) =>
        db.EvaluacionesInstrumentos.AnyAsync(ei => ei.InstrumentoId == instrumentoId, ct);

    public async Task<IReadOnlySet<Guid>> ObtenerInstrumentosUsadosIdsAsync(CancellationToken ct = default)
    {
        var ids = await db.EvaluacionesInstrumentos
            .Select(ei => ei.InstrumentoId)
            .Distinct()
            .ToListAsync(ct);
        return ids.ToHashSet();
    }

    public Task AgregarInstrumentoAsync(Instrumento instrumento, CancellationToken ct = default)
    {
        db.Instrumentos.Add(instrumento);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Quita la estructura anterior y agrega la nueva, sin guardar: la confirma la unidad de trabajo (EVA-01).
    /// La estructura nueva se registra como alta en forma explícita: sus claves ya vienen asignadas desde el dominio
    /// y, si EF Core las descubriera por navegación, las trataría como filas existentes.
    /// </summary>
    public async Task ReemplazarEstructuraInstrumentoAsync(
        Instrumento instrumento,
        Action poblarNuevaEstructura,
        CancellationToken ct = default)
    {
        var itemIds = instrumento.Items.Select(i => i.Id).ToList();
        var dimIds = instrumento.Dimensiones.Select(d => d.Id).ToList();

        var claves = await db.ClavesCorreccion.Where(c => itemIds.Contains(c.ItemId)).ToListAsync(ct);
        var opciones = await db.OpcionesRespuesta.Where(o => itemIds.Contains(o.ItemId)).ToListAsync(ct);
        var baremos = await db.Baremos.Where(b => dimIds.Contains(b.DimensionId)).ToListAsync(ct);
        var umbrales = await db.UmbralesValidez.Where(u => u.InstrumentoId == instrumento.Id).ToListAsync(ct);
        var items = await db.Items.Where(i => i.InstrumentoId == instrumento.Id).ToListAsync(ct);
        var dims = await db.Dimensiones.Where(d => d.InstrumentoId == instrumento.Id).ToListAsync(ct);

        db.ClavesCorreccion.RemoveRange(claves);
        db.OpcionesRespuesta.RemoveRange(opciones);
        db.Baremos.RemoveRange(baremos);
        db.UmbralesValidez.RemoveRange(umbrales);
        db.Items.RemoveRange(items);
        db.Dimensiones.RemoveRange(dims);

        instrumento.LimpiarEstructura();
        poblarNuevaEstructura();

        db.Dimensiones.AddRange(instrumento.Dimensiones);
        db.Baremos.AddRange(instrumento.Dimensiones.SelectMany(d => d.Baremos));
        db.Items.AddRange(instrumento.Items);
        db.OpcionesRespuesta.AddRange(instrumento.Items.SelectMany(i => i.Opciones));
        db.ClavesCorreccion.AddRange(instrumento.Items.SelectMany(i => i.Claves));
        db.UmbralesValidez.AddRange(instrumento.Umbrales);
    }

    public async Task<IReadOnlyList<Bateria>> ListarBateriasAsync(CancellationToken ct = default) =>
        await db.Baterias
            .Include(b => b.Instrumentos)
            .OrderBy(b => b.Nombre)
            .ToListAsync(ct);

    public Task<Bateria?> ObtenerBateriaAsync(Guid id, CancellationToken ct = default) =>
        db.Baterias
            .Include(b => b.Instrumentos)
            .FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task AgregarBateriaAsync(Bateria bateria, CancellationToken ct = default)
    {
        db.Baterias.Add(bateria);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<CandidatoAsignableDto>> ListarCandidatosAsignablesAsync(CancellationToken ct = default)
    {
        var filas = await (
            from c in db.Candidatos
            join u in db.Users on c.UsuarioId equals u.Id
            where !c.Anonimizado
            orderby c.Apellido, c.Nombre
            select new CandidatoAsignableDto(
                c.Id,
                c.UsuarioId,
                c.Nombre ?? "",
                c.Apellido ?? "",
                u.Email ?? "")
        ).ToListAsync(ct);

        return filas;
    }

    public Task<Candidato?> ObtenerCandidatoPorIdAsync(Guid candidatoId, CancellationToken ct = default) =>
        db.Candidatos.FirstOrDefaultAsync(c => c.Id == candidatoId && !c.Anonimizado, ct);

    public Task<Candidato?> ObtenerCandidatoPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct = default) =>
        db.Candidatos.FirstOrDefaultAsync(c => c.UsuarioId == usuarioId && !c.Anonimizado, ct);

    public async Task<Postulacion> ObtenerOCrearPostulacionAsync(
        Guid puestoId,
        Guid candidatoId,
        Guid reclutadorUsuarioId,
        DateTime fechaAlta,
        CancellationToken ct = default)
    {
        var existente = await db.Postulaciones
            .FirstOrDefaultAsync(p => p.PuestoId == puestoId && p.CandidatoId == candidatoId, ct);

        if (existente is not null) return existente;

        var nueva = Postulacion.Crear(puestoId, candidatoId, reclutadorUsuarioId, fechaAlta);
        db.Postulaciones.Add(nueva);
        return nueva;
    }

    public Task<Postulacion?> ObtenerPostulacionAsync(Guid postulacionId, CancellationToken ct = default) =>
        db.Postulaciones.FirstOrDefaultAsync(p => p.Id == postulacionId, ct);

    public async Task<IReadOnlyList<Postulacion>> ListarPostulacionesDeCandidatoAsync(Guid candidatoId, CancellationToken ct = default) =>
        await db.Postulaciones.Where(p => p.CandidatoId == candidatoId).ToListAsync(ct);

    public Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default) =>
        db.Consentimientos.AnyAsync(c =>
            c.CandidatoId == candidatoId &&
            c.VersionTexto == ConsentimientoInformado.VersionVigente &&
            c.AceptaTratamientoDatos &&
            c.AceptaUsoIA, ct);

    public Task RegistrarConsentimientoAsync(ConsentimientoInformado consentimiento, CancellationToken ct = default)
    {
        db.Consentimientos.Add(consentimiento);
        return Task.CompletedTask;
    }

    public Task<Evaluacion?> ObtenerEvaluacionCompletaAsync(Guid evaluacionId, CancellationToken ct = default) =>
        ConsultaEvaluacionCompleta().FirstOrDefaultAsync(e => e.Id == evaluacionId, ct);

    public async Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesCompletasAsync(CancellationToken ct = default) =>
        await ConsultaEvaluacionCompleta()
            .OrderByDescending(e => e.FechaAsignacion)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Evaluacion>> ListarEvaluacionesPorPostulacionesAsync(
        IReadOnlyCollection<Guid> postulacionIds,
        CancellationToken ct = default) =>
        postulacionIds.Count == 0
            ? []
            : await ConsultaEvaluacionCompleta()
                .Where(e => postulacionIds.Contains(e.PostulacionId))
                .OrderByDescending(e => e.FechaAsignacion)
                .ToListAsync(ct);

    public Task AgregarEvaluacionAsync(Evaluacion evaluacion, CancellationToken ct = default)
    {
        db.Evaluaciones.Add(evaluacion);
        return Task.CompletedTask;
    }

    public Task GuardarRespuestaAsync(Evaluacion evaluacion, Respuesta respuesta, bool esNueva, CancellationToken ct = default)
    {
        if (esNueva) db.Respuestas.Add(respuesta);
        return Task.CompletedTask;
    }

    /// <summary>Deja la corrección pendiente de guardar; la confirma la unidad de trabajo (IUnidadDeTrabajo).</summary>
    public Task RegistrarCorreccionAsync(
        Evaluacion evaluacion,
        IReadOnlyCollection<Puntaje> puntajes,
        Postulacion? postulacion,
        CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        evaluacion.RegistrarCorreccion(puntajes, ahora);
        db.Puntajes.AddRange(puntajes);
        postulacion?.MarcarEvaluada();
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);

    private IQueryable<Instrumento> ConsultaInstrumentoCompleto() =>
        db.Instrumentos
            .Include(i => i.Dimensiones).ThenInclude(d => d.Baremos)
            .Include(i => i.Items).ThenInclude(it => it.Opciones)
            .Include(i => i.Items).ThenInclude(it => it.Claves)
            .Include(i => i.Umbrales)
            .AsSplitQuery();

    private IQueryable<Evaluacion> ConsultaEvaluacionCompleta() =>
        db.Evaluaciones
            .Include(e => e.Instrumentos)
            .Include(e => e.Respuestas)
            .Include(e => e.Puntajes)
            .AsSplitQuery();
}
