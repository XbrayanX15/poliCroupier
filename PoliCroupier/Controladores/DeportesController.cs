using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record FichaDeportiva(EventoDeportivoSimulado Evento, IReadOnlyList<OpcionPronostico> Opciones,
    PronosticoSimulado? Propio, bool PuedePronosticar);

[Authorize]
public sealed class DeportesController(ContextoPoliCroupier db, ComercioSimulado comercio,
    RestriccionesCuenta restricciones, RegistroAuditoria auditoria) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Indice(byte? deporte, int pagina = 1, int? eventoSeleccionado = null, CancellationToken token = default)
    {
        if (pagina is < 1 or > 10000)
            return BadRequest();
        var consulta = db.Set<EventoDeportivoSimulado>().AsNoTracking();
        if (deporte is >= 1 and <= 3)
            consulta = consulta.Where(e => e.Deporte == deporte);
        var eventos = await consulta.OrderBy(e => e.Resultado != null).ThenBy(e => e.ComienzaEn)
            .ThenBy(e => e.EventoDeportivoId).Skip((pagina - 1) * 18).Take(19).ToListAsync(token);
        ViewData["Pagina"] = pagina;
        ViewData["Deporte"] = deporte;
        ViewData["TotalEventos"] = await consulta.CountAsync(token);
        ViewData["Siguiente"] = eventos.Count > 18;
        var visibles = eventos.Take(18).ToList();
        var ids = visibles.Select(e => e.EventoDeportivoId).ToArray();
        var cuotas = (await db.Set<OpcionPronostico>().AsNoTracking()
            .Where(o => ids.Contains(o.EventoDeportivoId)).OrderBy(o => o.NumeroOpcion).ToListAsync(token))
            .ToLookup(o => o.EventoDeportivoId);
        ViewData["Cuotas"] = cuotas;
        var seleccionado = visibles.Find(e => e.EventoDeportivoId == eventoSeleccionado)
            ?? visibles.Find(e => e.Resultado is null && comercio.Ahora < e.CierraEn)
            ?? visibles.FirstOrDefault();
        if (seleccionado is not null)
            ViewData["Ficha"] = await PrepararFichaAsync(seleccionado, cuotas[seleccionado.EventoDeportivoId].ToList(), token);
        return View(visibles);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Detalle(int id, CancellationToken token)
    {
        var evento = await db.Set<EventoDeportivoSimulado>().FindAsync([id], token);
        if (evento is null)
            return NotFound();
        var opciones = await db.Set<OpcionPronostico>().Where(o => o.EventoDeportivoId == id)
            .OrderBy(o => o.NumeroOpcion).ToListAsync(token);
        return View(await PrepararFichaAsync(evento, opciones, token));
    }

    private async Task<FichaDeportiva> PrepararFichaAsync(EventoDeportivoSimulado evento,
        IReadOnlyList<OpcionPronostico> opciones, CancellationToken token)
    {
        var autenticado = User.Identity?.IsAuthenticated == true;
        var propio = autenticado ? await db.Set<PronosticoSimulado>()
            .SingleOrDefaultAsync(p => p.EventoDeportivoId == evento.EventoDeportivoId && p.UsuarioId == Cuenta, token) : null;
        var verificado = autenticado && await db.Users.AnyAsync(u => u.Id == Cuenta && u.EstadoVerificacion == 1, token);
        ViewData["Verificado"] = verificado;
        var permitido = User.IsInRole(InicializacionRoles.Comprador) && evento.Resultado == null && comercio.Ahora < evento.CierraEn
            && verificado && !CompatibilidadRoles.EsPersonal(User) && await restricciones.PuedeParticiparAsync(Cuenta, token);
        ViewData["Iniciado"] = comercio.Ahora >= evento.ComienzaEn;
        return new FichaDeportiva(evento, opciones, propio, permitido);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Comprador)]
    public async Task<IActionResult> Pronosticar(int id, byte opcion, decimal importe, CancellationToken token)
    {
        if (!ModelState.IsValid || importe is <= 0 or > 9999999.99m || decimal.Round(importe, 2) != importe)
            return Error(id, "Indica una cantidad válida de fichas ficticias.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (!await restricciones.PuedeIniciarComercioAsync(Cuenta, InicializacionRoles.Comprador, token))
        {
            if (!await db.Users.AnyAsync(u => u.Id == Cuenta && u.EstadoVerificacion != 1, token))
                return Forbid();
            TempData["RestriccionComercial"] = "Para registrar apuestas, primero necesitas que se apruebe tu verificación de identidad. Aquí puedes presentar tus documentos o consultar su estado.";
            return RedirectToAction("Indice", "Identidad");
        }
        var evento = await db.Set<EventoDeportivoSimulado>().FindAsync([id], token);
        var seleccion = await db.Set<OpcionPronostico>().FindAsync([id, opcion], token);
        if (evento is null || seleccion is null)
            return NotFound();
        if (evento.Resultado != null || !CicloComercial.EnPlazo(comercio.Ahora, evento.CierraEn))
            return Error(id, "El plazo de pronósticos ha terminado.");
        if (await db.Set<PronosticoSimulado>().AnyAsync(p => p.EventoDeportivoId == id && p.UsuarioId == Cuenta, token))
            return Error(id, "Ya registraste un pronóstico para este encuentro.");
        var op = await comercio.CrearOperacionAsync(3, 1, $"Pronóstico de {evento.Local} contra {evento.Visitante}", token, (Cuenta, 4));
        db.Add(new PronosticoSimulado { OperacionId = op.OperacionId, EventoDeportivoId = id,
            NumeroOpcion = opcion, UsuarioId = Cuenta, ImporteFicticio = importe * 1000m, CuotaAcordada = seleccion.Cuota });
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 206, ActorUsuarioId = Cuenta, OperacionAfectadaId = op.OperacionId });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpGet, Authorize(Roles = InicializacionRoles.Administrador)]
    public IActionResult Nuevo() => View();

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Nuevo(byte deporte, string? local, string? visitante, DateTime comienzaUtc,
        decimal cuotaLocal, decimal cuotaVisitante, decimal? cuotaEmpate, CancellationToken token)
    {
        local = local?.Trim();
        visitante = visitante?.Trim();
        if (!ModelState.IsValid || deporte is < 1 or > 3 || local is not { Length: > 0 and <= 100 }
            || visitante is not { Length: > 0 and <= 100 } || string.Equals(local, visitante, StringComparison.OrdinalIgnoreCase)
            || comienzaUtc <= comercio.Ahora.AddMinutes(5) || !CuotaValida(cuotaLocal) || !CuotaValida(cuotaVisitante)
            || (deporte == 1 && !CuotaValida(cuotaEmpate ?? 0)))
        {
            ModelState.AddModelError("", "Revisa los nombres, la fecha UTC y las cuotas.");
            return View();
        }
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var evento = new EventoDeportivoSimulado { Deporte = deporte, Local = local, Visitante = visitante,
            ComienzaEn = comienzaUtc, CierraEn = comienzaUtc.AddMinutes(-5), Imagen = ImagenDeporte(deporte) };
        db.Add(evento);
        await db.SaveChangesAsync(token);
        db.AddRange(new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId,
                NumeroOpcion = 1, Etiqueta = local, Cuota = cuotaLocal },
            new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId,
                NumeroOpcion = 2, Etiqueta = visitante, Cuota = cuotaVisitante });
        if (deporte == 1)
            db.Add(new OpcionPronostico { EventoDeportivoId = evento.EventoDeportivoId,
                NumeroOpcion = 3, Etiqueta = "Empate", Cuota = cuotaEmpate!.Value });
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 209, ActorUsuarioId = Cuenta,
            JustificacionHistorica = $"Encuentro simulado {evento.EventoDeportivoId} programado." });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id = evento.EventoDeportivoId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Reprogramar(int id, DateTime comienzaUtc, CancellationToken token)
    {
        if (!ModelState.IsValid)
            return Error(id, "Indica una fecha UTC válida.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var evento = await db.Set<EventoDeportivoSimulado>().FindAsync([id], token);
        var ahora = comercio.Ahora;
        if (evento is null)
            return NotFound();
        if (evento.Resultado is not null || ahora >= evento.CierraEn || comienzaUtc <= ahora.AddMinutes(5)
            || await db.Set<PronosticoSimulado>().AnyAsync(p => p.EventoDeportivoId == id, token))
            return Error(id, "Solo se puede reprogramar un encuentro abierto, sin pronósticos y con margen para el cierre.");
        evento.ComienzaEn = comienzaUtc;
        evento.CierraEn = comienzaUtc.AddMinutes(-5);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 221, ActorUsuarioId = Cuenta,
            JustificacionHistorica = $"Encuentro simulado {id} reprogramado." });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Resultado(int id, byte opcion, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var evento = await db.Set<EventoDeportivoSimulado>().FindAsync([id], token);
        if (evento is null || !await db.Set<OpcionPronostico>().AnyAsync(o => o.EventoDeportivoId == id && o.NumeroOpcion == opcion, token))
            return NotFound();
        if (evento.Resultado != null || comercio.Ahora < evento.ComienzaEn)
            return Error(id, "El encuentro aún no admite un resultado o ya tiene uno.");
        evento.Resultado = opcion;
        var operaciones = await (from p in db.Set<PronosticoSimulado>()
            join o in db.Set<OperacionSimulada>() on p.OperacionId equals o.OperacionId
            where p.EventoDeportivoId == id select o).ToListAsync(token);
        foreach (var operacion in operaciones)
            operacion.EstadoOperacion = 2;
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 210, ActorUsuarioId = Cuenta,
            JustificacionHistorica = $"Encuentro simulado {id}: resultado {opcion}; {operaciones.Count} pronósticos concluidos." });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    internal static string ImagenDeporte(byte deporte) => deporte switch
    {
        2 => "deporte-basquet", 3 => "deporte-tenis", _ => "deporte-futbol"
    };

    private static bool CuotaValida(decimal cuota) => cuota is >= 1 and <= 99999.99m && decimal.Round(cuota, 2) == cuota;
    private IActionResult Error(int id, string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Detalle), new { id });
    }
}
