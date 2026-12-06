using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Controladores;

public sealed record DetalleEvento(EventoAuditoria Evento, IReadOnlyList<DetalleCambioAuditoria> Cambios);

[Authorize(Roles = InicializacionRoles.Administrador)]
public sealed class AuditoriaController(ContextoPoliCroupier contexto) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Indice(int? antesDe, short? accion, CancellationToken cancelacion)
    {
        var eventos = contexto.Set<EventoAuditoria>().AsNoTracking();
        if (antesDe is int limite)
            eventos = eventos.Where(evento => evento.EventoAuditoriaId < limite);
        if (accion is short codigo)
            eventos = eventos.Where(evento => evento.AccionCodigo == codigo);
        ViewData["Accion"] = accion;

        var pagina = await eventos.OrderByDescending(evento => evento.EventoAuditoriaId)
            .Take(26).ToListAsync(cancelacion);
        if (pagina.Count == 26)
        {
            pagina.RemoveAt(25);
            ViewData["Siguiente"] = pagina[^1].EventoAuditoriaId;
        }

        var responsables = pagina.Select(e => e.ActorUsuarioId).OfType<string>().Distinct().ToArray();
        ViewData["ResponsablesAuditoria"] = await contexto.Users.AsNoTracking().Where(u => responsables.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, cancelacion);
        return View(pagina);
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken cancelacion)
    {
        var evento = await contexto.Set<EventoAuditoria>().AsNoTracking()
            .SingleOrDefaultAsync(e => e.EventoAuditoriaId == id, cancelacion);
        if (evento is null)
            return NotFound();
        var cambios = await contexto.Set<DetalleCambioAuditoria>().AsNoTracking()
            .Where(c => c.EventoAuditoriaId == id).OrderBy(c => c.CampoCodigo).ToListAsync(cancelacion);
        return View(new DetalleEvento(evento, cambios));
    }
}
