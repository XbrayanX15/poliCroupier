using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ProcesadorCorreo(IServiceScopeFactory alcances, CorreoAcceso correo, TimeProvider reloj,
    ILogger<ProcesadorCorreo> registro) : BackgroundService
{
    private static readonly TimeSpan[] Esperas = [TimeSpan.Zero, TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15)];
    private DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var relojBusqueda = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await relojBusqueda.WaitForNextTickAsync(token))
        {
            if (!correo.Disponible)
                continue;
            try
            {
                await using var alcance = alcances.CreateAsyncScope();
                var db = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
                var ahora = Ahora;
                var recuperable = ahora.AddSeconds(-210);
                var primerReintento = ahora.AddMinutes(-1);
                var segundoReintento = ahora.AddMinutes(-5);
                var tercerReintento = ahora.AddMinutes(-15);
                var ids = await db.Set<EntregaCorreo>().AsNoTracking().Where(e => e.ProgramadaEn <= ahora
                    && !db.Set<EventoAuditoria>().Any(a => a.EntregaCorreoAfectadaId == e.NotificacionId
                        && (a.AccionCodigo == 601 || a.AccionCodigo == 602))
                    && !db.Set<IntentoEntregaCorreo>().Any(i => i.NotificacionId == e.NotificacionId
                        && (i.Resultado == 1 || (i.FinalizadoEn == null && i.IniciadoEn > recuperable)))
                    && (!db.Set<IntentoEntregaCorreo>().Any(i => i.NotificacionId == e.NotificacionId)
                        || db.Set<IntentoEntregaCorreo>().Any(i => i.NotificacionId == e.NotificacionId
                            && !db.Set<IntentoEntregaCorreo>().Any(siguiente => siguiente.NotificacionId == i.NotificacionId
                                && siguiente.NumeroIntento > i.NumeroIntento)
                            && (i.NumeroIntento == 4 || i.FinalizadoEn == null
                                || (i.NumeroIntento == 1 && i.FinalizadoEn <= primerReintento)
                                || (i.NumeroIntento == 2 && i.FinalizadoEn <= segundoReintento)
                                || (i.NumeroIntento == 3 && i.FinalizadoEn <= tercerReintento)))
                        || !db.Set<NotificacionInterna>().Any(n => n.NotificacionId == e.NotificacionId
                            && db.Users.Any(u => u.Id == n.DestinatarioUsuarioId && u.Email == e.CorreoDestino))))
                    .OrderBy(e => e.ProgramadaEn).ThenBy(e => e.NotificacionId).Select(e => e.NotificacionId)
                    .Take(50).ToListAsync(token);
                foreach (var id in ids)
                {
                    try { await ProcesarAsync(id, token); }
                    catch (Exception ex) when (!token.IsCancellationRequested)
                    {
                        registro.LogError(ex, "No se pudo procesar la entrega {Entrega}.", id);
                    }
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                registro.LogError(ex, "No se pudo consultar la cola de correo.");
            }
        }
    }

    private async Task ProcesarAsync(int id, CancellationToken token)
    {
        await using var alcance = alcances.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
        var auditoria = alcance.ServiceProvider.GetRequiredService<RegistroAuditoria>();
        var aviso = await (from n in db.Set<NotificacionInterna>()
            join e in db.Set<EventoAuditoria>() on n.EventoAuditoriaId equals e.EventoAuditoriaId
            where n.NotificacionId == id
            select new
            {
                n.DestinatarioUsuarioId, e.AccionCodigo, e.OcurridoEn,
                Variante = e.AccionCodigo == 301 && e.ActorUsuarioId != n.DestinatarioUsuarioId
                    || e.AccionCodigo == 303 && db.Set<IntercambioInformacionReporte>().Any(i =>
                        i.ReporteId == e.ReporteAfectadoId && i.NumeroIntercambio == e.NumeroIntercambioContexto
                        && i.UsuarioReportadoDestinatarioId == n.DestinatarioUsuarioId),
                Aprobada = e.AccionCodigo != 220 ? (bool?)null
                    : n.MensajeConservado == "Tu artículo fue aprobado en la revisión comercial." ? true
                    : n.MensajeConservado == "Tu artículo fue rechazado. Consulta la decisión en Mis artículos en revisión." ? false
                    : null
            }).SingleAsync(token);
        var destinatario = aviso.DestinatarioUsuarioId;

        byte numero;
        DateTime inicio;
        string destino;
        await using (var transaccion = await db.Database.BeginTransactionAsync(token))
        {
            var cuenta = await alcance.ServiceProvider.GetRequiredService<RestriccionesCuenta>().BloquearAsync(destinatario, token);
            var entrega = await BloquearEntregaAsync(db, id, token);
            var previo = await db.Set<IntentoEntregaCorreo>().Where(i => i.NotificacionId == id)
                .OrderByDescending(i => i.NumeroIntento).FirstOrDefaultAsync(token);
            if (previo?.Resultado == 1 || await EsTerminalAsync(db, id, token))
                return;
            var ahora = Ahora;
            if (previo is { FinalizadoEn: null })
            {
                if (ahora < previo.IniciadoEn.AddSeconds(210))
                    return;
                Finalizar(previo, 3, "Resultado no confirmado antes del umbral de recuperación.", ahora);
            }
            if (previo?.NumeroIntento == 4 || !string.Equals(cuenta?.Email, entrega.CorreoDestino, StringComparison.Ordinal))
            {
                Terminal(auditoria, id, previo?.NumeroIntento == 4 ? (short)601 : (short)602);
                await db.SaveChangesAsync(token);
                await transaccion.CommitAsync(token);
                return;
            }
            if (previo?.FinalizadoEn is DateTime fin && ahora < fin.Add(Esperas[previo.NumeroIntento]))
            {
                await db.SaveChangesAsync(token);
                await transaccion.CommitAsync(token);
                return;
            }
            numero = (byte)((previo?.NumeroIntento ?? 0) + 1);
            inicio = ahora;
            destino = entrega.CorreoDestino;
            db.Add(new IntentoEntregaCorreo { NotificacionId = id, NumeroIntento = numero, IniciadoEn = inicio });
            await db.SaveChangesAsync(token);
            await transaccion.CommitAsync(token);
        }

        db.ChangeTracker.Clear();
        var vigente = await db.Users.Where(u => u.Id == destinatario).Select(u => new { u.Email, u.NombreVisible }).SingleAsync(token);
        var presupuesto = inicio.AddSeconds(90) - Ahora;
        byte resultado;
        string? motivo;
        if (!string.Equals(vigente.Email, destino, StringComparison.Ordinal) || destino.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
        {
            resultado = 2;
            motivo = "La dirección dejó de estar autorizada antes del envío.";
        }
        else if (presupuesto <= TimeSpan.Zero)
        {
            resultado = 2;
            motivo = "El presupuesto de procesamiento se agotó antes del envío.";
        }
        else
        {
            var limite = presupuesto < TimeSpan.FromSeconds(30) ? presupuesto : TimeSpan.FromSeconds(30);
            try
            {
                await correo.EnviarNotificacionAsync(destino, aviso.AccionCodigo, aviso.OcurridoEn, vigente.NombreVisible,
                    aviso.Variante, aviso.Aprobada, limite, token);
                resultado = 1;
                motivo = null;
            }
            catch (SmtpFailedRecipientException)
            {
                resultado = 2;
                motivo = "El servidor no aceptó el destinatario.";
            }
            catch (Exception ex) when (!token.IsCancellationRequested && ex is SmtpException or OperationCanceledException)
            {
                resultado = 3;
                motivo = "No se pudo confirmar la aceptación por el servidor.";
            }
        }

        await using var confirmacion = await db.Database.BeginTransactionAsync(token);
        var usuario = await alcance.ServiceProvider.GetRequiredService<RestriccionesCuenta>().BloquearAsync(destinatario, token);
        var registroEntrega = await BloquearEntregaAsync(db, id, token);
        var intento = await db.Set<IntentoEntregaCorreo>().FindAsync([id, numero], token);
        if (intento is null || intento.FinalizadoEn is not null || await EsTerminalAsync(db, id, token))
            return;
        Finalizar(intento, resultado, motivo, Ahora);
        if (resultado != 1)
        {
            if (numero == 4)
                Terminal(auditoria, id, 601);
            else if (!string.Equals(usuario?.Email, registroEntrega.CorreoDestino, StringComparison.Ordinal))
                Terminal(auditoria, id, 602);
        }
        await db.SaveChangesAsync(token);
        await confirmacion.CommitAsync(token);
    }

    private static Task<EntregaCorreo> BloquearEntregaAsync(ContextoPoliCroupier db, int id, CancellationToken token) =>
        db.Set<EntregaCorreo>().FromSqlInterpolated(
            $"SELECT * FROM dbo.EntregaCorreo WITH (UPDLOCK, HOLDLOCK) WHERE NotificacionId = {id}").SingleAsync(token);

    private static Task<bool> EsTerminalAsync(ContextoPoliCroupier db, int id, CancellationToken token) =>
        db.Set<EventoAuditoria>().AnyAsync(a => a.EntregaCorreoAfectadaId == id && (a.AccionCodigo == 601 || a.AccionCodigo == 602), token);

    private static void Finalizar(IntentoEntregaCorreo intento, byte resultado, string? motivo, DateTime hora)
    {
        intento.Resultado = resultado;
        intento.MotivoFallo = motivo;
        intento.FinalizadoEn = hora < intento.IniciadoEn ? intento.IniciadoEn : hora;
    }

    private static void Terminal(RegistroAuditoria auditoria, int id, short accion)
    {
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = accion, EntregaCorreoAfectadaId = id,
            JustificacionHistorica = accion == 602 ? "La dirección histórica dejó de estar autorizada." : null });
    }
}
