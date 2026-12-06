using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record ExpedientesPagina(IReadOnlyList<ExpedienteIdentidad> Expedientes, PerfilIdentidad? Perfil, bool Bandeja);

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class IdentidadController(ContextoPoliCroupier db, RestriccionesCuenta restricciones,
    IdentidadFicticia identidad, RegistroAuditoria auditoria, RegistroNotificaciones notificaciones,
    UserManager<Usuario> usuarios, PresentacionIdentidad presentacion) : Controller
{
    private const string Revisores = InicializacionRoles.Moderador + "," + InicializacionRoles.Administrador;
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool EsRevisor => User.IsInRole(InicializacionRoles.Moderador) || User.IsInRole(InicializacionRoles.Administrador);

    [HttpGet]
    public async Task<IActionResult> Indice(bool bandeja, byte? estado, CancellationToken token)
    {
        if (bandeja && !EsRevisor)
            return Forbid();
        var consulta = db.Set<ExpedienteIdentidad>().AsNoTracking().Where(e => bandeja || e.UsuarioId == Cuenta);
        if (bandeja && estado is <= 2)
            consulta = consulta.Where(e => e.Estado == estado);
        var datos = await consulta.OrderByDescending(e => e.ExpedienteIdentidadId).Take(100).ToListAsync(token);
        ViewData["FiltroIdentidad"] = estado;
        var ids = datos.Select(e => e.ExpedienteIdentidadId).ToArray();
        ViewData["DocumentosDisponibles"] = (await db.Set<DocumentoIdentidad>().AsNoTracking()
            .Where(d => ids.Contains(d.ExpedienteIdentidadId))
            .Select(d => new { d.ExpedienteIdentidadId, d.Tipo }).ToListAsync(token))
            .Select(d => (d.ExpedienteIdentidadId, d.Tipo)).ToHashSet();
        if (bandeja)
        {
            ViewData["TotalesIdentidad"] = await db.Set<ExpedienteIdentidad>().AsNoTracking()
                .GroupBy(e => e.Estado).Select(g => new { Estado = g.Key, Total = g.Count() })
                .ToDictionaryAsync(g => g.Estado, g => g.Total, token);
            var revisores = datos.Where(e => e.RevisorId != null).Select(e => e.RevisorId!).Distinct().ToArray();
            ViewData["Revisores"] = await db.Users.AsNoTracking().Where(u => revisores.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        }
        var perfil = bandeja ? null : await db.Set<PerfilIdentidad>().FindAsync([Cuenta], token);
        if (!bandeja)
        {
            var cuenta = await db.Users.AsNoTracking().Where(u => u.Id == Cuenta)
                .Select(u => new { u.EstadoVerificacion, u.FechaActualizacionVerificacion }).SingleAsync(token);
            ViewData["IdentidadAprobada"] = cuenta.EstadoVerificacion == 1;
            ViewData["IdentidadAprobadaEn"] = cuenta.EstadoVerificacion == 1 ? cuenta.FechaActualizacionVerificacion : null;
            ViewData["IdentidadPendiente"] = await consulta.AnyAsync(e => e.Estado == 0, token);
        }
        return View(new ExpedientesPagina(datos, perfil, bandeja));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Presentar(string? nombres, string? paterno, string? materno,
        DateOnly? nacimiento, IFormFile? identificacionDemo, IFormFile? comprobanteDemo, CancellationToken token)
    {
        nombres = nombres?.Trim(); paterno = paterno?.Trim(); materno = materno?.Trim();
        if (nombres is not { Length: > 0 and <= 60 } || paterno is not { Length: > 0 and <= 45 }
            || materno?.Length > 45 || nacimiento is not DateOnly fecha || !identidad.MayorDeEdad(fecha))
            return Error("Indica nombres ficticios y una fecha de nacimiento de una persona mayor de edad.");
        if (!await IdentidadFicticia.ValidarPlantillasAsync(identificacionDemo, comprobanteDemo, token))
            return Error("Adjunta las dos plantillas de demostración intactas o deja que el sistema las genere.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        var cuenta = await restricciones.BloquearAsync(Cuenta, token);
        if (cuenta?.EstadoVerificacion == 1)
            return Error("Tu identidad ya está verificada.");
        if (cuenta is not { EstadoCuenta: 1 } || await db.Set<ExpedienteIdentidad>().AnyAsync(e => e.UsuarioId == Cuenta && e.Estado == 0, token))
            return Error("La cuenta tiene un expediente pendiente o no puede presentar otro.");
        var perfil = await db.Set<PerfilIdentidad>().FindAsync([Cuenta], token);
        if (perfil is null)
        {
            perfil = new PerfilIdentidad { UsuarioId = Cuenta };
            db.Add(perfil);
        }
        perfil.Nombres = nombres; perfil.ApellidoPaterno = paterno; perfil.ApellidoMaterno = materno; perfil.Nacimiento = fecha;
        cuenta.EstadoVerificacion = 0;
        cuenta.FechaActualizacionVerificacion = identidad.Ahora;
        cuenta.ConcurrencyStamp = Guid.NewGuid().ToString();
        await presentacion.GuardarAsync(perfil, token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Revisores)]
    public async Task<IActionResult> Decidir(int id, bool aprobar, string? justificacion, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (justificacion is not { Length: > 0 and <= 1000 })
            return Error("Registra una justificación sin datos personales.", true);
        var propietario = await db.Set<ExpedienteIdentidad>().Where(e => e.ExpedienteIdentidadId == id).Select(e => e.UsuarioId)
            .SingleOrDefaultAsync(token);
        if (propietario is null)
            return NotFound();
        if (propietario == Cuenta)
            return Forbid();
        await using var tx = await db.Database.BeginTransactionAsync(token);
        var actual = await usuarios.FindByIdAsync(Cuenta);
        if (actual is null || !(await usuarios.IsInRoleAsync(actual, InicializacionRoles.Moderador)
            || await usuarios.IsInRoleAsync(actual, InicializacionRoles.Administrador)))
            return Forbid();
        var cuenta = await restricciones.BloquearAsync(propietario, token);
        var expediente = await db.Set<ExpedienteIdentidad>().FindAsync([id], token);
        if (cuenta is null || expediente is not { Estado: 0 })
            return Error("El expediente ya fue decidido.", true);
        expediente.Estado = aprobar ? (byte)1 : (byte)2;
        expediente.Justificacion = justificacion;
        expediente.RevisadoEn = identidad.Ahora;
        expediente.RevisorId = Cuenta;
        cuenta.EstadoVerificacion = expediente.Estado;
        cuenta.FechaActualizacionVerificacion = expediente.RevisadoEn;
        cuenta.ConcurrencyStamp = Guid.NewGuid().ToString();
        var evento = Evento(aprobar ? (short)110 : (short)111, expediente, aprobar ? "Solicitud aprobada." : "Solicitud rechazada.");
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = propietario, MensajeConservado = aprobar ? "Tu identidad ficticia fue verificada."
                : "Tu expediente ficticio fue rechazado. Consulta la decisión en Verificación de identidad." }, token);
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Indice), new { bandeja = true });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Plantilla(byte tipo) => tipo is 1 or 2
        ? File(IdentidadFicticia.Plantilla(tipo), "text/plain", $"identidad-demo-{tipo}.txt")
        : NotFound();

    [HttpGet]
    public async Task<IActionResult> Documento(int id, byte tipo, CancellationToken token)
    {
        var expediente = await db.Set<ExpedienteIdentidad>().FindAsync([id], token);
        if (expediente is null || (expediente.UsuarioId != Cuenta && !EsRevisor))
            return NotFound();
        var documento = await db.Set<DocumentoIdentidad>().FindAsync([id, tipo], token);
        if (documento is null)
            return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        try { return File(identidad.Abrir(documento.ClavePrivada), "text/plain", $"documento-ficticio-{tipo}.txt"); }
        catch (IOException) { return NotFound(); }
    }

    private EventoAuditoria Evento(short codigo, ExpedienteIdentidad expediente, string hecho) => new()
    {
        AccionCodigo = codigo, ActorUsuarioId = Cuenta, UsuarioAfectadoId = expediente.UsuarioId,
        JustificacionHistorica = $"Expediente {expediente.ExpedienteIdentidadId}. {hecho}"
    };

    private IActionResult Error(string mensaje, bool bandeja = false)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Indice), new { bandeja });
    }
}

