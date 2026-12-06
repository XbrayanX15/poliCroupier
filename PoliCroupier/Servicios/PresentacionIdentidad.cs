using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class PresentacionIdentidad(ContextoPoliCroupier db, IdentidadFicticia identidad,
    RegistroAuditoria auditoria, RegistroNotificaciones notificaciones)
{
    // La transacción pertenece al registro o a la presentación autenticada.
    public async Task GuardarAsync(PerfilIdentidad perfil, CancellationToken token)
    {
        var solicitud = new ExpedienteIdentidad { UsuarioId = perfil.UsuarioId, Nombres = perfil.Nombres,
            ApellidoPaterno = perfil.ApellidoPaterno, ApellidoMaterno = perfil.ApellidoMaterno,
            Nacimiento = perfil.Nacimiento, CurpFicticia = $"DEMO-{Guid.NewGuid():N}",
            TarjetaDemo = $"TARJETA-DEMO-{Guid.NewGuid():N}"[..40], PresentadoEn = identidad.Ahora };
        db.Add(solicitud);
        await db.SaveChangesAsync(token);

        db.AddRange(await identidad.GenerarAsync(solicitud.ExpedienteIdentidadId, 1, token),
            await identidad.GenerarAsync(solicitud.ExpedienteIdentidadId, 2, token));
        var evento = new EventoAuditoria { AccionCodigo = 109, ActorUsuarioId = perfil.UsuarioId,
            UsuarioAfectadoId = perfil.UsuarioId,
            JustificacionHistorica = $"Expediente {solicitud.ExpedienteIdentidadId}. Solicitud presentada." };
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = perfil.UsuarioId, MensajeConservado = "Tu expediente ficticio está pendiente de revisión." }, token);
        await db.SaveChangesAsync(token);
    }
}
