using System.Net;
using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TestRH.Application.Gestion;
using TestRH.Domain.Gestion;
using TestRH.Infrastructure.Persistence;

namespace TestRH.Infrastructure.Notificaciones;

public sealed class SmtpOptions
{
    public const string Seccion = "Smtp";

    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string Usuario { get; set; } = "";
    public string Password { get; set; } = "";
    public string Remitente { get; set; } = "no-responder@testrh.local";
    public bool UsarSsl { get; set; } = true;
    public bool ModoSimulado { get; set; } = true;
}

/// <summary>
/// Suscriptor de eventos de reunión que envía avisos por correo electrónico (SMTP) o los simula en desarrollo/pruebas (RF-12, GES-09).
/// </summary>
public sealed class NotificadorCorreoReunion(
    AppDbContext db,
    IOptions<SmtpOptions> opciones,
    ILogger<NotificadorCorreoReunion> log) : IObservadorReunion
{
    public async Task ManejarAsync(EventoReunion evento, CancellationToken ct = default)
    {
        var destinatarios = await db.Users.AsNoTracking()
            .Where(u => evento.ParticipantesUsuarioIds.Contains(u.Id) && u.Email != null)
            .Select(u => u.Email!)
            .ToListAsync(ct);

        var tipoEvento = evento switch
        {
            ReunionCreada => "ReunionProgramada",
            ReunionModificada => "ReunionReprogramada",
            ReunionCancelada => "ReunionCancelada",
            _ => "EventoReunion",
        };

        var cfg = opciones.Value;
        if (cfg.ModoSimulado || string.IsNullOrWhiteSpace(cfg.Host))
        {
            log.LogInformation(
                "Notificación de correo simulada ({TipoEvento}) para reunión {ReunionId} ({Modalidad}, {FechaHora:O}) con {CantidadDestinatarios} destinatarios.",
                tipoEvento,
                evento.ReunionId,
                evento.Modalidad,
                evento.FechaHora,
                destinatarios.Count);
            return;
        }

        using var cliente = new SmtpClient(cfg.Host, cfg.Port)
        {
            EnableSsl = cfg.UsarSsl,
        };

        if (!string.IsNullOrWhiteSpace(cfg.Usuario))
        {
            cliente.Credentials = new NetworkCredential(cfg.Usuario, cfg.Password);
        }

        foreach (var correo in destinatarios)
        {
            using var mensaje = new MailMessage(
                cfg.Remitente,
                correo,
                $"[{tipoEvento}] Reunión {evento.Modalidad} — {evento.FechaHora:dd/MM/yyyy HH:mm} UTC",
                $"Estado de la reunión: {evento.Estado}. Modalidad: {evento.Modalidad}. Fecha y hora: {evento.FechaHora:dd/MM/yyyy HH:mm} UTC.");
            await cliente.SendMailAsync(mensaje, ct);
        }
    }
}

/// <summary>
/// Segundo suscriptor concreto del patrón Observer que registra en la bitácora operativa los cambios de reuniones (RF-12, GES-09).
/// </summary>
public sealed class RegistradorBitacoraReunion(ILogger<RegistradorBitacoraReunion> log) : IObservadorReunion
{
    public Task ManejarAsync(EventoReunion evento, CancellationToken ct = default)
    {
        log.LogInformation(
            "Bitácora de reunión: evento={TipoEvento}, reunionId={ReunionId}, postulacionId={PostulacionId}, estado={Estado}, participantes={Participantes}",
            evento.GetType().Name,
            evento.ReunionId,
            evento.PostulacionId,
            evento.Estado,
            evento.ParticipantesUsuarioIds.Count);
        return Task.CompletedTask;
    }
}
