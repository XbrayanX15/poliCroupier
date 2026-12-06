using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ComercioSimulado(ContextoPoliCroupier db, RegistroAuditoria auditoria, TimeProvider reloj,
    RegistroNotificaciones notificaciones)
{
    public DateTime Ahora => new(reloj.GetUtcNow().UtcTicks / TimeSpan.TicksPerMillisecond * TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);

    public Task CoordinarAsync(CancellationToken token) => db.Database.ExecuteSqlRawAsync("""
        DECLARE @resultado int;
        EXEC @resultado = sp_getapplock @Resource=N'PoliCroupier.Comercio', @LockMode='Exclusive',
            @LockOwner='Transaction', @LockTimeout=10000;
        IF @resultado < 0 THROW 50002, 'No se pudo coordinar el cambio comercial.', 1;
        """, token);

    public async Task<OperacionSimulada> CrearOperacionAsync(byte tipo, byte estado, string descripcion,
        CancellationToken token, params (string Usuario, byte Funcion)[] participantes)
    {
        var operacion = new OperacionSimulada { TipoOperacion = tipo, EstadoOperacion = estado,
            IdentificadorOperacion = $"SIM-{Guid.NewGuid():N}", DescripcionSimulacion = descripcion };
        db.Add(operacion);
        await db.SaveChangesAsync(token);
        foreach (var (usuario, funcion) in participantes)
            db.Add(new ParticipacionOperacion { OperacionId = operacion.OperacionId, UsuarioId = usuario, FuncionParticipante = funcion });
        return operacion;
    }

    public async Task CancelarSubastaOcultaAsync(int publicacionId, string actor, CancellationToken token)
    {
        var subasta = await (from s in db.Set<SubastaSimulada>()
            join a in db.Set<ArticuloSimulado>() on s.ArticuloId equals a.ArticuloId
            where a.PublicacionId == publicacionId && s.Estado == 1 select s).SingleOrDefaultAsync(token);
        if (subasta is null)
            return;
        subasta.Estado = 4;
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 211, ActorUsuarioId = actor,
            PublicacionAfectadaId = publicacionId, JustificacionHistorica = $"Subasta {subasta.SubastaId} cancelada al ocultar su publicación." });
    }

    public async Task CerrarVencidasAsync(CancellationToken token)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(token);
        await CoordinarAsync(token);
        var ahora = Ahora;
        var vencidas = await (from s in db.Set<SubastaSimulada>()
            join a in db.Set<ArticuloSimulado>().Include(a => a.Publicacion) on s.ArticuloId equals a.ArticuloId
            where s.Estado == 1 && s.ModalidadSubasta == 1 && s.CierraEn <= ahora
                && a.Publicacion.EstadoVisibilidad == 1 && !a.RevisionRequerida
            orderby s.SubastaId select new { Subasta = s, a.Publicacion }).Take(20).ToListAsync(token);
        foreach (var vencida in vencidas)
        {
            var s = vencida.Subasta;
            var ganadora = await db.Set<PujaSimulada>().Where(p => p.SubastaId == s.SubastaId)
                .OrderByDescending(p => p.Importe).FirstOrDefaultAsync(token);
            if (ganadora is null)
            {
                s.Estado = 3;
                auditoria.Agregar(new EventoAuditoria { AccionCodigo = 208,
                    PublicacionAfectadaId = vencida.Publicacion.PublicacionId });
            }
            else
            {
                var operacion = await CrearOperacionAsync(2, 1, $"Subasta adjudicada: {vencida.Publicacion.Titulo}",
                    token, (vencida.Publicacion.AutorUsuarioId, 2), (ganadora.UsuarioId, 3));
                s.OperacionId = operacion.OperacionId;
                s.Estado = 2;
                db.Add(new CumplimientoOperacionSimulada { OperacionId = operacion.OperacionId,
                    Importe = ganadora.Importe, AcordadaEn = ahora, PagoVenceEn = ahora.AddHours(72) });
                var evento = new EventoAuditoria { AccionCodigo = 207, OperacionAfectadaId = operacion.OperacionId };
                auditoria.Agregar(evento);
                await db.SaveChangesAsync(token);
                await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                    DestinatarioUsuarioId = ganadora.UsuarioId, MensajeConservado = "Ganaste la subasta. Tienes 72 horas para confirmar el pago simulado." }, token);
            }
        }
        await db.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
    }
}
