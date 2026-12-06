using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

[Authorize]
public sealed class CumplimientoController(ContextoPoliCroupier db, CicloComercial ciclo, ComercioSimulado comercio,
    RegistroAuditoria auditoria, RestriccionesCuenta restricciones, UserManager<Usuario> usuarios,
    RegistroNotificaciones avisos) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirmar(int id, byte paso, string? observaciones, CancellationToken token)
    {
        observaciones = observaciones?.Trim();
        if (paso is < 1 or > 4 || observaciones?.Length > 500)
            return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var fila = await db.Set<CumplimientoOperacionSimulada>().FindAsync([id], token);
        var operacion = await db.Set<OperacionSimulada>().FindAsync([id], token);
        if (fila is null || operacion is not { TipoOperacion: 1 or 2 })
            return NotFound();
        var partes = await db.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id).ToListAsync(token);
        var comprador = partes.Single(p => p.FuncionParticipante is 1 or 3).UsuarioId;
        var vendedor = partes.Single(p => p.FuncionParticipante == 2).UsuarioId;
        var administracion = User.IsInRole(InicializacionRoles.Administrador);
        var participante = paso is 2 or 4 ? vendedor : comprador;
        if (await CompatibilidadRoles.EsPersonalAsync(db, Cuenta, token) && (Cuenta == comprador || Cuenta == vendedor))
            return Forbid();
        if (!administracion && Cuenta != participante)
            return Forbid();
        var confirmacionAdministrativa = paso == 4 && Cuenta != vendedor;
        if (confirmacionAdministrativa && string.IsNullOrWhiteSpace(observaciones))
            return BadRequest("Justifica la confirmación administrativa.");

        // Pagar, enviar y recibir cumplen obligaciones adquiridas; usan elegibilidad de sesión.
        var ahora = comercio.Ahora;
        var valido = paso switch
        {
            1 => fila.PagadaEn is null && CicloComercial.EnPlazo(ahora, fila.PagoVenceEn),
            2 => fila.PagoHabilitaEnvio && fila.EnviadaEn is null && CicloComercial.EnPlazo(ahora, fila.EnvioVenceEn),
            4 => fila.PagadaEn is not null && !fila.PagoHabilitaEnvio,
            _ => fila.EnviadaEn is not null && fila.EntregadaEn is null && CicloComercial.EnPlazo(ahora, fila.EntregaVenceEn)
        };
        if (!valido || operacion.EstadoOperacion != 1)
        {
            TempData["ErrorCumplimiento"] = "La etapa ya se confirmó, no está habilitada o venció. Consulta el estado de la operación.";
            return RedirectToAction("Detalle", "Operaciones", new { id });
        }

        ciclo.RegistrarHito(fila, operacion, paso, Cuenta, ahora);
        var evento = new EventoAuditoria { AccionCodigo = paso == 4 ? (short)(confirmacionAdministrativa ? 228 : 227) : (short)(212 + paso), ActorUsuarioId = Cuenta,
            OperacionAfectadaId = id, JustificacionHistorica = string.IsNullOrWhiteSpace(observaciones) ? null : observaciones };
        auditoria.Agregar(evento);
        var mensaje = paso switch { 1 => "Pago simulado registrado. Está pendiente de confirmación.", 2 => "Envío simulado registrado.",
            4 => confirmacionAdministrativa ? "La Administración confirmó el pago simulado." : "El vendedor confirmó el pago simulado.",
            _ => "Entrega simulada confirmada." };
        await ciclo.NotificarAsync(evento, paso is 2 or 4 ? comprador : vendedor, mensaje, token);
        await tx.CommitAsync(token);
        TempData["ConfirmacionOperacion"] = mensaje;
        return RedirectToAction("Detalle", "Operaciones", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> RegistrarResultadoNoConfirmado(int id, byte paso, string? justificacion, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (paso is < 1 or > 3 || justificacion is not { Length: > 0 and <= 500 })
            return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (await restricciones.BloquearAsync(Cuenta, token) is not { EstadoCuenta: 1 } actor
            || !await usuarios.IsInRoleAsync(actor, InicializacionRoles.Administrador))
            return Forbid();
        var fila = await db.Set<CumplimientoOperacionSimulada>().FindAsync([id], token);
        if (fila is null)
            return NotFound();
        var pendiente = paso switch
        {
            1 => fila.PagadaEn is null,
            2 => fila.PagoHabilitaEnvio && fila.EnviadaEn is null,
            _ => fila.EnviadaEn is not null && fila.EntregadaEn is null
        };
        if (!pendiente)
            return Conflict("El hito ya se confirmó o todavía no está habilitado.");
        var evento = new EventoAuditoria { AccionCodigo = (short)(223 + paso),
            ActorUsuarioId = Cuenta, OperacionAfectadaId = id, JustificacionHistorica = justificacion };
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        var partes = await db.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id)
            .Select(p => p.UsuarioId).ToListAsync(token);
        foreach (var parte in partes)
            await avisos.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                DestinatarioUsuarioId = parte, MensajeConservado = "Se registró un resultado simulado no confirmado. Consulta la operación." }, token);
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction("Detalle", "Operaciones", new { id });
    }

    [HttpGet, Authorize(Roles = InicializacionRoles.Moderador)]
    public async Task<IActionResult> Casos(CancellationToken token)
    {
        var casos = await db.Set<CasoIncumplimiento>().AsNoTracking().OrderByDescending(c => c.DetectadoEn).Take(100).ToListAsync(token);
        var operaciones = casos.Where(c => c.ResponsableId == Cuenta).Select(c => c.OperacionId).ToArray();
        ViewData["ReportesRelacionados"] = await db.Set<Reporte>().AsNoTracking()
            .Where(r => r.TipoCasoIncumplimiento != null && r.OperacionReportadaId != null
                && operaciones.Contains(r.OperacionReportadaId.Value)).ToListAsync(token);
        return View(casos);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Moderador)]
    public async Task<IActionResult> Revisar(int id, byte tipo, string? decision, CancellationToken token)
    {
        decision = decision?.Trim();
        if (decision?.Length > 1000)
            return BadRequest();
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (await restricciones.BloquearAsync(Cuenta, token) is not { EstadoCuenta: 1 } actor
            || !await usuarios.IsInRoleAsync(actor, InicializacionRoles.Moderador))
            return Forbid();
        var caso = await db.Set<CasoIncumplimiento>().FindAsync([id, tipo], token);
        if (caso is null)
            return NotFound();
        if (caso.CerradoEn is not null || (caso.ResponsableId != null && caso.ResponsableId != Cuenta))
            return Conflict();
        if (caso.ResponsableId is null && string.IsNullOrEmpty(decision))
            caso.ResponsableId = Cuenta;
        else if (caso.ResponsableId == Cuenta && !string.IsNullOrEmpty(decision))
        {
            caso.Decision = decision;
            caso.CerradoEn = comercio.Ahora;
        }
        else return Conflict();
        var evento = new EventoAuditoria { AccionCodigo = caso.CerradoEn is null ? (short)217 : (short)218,
            ActorUsuarioId = Cuenta, OperacionAfectadaId = id,
            JustificacionHistorica = $"Caso de clase {tipo}. {caso.Decision ?? "Tomado para revisión."}" };
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        if (caso.CerradoEn != null)
        {
            var destinatarios = await db.Set<Reporte>().Where(r => r.OperacionReportadaId == id && r.TipoCasoIncumplimiento == tipo)
                .Select(r => r.DenuncianteUsuarioId).Union(db.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id)
                    .Select(p => p.UsuarioId)).ToListAsync(token);
            foreach (var destinatario in destinatarios)
                await avisos.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                    DestinatarioUsuarioId = destinatario, MensajeConservado = "Concluyó la revisión humana del incumplimiento simulado." }, token);
            await db.SaveChangesAsync(token);
        }
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Casos));
    }
}
