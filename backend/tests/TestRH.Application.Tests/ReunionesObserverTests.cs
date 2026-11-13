using TestRH.Application.Gestion;
using TestRH.Domain.Gestion;

namespace TestRH.Application.Tests;

public sealed class ReunionesObserverTests
{
    [Fact]
    public async Task PublicadorEventosReunion_notifica_todos_los_suscriptores_y_aisla_fallos_individuales()
    {
        var postulacionId = Guid.NewGuid();
        var (reunion, evCreada) = Reunion.Programar(
            postulacionId,
            DateTime.UtcNow.AddDays(2),
            ModalidadesReunion.Virtual,
            [Guid.NewGuid(), Guid.NewGuid()]);

        var evModificada = reunion.Reprogramar(DateTime.UtcNow.AddDays(3), ModalidadesReunion.Presencial);
        var evCancelada = reunion.Cancelar();

        var obsOk1 = new ObservadorRegistro();
        var obsFalla = new ObservadorFallido();
        var obsOk2 = new ObservadorRegistro();
        var erroresCapturados = new List<Exception>();

        var publicador = new PublicadorEventosReunion(
            [obsOk1, obsFalla, obsOk2],
            (ex, _) => erroresCapturados.Add(ex));

        await publicador.PublicarAsync(evCreada);
        await publicador.PublicarAsync(evModificada);
        await publicador.PublicarAsync(evCancelada);

        Assert.Equal(3, obsOk1.EventosRecibidos.Count);
        Assert.Equal(3, obsOk2.EventosRecibidos.Count);
        Assert.IsType<ReunionCreada>(obsOk1.EventosRecibidos[0]);
        Assert.IsType<ReunionModificada>(obsOk1.EventosRecibidos[1]);
        Assert.IsType<ReunionCancelada>(obsOk1.EventosRecibidos[2]);
        Assert.Equal(3, erroresCapturados.Count);
    }

    private sealed class ObservadorRegistro : IObservadorReunion
    {
        public List<EventoReunion> EventosRecibidos { get; } = [];

        public Task ManejarAsync(EventoReunion evento, CancellationToken ct = default)
        {
            EventosRecibidos.Add(evento);
            return Task.CompletedTask;
        }
    }

    private sealed class ObservadorFallido : IObservadorReunion
    {
        public Task ManejarAsync(EventoReunion evento, CancellationToken ct = default) =>
            throw new InvalidOperationException("Servidor SMTP no disponible.");
    }
}
