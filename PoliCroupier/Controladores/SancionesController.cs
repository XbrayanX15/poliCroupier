using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

[Authorize]
public sealed class SancionesController(RestriccionesCuenta restricciones, ContextoPoliCroupier contexto, TimeProvider reloj) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Indice(int? antesDe, CancellationToken token)
    {
        var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var advertencias = contexto.Set<SancionAplicada>().AsNoTracking()
            .Where(s => s.UsuarioAdvertidoId == cuenta && s.ReporteAdvertenciaId != null)
            .Select(s => new MedidaUsuario { Folio = s.SancionId, AplicadaEn = s.AplicadaEn,
                Duracion = null, RevocadaEn = s.RevocadaEn, Motivo = null, EsAdvertencia = true });
        var consulta = restricciones.Medidas(cuenta).Concat(advertencias);
        if (antesDe is > 0)
            consulta = consulta.Where(m => m.Folio < antesDe);
        var medidas = await consulta.OrderByDescending(m => m.Folio).Take(26).ToListAsync(token);
        if (medidas.Count == 26)
        {
            medidas.RemoveAt(25);
            ViewData["Siguiente"] = medidas[^1].Folio;
        }
        ViewData["Ahora"] = reloj.GetUtcNow().UtcDateTime;
        return View(medidas);
    }
}
