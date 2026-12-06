using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

[Authorize]
public sealed class DispositivosController(ContextoPoliCroupier db, RestriccionesCuenta cuentas,
    ConfianzaDispositivo confianza, RegistroAuditoria auditoria) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Indice(CancellationToken token) => View(
        await db.Set<DispositivoConfiable>().Where(d => d.UsuarioId == Cuenta)
        .OrderByDescending(d => d.EmitidoEn).Take(100)
        .Select(d => new DispositivoMostrado(d.DispositivoConfiableId, d.EmitidoEn, d.ExpiraEn, d.RevocadoEn))
        .ToListAsync(token));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Revocar(Guid id, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(token);
        if (await cuentas.BloquearAsync(Cuenta, token) is null)
            return Forbid();
        var dispositivo = await db.Set<DispositivoConfiable>().SingleOrDefaultAsync(
            d => d.DispositivoConfiableId == id && d.UsuarioId == Cuenta, token);
        if (dispositivo is null)
            return NotFound();
        if (dispositivo.RevocadoEn is null)
        {
            dispositivo.RevocadoEn = confianza.Ahora;
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 114, ActorUsuarioId = Cuenta });
            await db.SaveChangesAsync(token);
        }
        await tx.CommitAsync(token);
        if (Request.Cookies[ConfianzaDispositivo.Cookie]?.StartsWith($"{id:N}.", StringComparison.Ordinal) == true)
            Response.Cookies.Delete(ConfianzaDispositivo.Cookie, ConfianzaDispositivo.OpcionesCookie());
        return RedirectToAction(nameof(Indice));
    }
}

public sealed record DispositivoMostrado(Guid Id, DateTime Emitido, DateTime Expira, DateTime? Revocado);
