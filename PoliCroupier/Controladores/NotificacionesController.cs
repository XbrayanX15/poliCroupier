using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Controladores;

public sealed record NotificacionMostrada(int Folio, DateTime Fecha, string? Mensaje, int? Operacion, short Accion, bool ConfirmacionLocal, DateTime? FechaLectura,
    int? SolicitudReporte, int? NumeroSolicitud)
{
    public string Icono => Accion switch
    {
        103 => "escudo", 110 or 111 => "identidad", 204 => "bolsa", 213 or 227 or 228 => "actividad", 214 or 215 or 220 => "caja",
        >= 301 and <= 309 => "bandera", >= 401 and < 500 => "escudo",
        >= 501 and < 600 => "estrella", _ => "dialogo"
    };
    public string Titulo => Accion switch
    {
        103 => "Bloqueo temporal de acceso",
        110 or 111 => "Verificación de identidad",
        204 => "Compra simulada",
        213 => "Pago registrado",
        227 or 228 => "Pago confirmado",
        214 => "Envío registrado",
        215 => "Operación completada",
        220 => "Revisión comercial",
        >= 301 and <= 309 => "Seguimiento de reporte",
        >= 401 and < 500 => "Sanciones y políticas",
        >= 501 and < 600 => "Reputación",
        _ => "Notificación"
    };
}

[Authorize]
public sealed class NotificacionesController(ContextoPoliCroupier contexto, TimeProvider reloj) : Controller
{
    private IQueryable<NotificacionInterna> Propias => contexto.Set<NotificacionInterna>()
        .Where(a => a.DestinatarioUsuarioId == User.FindFirstValue(ClaimTypes.NameIdentifier));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Indice(int? antesDe, CancellationToken token, int? aviso = null, bool sinLeer = false, bool leidas = false)
    {
        leidas = leidas && !sinLeer && aviso is null;
        var consulta = Consultar(antesDe, aviso, sinLeer && aviso is null, leidas);
        ViewData["SinLeer"] = sinLeer && aviso is null;
        ViewData["Leidas"] = leidas;
        if (aviso is null)
        {
            var cantidades = await Propias.GroupBy(n => n.FechaLectura != null)
                .Select(g => new { Leida = g.Key, Total = g.Count() }).ToDictionaryAsync(x => x.Leida, x => x.Total, token);
            ViewData["TotalLeidas"] = cantidades.GetValueOrDefault(true);
            ViewData["TotalSinLeer"] = cantidades.GetValueOrDefault(false);
        }
        if (aviso.HasValue)
        {
            ViewData["AvisoIndividual"] = true;
        }
        var notificaciones = await consulta.Take(26).ToListAsync(token);
        if (aviso.HasValue && notificaciones.Count == 0)
            return NotFound();
        if (notificaciones.Count == 26)
        {
            notificaciones.RemoveAt(25);
            ViewData["Siguiente"] = notificaciones[^1].Folio;
        }
        return View(notificaciones);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Recientes(CancellationToken token)
    {
        var recientes = await Consultar(null).Take(6).ToListAsync(token);
        var sinLeer = await Propias.CountAsync(a => a.FechaLectura == null, token);
        return Json(new { sinLeer, avisos = recientes.Select(a => new
        {
            a.Folio, a.Titulo, a.Mensaje, a.ConfirmacionLocal, Fecha = DateTime.SpecifyKind(a.Fecha, DateTimeKind.Utc),
            Leida = a.FechaLectura.HasValue
        }) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Leer(int? id, bool abrir, bool sinLeer, CancellationToken token, bool leidas = false)
    {
        if (abrir && !id.HasValue)
            return BadRequest();
        var destino = id.HasValue ? Propias.Where(a => a.NotificacionId == id) : Propias;
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var actualizadas = await destino.Where(a => a.FechaLectura == null)
            .ExecuteUpdateAsync(a => a.SetProperty(n => n.FechaLectura, ahora), token);
        if (id.HasValue && actualizadas == 0 && !await destino.AnyAsync(token))
            return NotFound();
        return RedirectToAction(nameof(Indice), new { aviso = abrir ? id : null, sinLeer, leidas });
    }

    private IQueryable<NotificacionMostrada> Consultar(int? antesDe, int? folio = null, bool sinLeer = false, bool leidas = false)
    {
        var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return from aviso in contexto.Set<NotificacionInterna>().AsNoTracking()
            join evento in contexto.Set<EventoAuditoria>() on aviso.EventoAuditoriaId equals evento.EventoAuditoriaId
            where aviso.DestinatarioUsuarioId == usuarioId && (!sinLeer || aviso.FechaLectura == null)
                && (!leidas || aviso.FechaLectura != null)
                && (folio == null || aviso.NotificacionId == folio)
                && (antesDe == null || aviso.NotificacionId < antesDe)
            orderby aviso.NotificacionId descending
            select new NotificacionMostrada(aviso.NotificacionId, evento.OcurridoEn, aviso.MensajeConservado
                ?? contexto.Set<AvisoEntreResponsables>().Where(a => a.AvisoId == evento.AvisoAfectadoId
                    && a.DestinatarioUsuarioId == usuarioId).Select(a => a.TextoAviso).FirstOrDefault(),
                contexto.Set<ParticipacionOperacion>().Any(p => p.OperacionId == evento.OperacionAfectadaId
                    && p.UsuarioId == usuarioId) ? evento.OperacionAfectadaId : null, evento.AccionCodigo,
                evento.AccionCodigo == 301 && evento.ActorUsuarioId == usuarioId, aviso.FechaLectura,
                (evento.AccionCodigo == 303 || evento.AccionCodigo == 309) && contexto.Set<IntercambioInformacionReporte>()
                    .Any(i => i.ReporteId == evento.ReporteAfectadoId && i.NumeroIntercambio == evento.NumeroIntercambioContexto
                        && i.UsuarioReportadoDestinatarioId == usuarioId) ? evento.ReporteAfectadoId : null,
                evento.NumeroIntercambioContexto);
    }
}
