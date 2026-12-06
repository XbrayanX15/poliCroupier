using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

[Authorize]
public sealed class ModalidadController(ContextoPoliCroupier db, RestriccionesCuenta restricciones,
    ModalidadesComerciales modalidades) : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Habilitar(byte modalidad, CancellationToken token)
    {
        if (modalidad is < 1 or > 3)
            return BadRequest();
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await using var tx = await db.Database.BeginTransactionAsync(token);
        if (await restricciones.BloquearAsync(id, token) is not { EstadoCuenta: 1 } cuenta
            || await CompatibilidadRoles.EsPersonalAsync(db, id, token)
            || !await restricciones.PuedeParticiparAsync(id, token))
            return Forbid();
        await modalidades.HabilitarAsync(cuenta, modalidad, token);
        await tx.CommitAsync(token);
        return RedirectToAction("Perfil", "Reputacion");
    }
}
