using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record CasoControversia(Controversia Caso, IReadOnlyList<EvidenciaControversia> Evidencias);
public sealed record ContextoControversia(byte Estrellas, string Evaluador, string Evaluado,
    string Operacion, string? Resena);

[Authorize]
public sealed class ControversiasController(RegistroNotificaciones notificaciones, ContextoPoliCroupier contexto, RegistroAuditoria auditoria,
    RepositorioEvidencia evidencias, TimeProvider reloj) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool EsGestor => User.IsInRole(InicializacionRoles.Gestor);

    [HttpGet]
    public async Task<IActionResult> Indice(bool bandeja, int? antesDe, CancellationToken token, bool? resueltas = null, int? caso = null)
    {
        if (bandeja && !EsGestor)
            return Forbid();
        ViewData["EspacioReputacion"] = bandeja;
        ViewData["Resueltas"] = bandeja ? resueltas : null;
        if (bandeja)
        {
            var totales = await contexto.Set<Controversia>().AsNoTracking().GroupBy(c => c.ResueltaEn != null)
                .Select(g => new { Resuelta = g.Key, Total = g.Count() }).ToDictionaryAsync(g => g.Resuelta, g => g.Total, token);
            ViewData["ControversiasPendientes"] = totales.GetValueOrDefault(false);
            ViewData["ControversiasResueltas"] = totales.GetValueOrDefault(true);
        }
        var casos = await (from registro in contexto.Set<Controversia>().AsNoTracking()
            join calificacion in contexto.Set<Calificacion>() on registro.CalificacionId equals calificacion.CalificacionId
            where (bandeja || calificacion.EvaluadoUsuarioId == Cuenta)
                && (antesDe == null || registro.ControversiaId < antesDe)
                && (!bandeja || resueltas == null || (registro.ResueltaEn != null) == resueltas)
                && (!bandeja || caso == null || registro.ControversiaId == caso)
            orderby registro.ControversiaId descending
            select registro).Take(26).ToListAsync(token);
        if (casos.Count == 26)
        {
            casos.RemoveAt(25);
            ViewData["Siguiente"] = casos[^1].ControversiaId;
        }
        var ids = casos.Select(c => c.ControversiaId).ToArray();
        var archivos = await contexto.Set<EvidenciaControversia>().AsNoTracking()
            .Where(e => ids.Contains(e.ControversiaId)).ToListAsync(token);
        var calificaciones = casos.Select(c => c.CalificacionId).ToArray();
        ViewData["Calificaciones"] = await (from calificacion in contexto.Set<Calificacion>()
            join evaluador in contexto.Users on calificacion.EvaluadorUsuarioId equals evaluador.Id
            join evaluado in contexto.Users on calificacion.EvaluadoUsuarioId equals evaluado.Id
            join operacion in contexto.Set<OperacionSimulada>() on calificacion.OperacionId equals operacion.OperacionId
            where calificaciones.Contains(calificacion.CalificacionId)
                && (bandeja || calificacion.OcultadaEn == null)
            select new
            {
                calificacion.CalificacionId,
                Detalle = new ContextoControversia(calificacion.Estrellas, evaluador.NombreVisible, evaluado.NombreVisible,
                    operacion.DescripcionSimulacion, contexto.Set<Resena>().Where(r => r.CalificacionId == calificacion.CalificacionId
                        && (bandeja || r.OcultadaIndependientementeEn == null)).Select(r => r.TextoResena).FirstOrDefault())
            }).ToDictionaryAsync(c => c.CalificacionId, c => c.Detalle, token);
        if (bandeja)
        {
            var gestores = casos.Select(c => c.GestorResolutorUsuarioId).OfType<string>().Distinct().ToArray();
            ViewData["GestoresResolutores"] = await contexto.Users.Where(u => gestores.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        }
        ViewData["Bandeja"] = bandeja;
        return View(casos.Select(c => new CasoControversia(c, archivos.Where(a => a.ControversiaId == c.ControversiaId).ToArray())).ToArray());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Solicitar(int id, string? motivo, List<IFormFile>? archivos, CancellationToken token)
    {
        motivo = motivo?.Trim();
        if (motivo is not { Length: > 0 and <= 2000 })
            return Error("Indica el motivo de inconformidad.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var calificacion = await BloquearCalificacionAsync(id, token);
        if (calificacion is null || calificacion.EvaluadoUsuarioId != Cuenta)
            return NotFound();
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (ahora < calificacion.PublicadaEn || ahora > calificacion.PublicadaEn.AddHours(168))
            return Error("El plazo de 168 horas ya no está disponible.");
        if (await contexto.Set<Controversia>().AnyAsync(c => c.CalificacionId == id, token))
            return Error("La calificación ya tiene una controversia.");
        try
        {
            using var lote = await evidencias.GuardarAsync(archivos, token);
            var caso = new Controversia { CalificacionId = id, MotivoInconformidad = motivo, PresentadaEn = ahora };
            contexto.Add(caso);
            await contexto.SaveChangesAsync(token);
            byte posicion = 0;
            foreach (var archivo in lote.Archivos)
                contexto.Add(new EvidenciaControversia { ControversiaId = caso.ControversiaId,
                    PosicionEvidencia = ++posicion, UbicacionProtegida = archivo.Clave,
                    FormatoValidado = archivo.Formato, TamanoArchivo = archivo.Tamano });
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 504, ActorUsuarioId = Cuenta,
                ControversiaAfectadaId = caso.ControversiaId, JustificacionHistorica = motivo });
            await contexto.SaveChangesAsync(token);
            lote.Conservar();
            await transaccion.CommitAsync(token);
            return RedirectToAction(nameof(Indice));
        }
        catch (InvalidDataException ex) { return Error(ex.Message); }
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Gestor)]
    public async Task<IActionResult> Resolver(int id, bool ocultar, string? justificacion, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (justificacion is not { Length: > 0 and <= 2000 })
            return Error("La resolución requiere justificación.", true);

        var referencia = await contexto.Set<Controversia>().Where(c => c.ControversiaId == id)
            .Select(c => (int?)c.CalificacionId).SingleOrDefaultAsync(token);
        if (referencia is null)
            return NotFound();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var calificacion = await BloquearCalificacionAsync(referencia.Value, token);
        var caso = await contexto.Set<Controversia>().SingleAsync(c => c.ControversiaId == id, token);
        if (caso.Decision is not null)
            return Error("La controversia ya fue resuelta.", true);

        var ahora = reloj.GetUtcNow().UtcDateTime;
        caso.Decision = ocultar ? (byte)1 : (byte)2;
        caso.JustificacionResolucion = justificacion;
        caso.GestorResolutorUsuarioId = Cuenta;
        caso.ResueltaEn = ahora;
        var evento = new EventoAuditoria { AccionCodigo = 505, ActorUsuarioId = Cuenta,
            ControversiaAfectadaId = id, JustificacionHistorica = justificacion };
        auditoria.Agregar(evento);
        EventoAuditoria? efecto = null;
        if (ocultar && calificacion!.OcultadaEn is null)
        {
            calificacion.OcultadaEn = ahora;
            efecto = new EventoAuditoria { AccionCodigo = 506, ActorUsuarioId = Cuenta,
                CalificacionAfectadaId = calificacion.CalificacionId, ControversiaOrigenId = id,
                JustificacionHistorica = justificacion };
            auditoria.Agregar(efecto);
        }
        await contexto.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = calificacion!.EvaluadoUsuarioId, MensajeConservado = $"Se resolvió la controversia {id}." }, token);
        if (efecto is not null)
            await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = efecto.EventoAuditoriaId,
                DestinatarioUsuarioId = calificacion.EvaluadorUsuarioId, MensajeConservado = "Se ocultó una calificación que publicaste." }, token);
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice), new { bandeja = true });
    }

    [HttpGet]
    public async Task<IActionResult> Evidencia(int id, byte posicion, CancellationToken token)
    {
        var archivo = await (from evidencia in contexto.Set<EvidenciaControversia>()
            join caso in contexto.Set<Controversia>() on evidencia.ControversiaId equals caso.ControversiaId
            join calificacion in contexto.Set<Calificacion>() on caso.CalificacionId equals calificacion.CalificacionId
            where evidencia.ControversiaId == id && evidencia.PosicionEvidencia == posicion
                && (EsGestor || calificacion.EvaluadoUsuarioId == Cuenta)
            select evidencia).AsNoTracking().SingleOrDefaultAsync(token);
        if (archivo is null)
            return NotFound();
        var extension = archivo.FormatoValidado switch { 1 => "jpg", 2 => "png", _ => "pdf" };
        Response.Headers.XContentTypeOptions = "nosniff";
        try { return File(evidencias.Abrir(archivo.UbicacionProtegida), "application/octet-stream", $"evidencia-{id}-{posicion}.{extension}"); }
        catch (FileNotFoundException) { return NotFound(); }
    }

    private Task<Calificacion?> BloquearCalificacionAsync(int id, CancellationToken token) =>
        contexto.Set<Calificacion>().FromSqlInterpolated(
            $"SELECT * FROM dbo.Calificacion WITH (UPDLOCK, HOLDLOCK) WHERE CalificacionId = {id}").SingleOrDefaultAsync(token);

    private IActionResult Error(string mensaje, bool bandeja = false)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Indice), new { bandeja });
    }
}

