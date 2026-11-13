using TestRH.Application.Auditoria;
using TestRH.Application.Auth;
using TestRH.Application.Persistencia;
using TestRH.Domain.Auditoria;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Gestion;

/// <summary>
/// Servicio de consentimiento informado y aviso previo de uso de IA (GES-05, RNF-02, contrato C-4).
/// </summary>
public sealed class ConsentimientoService(
    IGestionRepositorio repo,
    ICurrentUser currentUser,
    IAuditoriaRegistro auditoria,
    IUnidadDeTrabajo uow,
    ConsentimientoOptions opciones,
    TimeProvider reloj) : IConsentimientoVerificador
{
    private string VersionVigente =>
        string.IsNullOrWhiteSpace(opciones.VersionTexto)
            ? ConsentimientoInformado.VersionVigente
            : opciones.VersionTexto.Trim();

    public async Task<bool> TieneConsentimientoVigenteAsync(Guid candidatoId, CancellationToken ct = default)
    {
        if (candidatoId == Guid.Empty) return false;
        var vigente = await repo.ObtenerConsentimientoVigenteAsync(candidatoId, VersionVigente, ct);
        return vigente is not null && vigente.AceptaTratamientoDatos && vigente.AceptaUsoIA;
    }

    public async Task<ResultadoGestion<EstadoConsentimientoDto>> ObtenerEstadoActualAsync(CancellationToken ct = default)
    {
        var candidato = await ResolverCandidatoActualAsync(ct);
        if (candidato is null)
            return ResultadoGestion<EstadoConsentimientoDto>.RecursoNoEncontrado();

        var vigente = await repo.ObtenerConsentimientoVigenteAsync(candidato.Id, VersionVigente, ct);
        var aceptado = vigente is not null && vigente.AceptaTratamientoDatos && vigente.AceptaUsoIA;

        return ResultadoGestion<EstadoConsentimientoDto>.Ok(new EstadoConsentimientoDto(
            VersionVigente,
            opciones.TextoTratamientoDatos,
            opciones.TextoAvisoUsoIA,
            aceptado,
            aceptado ? vigente!.FechaHora : null));
    }

    public async Task<ResultadoGestion<EstadoConsentimientoDto>> RegistrarAceptacionAsync(
        RegistrarConsentimientoRequest req,
        CancellationToken ct = default)
    {
        var candidato = await ResolverCandidatoActualAsync(ct);
        if (candidato is null)
            return ResultadoGestion<EstadoConsentimientoDto>.RecursoNoEncontrado();

        var errores = new Dictionary<string, string[]>();
        if (!req.AceptaTratamientoDatos)
            errores["aceptaTratamientoDatos"] = ["Debés aceptar el consentimiento para el tratamiento de tus datos personales."];
        if (!req.AceptaUsoIA)
            errores["aceptaUsoIA"] = ["Debés aceptar el aviso previo sobre el uso de inteligencia artificial con datos anonimizados."];

        if (errores.Count > 0)
            return ResultadoGestion<EstadoConsentimientoDto>.FalloMultiple(errores);

        var existente = await repo.ObtenerConsentimientoVigenteAsync(candidato.Id, VersionVigente, ct);
        if (existente is not null && existente.AceptaTratamientoDatos && existente.AceptaUsoIA)
        {
            return ResultadoGestion<EstadoConsentimientoDto>.Ok(new EstadoConsentimientoDto(
                VersionVigente,
                opciones.TextoTratamientoDatos,
                opciones.TextoAvisoUsoIA,
                true,
                existente.FechaHora));
        }

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var nuevo = ConsentimientoInformado.Registrar(
            candidato.Id,
            req.AceptaTratamientoDatos,
            req.AceptaUsoIA,
            ahora,
            VersionVigente);

        await uow.EjecutarAsync(async ctUow =>
        {
            await repo.AgregarConsentimientoAsync(nuevo, ctUow);
            await auditoria.RegistrarAsync(
                AccionesAuditoria.Creacion,
                nameof(ConsentimientoInformado),
                nuevo.Id,
                $"Operacion=AceptacionConsentimientoInformado;Version={VersionVigente}",
                ctUow);
        }, ct);

        return ResultadoGestion<EstadoConsentimientoDto>.Ok(new EstadoConsentimientoDto(
            VersionVigente,
            opciones.TextoTratamientoDatos,
            opciones.TextoAvisoUsoIA,
            true,
            nuevo.FechaHora));
    }

    private async Task<Candidato?> ResolverCandidatoActualAsync(CancellationToken ct)
    {
        if (currentUser.CandidatoId is { } candId && candId != Guid.Empty)
        {
            var porId = await repo.ObtenerCandidatoAsync(candId, ct);
            if (porId is not null && !porId.Anonimizado) return porId;
        }

        if (currentUser.UsuarioId is { } uid && uid != Guid.Empty)
        {
            var porUsuario = await repo.ObtenerCandidatoPorUsuarioAsync(uid, ct);
            if (porUsuario is not null && !porUsuario.Anonimizado) return porUsuario;
        }

        return null;
    }
}
