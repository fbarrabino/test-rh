using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TestRH.Application.Auditoria;
using TestRH.Application.IA;
using TestRH.Application.Psicometria;
using TestRH.Domain.Psicometria;

namespace TestRH.Infrastructure.IA;

// Implementaciones provisorias de contratos que todavía no publicó su dueño. Se registran con TryAdd:
// la implementación real las reemplaza sin tocar el módulo de IA. Se retiran en la integración (INT-01, INT-02).

/// <summary>
/// C-6 provisorio hasta EVA-06: toma los puntajes por dimensión de la evaluación corregida.
/// Sin perfil del puesto todavía, así que rango requerido y estado quedan null; sin marcas de validez hasta EVA-05.
/// </summary>
internal sealed class PerfilCalculadoProvisorio(IPsicometriaRepositorio repo) : IPerfilCalculadoLectura
{
    public async Task<PerfilCalculadoIA?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default)
    {
        var ev = await repo.ObtenerEvaluacionCompletaAsync(evaluacionId, ct);
        if (ev is null) return null;

        var dimensiones = (await repo.ObtenerInstrumentosCompletosAsync(ev.Instrumentos.Select(i => i.InstrumentoId).ToList(), ct))
            .SelectMany(i => i.Dimensiones)
            .ToDictionary(d => d.Id);

        var perfil = ev.Puntajes
            .Where(p => p.Nivel == NivelesPuntaje.Dimension && p.DimensionId is not null && dimensiones.ContainsKey(p.DimensionId.Value))
            .Select(p =>
            {
                var dim = dimensiones[p.DimensionId!.Value];
                var descriptor = dim.Baremos.FirstOrDefault(b => p.ValorBruto >= b.PuntajeDesde && p.ValorBruto <= b.PuntajeHasta)?.Descriptor;
                return new DimensionAnonimaIA(dim.Codigo, dim.Nombre, p.ValorBruto, p.Percentil, descriptor);
            })
            .ToList();

        return new PerfilCalculadoIA(ev.Estado == EstadosEvaluacion.Corregida, perfil, []);
    }
}

/// <summary>C-2 provisorio hasta GES-03/GES-04: lee la postulación existente; todavía no hay empresas.</summary>
internal sealed class PostulacionLecturaProvisoria(IPsicometriaRepositorio repo) : IPostulacionLectura
{
    public async Task<PostulacionLecturaDto?> ObtenerAsync(Guid postulacionId, CancellationToken ct = default) =>
        await repo.ObtenerPostulacionAsync(postulacionId, ct) is { } p
            ? new PostulacionLecturaDto(p.Id, p.PuestoId, null, p.CandidatoId, p.ReclutadorId, p.Estado)
            : null;
}

/// <summary>C-5 provisorio hasta GES-06: deja la acción en el log. El detalle nunca trae datos personales.</summary>
internal sealed class AuditoriaProvisoria(ILogger<AuditoriaProvisoria> log) : IAuditoriaRegistro
{
    public Task RegistrarAsync(string accion, string entidad, Guid entidadId, string detalle, CancellationToken ct = default)
    {
        log.LogInformation("Auditoría {Accion} {Entidad} {EntidadId}: {Detalle}", accion, entidad, entidadId, detalle);
        return Task.CompletedTask;
    }
}

/// <summary>InformeIA en memoria hasta IA-03 (persistencia con EF): se pierde al reiniciar la API.</summary>
internal sealed class InformeIAEnMemoria : IInformeIARepositorio
{
    private readonly ConcurrentDictionary<Guid, InformeIAGuardado> informes = new();

    public Task<InformeIAGuardado?> ObtenerAsync(Guid evaluacionId, CancellationToken ct = default) =>
        Task.FromResult(informes.GetValueOrDefault(evaluacionId));

    public Task GuardarAsync(InformeIAGuardado informe, CancellationToken ct = default)
    {
        informes[informe.EvaluacionId] = informe;
        return Task.CompletedTask;
    }
}

/// <summary>Registro de SolicitudIA vacío: se completa en IA-05.</summary>
internal sealed class RegistroSolicitudesIAVacio : IRegistroSolicitudesIA
{
    public Task RegistrarAsync(SolicitudIARegistro solicitud, CancellationToken ct = default) => Task.CompletedTask;
}
