using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class CicloComercial(ContextoPoliCroupier db, ComercioSimulado comercio, RegistroAuditoria auditoria,
    RegistroNotificaciones avisos, IConfiguration configuracion)
{
    public static bool EnPlazo(DateTime ahora, DateTime? vence) => vence is null || ahora < vence;

    public void Abrir(int operacionId, decimal importe, DateTime ahora, bool subasta) =>
        db.Add(new CumplimientoOperacionSimulada { OperacionId = operacionId, Importe = importe,
            AcordadaEn = ahora, PagoVenceEn = subasta ? ahora.AddHours(72) : null });

    public async Task NotificarAsync(EventoAuditoria evento, string destino, string mensaje, CancellationToken token)
    {
        await db.SaveChangesAsync(token);
        await avisos.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = destino, MensajeConservado = mensaje }, token);
        await db.SaveChangesAsync(token);
    }

    public static byte TipoVencido(CumplimientoOperacionSimulada fila, DateTime ahora)
    {
        if (fila.PagadaEn is null && !EnPlazo(ahora, fila.PagoVenceEn)) return 1;
        if (fila.PagoConfirmadoEn is not null && fila.EnviadaEn is null && !EnPlazo(ahora, fila.EnvioVenceEn)) return 2;
        if (fila.EnviadaEn is not null && fila.EntregadaEn is null && !EnPlazo(ahora, fila.EntregaVenceEn)) return 3;
        return 0;
    }

    public void RegistrarHito(CumplimientoOperacionSimulada fila, OperacionSimulada operacion,
        byte paso, string actor, DateTime ahora)
    {
        if (paso == 1)
        {
            fila.PagadaEn = ahora; fila.ConfirmadorPagoId = actor;
        }
        else if (paso == 4)
        {
            fila.PagoConfirmadoEn = ahora;
            fila.ReceptorPagoId = actor;
            fila.EnvioVenceEn = ahora.AddHours(Math.Clamp(configuracion.GetValue("Cumplimiento:HorasEnvio", 72), 1, 720));
        }
        else if (paso == 2)
        {
            fila.EnviadaEn = ahora; fila.ConfirmadorEnvioId = actor;
            fila.ReferenciaEnvio = $"ENVIO-DEMO-{Guid.NewGuid():N}";
            fila.EntregaVenceEn = ahora.AddDays(Math.Clamp(configuracion.GetValue("Cumplimiento:DiasEntrega", 7), 1, 60));
        }
        else
        {
            fila.EntregadaEn = ahora; fila.ConfirmadorEntregaId = actor;
            operacion.EstadoOperacion = 2;
        }
    }

    public async Task DetectarAsync(CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var ahora = comercio.Ahora;
        for (byte tipo = 1; tipo <= 3; tipo++)
        {
            var pendientes = db.Set<CumplimientoOperacionSimulada>()
                .Where(f => !db.Set<CasoIncumplimiento>().Any(c => c.OperacionId == f.OperacionId && c.Tipo == tipo
                    && c.ConfirmadoAutomaticamenteEn != null));
            var vencidas = tipo switch
            {
                1 => pendientes.Where(f => f.PagadaEn == null && f.PagoVenceEn <= ahora),
                2 => pendientes.Where(f => f.PagoConfirmadoEn != null && f.EnviadaEn == null && f.EnvioVenceEn <= ahora),
                _ => pendientes.Where(f => f.EnviadaEn != null && f.EntregadaEn == null && f.EntregaVenceEn <= ahora)
            };
            foreach (var id in await vencidas.OrderBy(f => f.OperacionId).Select(f => f.OperacionId).Take(20).ToListAsync(token))
            {
                var caso = await db.Set<CasoIncumplimiento>().FindAsync([id, tipo], token);
                if (caso is null)
                {
                    caso = new CasoIncumplimiento { OperacionId = id, Tipo = tipo, DetectadoEn = ahora };
                    db.Add(caso);
                }
                caso.ConfirmadoAutomaticamenteEn = ahora;
                var evento = new EventoAuditoria { AccionCodigo = 216, OperacionAfectadaId = id,
                    JustificacionHistorica = $"Vencimiento simulado. Clase {tipo}." };
                auditoria.Agregar(evento);
                await db.SaveChangesAsync(token);
                var partes = await db.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id)
                    .Select(p => p.UsuarioId).ToListAsync(token);
                foreach (var parte in partes)
                    await avisos.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                        DestinatarioUsuarioId = parte, MensajeConservado = "Un plazo simulado venció. El caso se revisará por moderación." }, token);
            }
        }
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
    }
}

public sealed class ProcesadorCumplimiento(IServiceScopeFactory alcances, ILogger<ProcesadorCumplimiento> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await reloj.WaitForNextTickAsync(token))
        {
            try
            {
                await using var alcance = alcances.CreateAsyncScope();
                await alcance.ServiceProvider.GetRequiredService<CicloComercial>().DetectarAsync(token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                registro.LogError(error, "No se pudo comprobar el cumplimiento simulado.");
            }
        }
    }
}
