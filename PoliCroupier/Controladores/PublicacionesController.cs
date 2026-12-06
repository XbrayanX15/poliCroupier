using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Controladores;

[Authorize]
public sealed class PublicacionesController(ContextoPoliCroupier contexto, RegistroAuditoria auditoria) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Indice(string? buscar, int? antesDe, CancellationToken token)
    {
        var consulta = contexto.Set<PublicacionSimulada>().AsNoTracking().Where(p => p.EstadoVisibilidad == 1);
        if (!string.IsNullOrWhiteSpace(buscar))
            consulta = consulta.Where(p => p.Titulo.Contains(buscar));
        if (antesDe is > 0)
            consulta = consulta.Where(p => p.PublicacionId < antesDe);
        var resultados = await consulta.OrderByDescending(p => p.PublicacionId).Take(26).ToListAsync(token);
        if (resultados.Count == 26)
        {
            resultados.RemoveAt(25);
            ViewData["Siguiente"] = resultados[^1].PublicacionId;
        }
        ViewData["Buscar"] = buscar;
        var ids = resultados.Select(p => p.PublicacionId).ToArray();
        var autores = resultados.Select(p => p.AutorUsuarioId).Distinct().ToArray();
        ViewData["Autores"] = await contexto.Users.AsNoTracking().Where(u => autores.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        ViewData["FichasAdministrativas"] = await MercadoController.ConsultarArticulos(contexto)
            .Where(f => ids.Contains(f.Articulo.PublicacionId))
            .ToDictionaryAsync(f => f.Articulo.PublicacionId, token);
        return View(resultados);
    }

    [HttpGet, Authorize(Roles = InicializacionRoles.Administrador)]
    public IActionResult Nueva() => View();

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Nueva(string? titulo, string? descripcion, string? correo, CancellationToken token)
    {
        titulo = titulo?.Trim();
        descripcion = descripcion?.Trim();
        var normalizado = correo?.Trim().ToUpperInvariant();
        if (titulo is not { Length: > 0 and <= 150 } || descripcion is not { Length: > 0 and <= 2000 }
            || normalizado is not { Length: > 0 and <= 256 })
        {
            ModelState.AddModelError("", "Revisa el título, el correo y la descripción.");
            return View();
        }

        var autor = await contexto.Users.Where(u => u.NormalizedEmail == normalizado).Select(u => u.Id).SingleOrDefaultAsync(token);
        if (autor is null)
        {
            ModelState.AddModelError("", "La cuenta autora no existe.");
            return View();
        }

        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var publicacion = new PublicacionSimulada { AutorUsuarioId = autor, Titulo = titulo,
            Descripcion = descripcion, EstadoVisibilidad = 1 };
        contexto.Add(publicacion);
        await contexto.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 202, ActorUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            PublicacionAfectadaId = publicacion.PublicacionId });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }
}
