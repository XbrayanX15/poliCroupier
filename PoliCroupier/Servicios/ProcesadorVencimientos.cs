using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ProcesadorVencimientos(IServiceScopeFactory alcances, TimeProvider reloj,
    ILogger<ProcesadorVencimientos> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var tiempo = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await tiempo.WaitForNextTickAsync(token))
        {
            try
            {
                await using var alcance = alcances.CreateAsyncScope();
                var db = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
                var ahora = reloj.GetUtcNow().UtcDateTime;
                var vencidas = await (from s in db.Set<SancionAplicada>()
                    join p in db.Set<PropuestaSancion>() on s.PropuestaId equals (int?)p.PropuestaId
                    join r in db.Set<ReglaPoliticaSancion>() on p.ReglaPoliticaId equals r.ReglaPoliticaId
                    where s.RevocadaEn == null && s.VencimientoProcesadoEn == null && r.DuracionAutorizada != null
                    && (r.DuracionAutorizada == 1 ? s.AplicadaEn.AddDays(7) :
                        r.DuracionAutorizada == 2 ? s.AplicadaEn.AddDays(14) :
                        r.DuracionAutorizada == 3 ? s.AplicadaEn.AddMonths(1) : s.AplicadaEn.AddMonths(3)) <= ahora
                    orderby s.SancionId select new { s.SancionId, p.UsuarioAfectadoId, r.DuracionAutorizada })
                    .Take(100).ToListAsync(token);

                foreach (var vencida in vencidas)
                {
                    db.ChangeTracker.Clear();
                    await using var transaccion = await db.Database.BeginTransactionAsync(token);
                    var sancion = await db.Set<SancionAplicada>().FromSqlInterpolated(
                        $"SELECT * FROM dbo.SancionAplicada WITH (UPDLOCK, HOLDLOCK) WHERE SancionId = {vencida.SancionId}")
                        .SingleAsync(token);
                    var momento = reloj.GetUtcNow().UtcDateTime;
                    var medida = new MedidaUsuario { Folio = sancion.SancionId, AplicadaEn = sancion.AplicadaEn,
                        Duracion = vencida.DuracionAutorizada, RevocadaEn = sancion.RevocadaEn };
                    if (sancion.RevocadaEn is not null || sancion.VencimientoProcesadoEn is not null
                        || medida.VenceEn is not DateTime fin || momento < fin)
                        continue;
                    sancion.VencimientoProcesadoEn = momento;
                    var evento = new EventoAuditoria { AccionCodigo = 413, SancionAfectadaId = sancion.SancionId };
                    alcance.ServiceProvider.GetRequiredService<RegistroAuditoria>().Agregar(evento);
                    await db.SaveChangesAsync(token);
                    await alcance.ServiceProvider.GetRequiredService<RegistroNotificaciones>().AgregarAsync(
                        new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                            DestinatarioUsuarioId = vencida.UsuarioAfectadoId,
                            MensajeConservado = $"Venció la suspensión {sancion.SancionId}." }, token);
                    await db.SaveChangesAsync(token);
                    await transaccion.CommitAsync(token);
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                registro.LogError(ex, "No se pudo procesar el vencimiento de suspensiones.");
            }
        }
    }
}
