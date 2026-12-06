using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record CalificacionVisible(bool PuedeResponder, int Folio, byte Estrellas, DateTime Fecha, int? ResenaId,
    string? Resena, string? Respuesta, string Autor);
public sealed record PerfilReputacion(string Id, string Nombre, double? Promedio, int Cantidad,
    IReadOnlyList<CalificacionVisible> Calificaciones);

[Authorize]
public sealed class ReputacionController(ContextoPoliCroupier contexto, RestriccionesCuenta restricciones,
    RegistroAuditoria auditoria, TimeProvider reloj) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private const string Participantes = InicializacionRoles.Comprador + "," + InicializacionRoles.Vendedor;

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Perfil(string? id, int? antesDe, CancellationToken token)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            if (string.IsNullOrEmpty(id))
                return Challenge();
            if (!await MercadoController.ConsultarArticulos(contexto)
                .AnyAsync(a => a.Articulo.Publicacion.AutorUsuarioId == id, token))
                return NotFound();
        }
        id ??= Cuenta;
        var usuario = await contexto.Users.Where(u => u.Id == id)
            .Select(u => new { u.NombreVisible, u.EstadoVerificacion }).SingleOrDefaultAsync(token);
        if (usuario is null)
            return NotFound();
        ViewData["VerificacionPublica"] = usuario.EstadoVerificacion == 1;
        var articulos = MercadoController.ConsultarArticulos(contexto)
            .Where(a => a.Articulo.Publicacion.AutorUsuarioId == id);
        ViewData["TotalArticulos"] = await articulos.CountAsync(token);
        ViewData["ArticulosVendedor"] = await articulos.OrderByDescending(a => a.Articulo.ArticuloId)
            .Take(6).ToListAsync(token);
        var visibles = contexto.Set<Calificacion>().AsNoTracking().Where(c => c.EvaluadoUsuarioId == id && c.OcultadaEn == null);
        var resenasVisibles = contexto.Set<Resena>().AsNoTracking().Where(r => r.OcultadaIndependientementeEn == null);
        ViewData["TotalResenas"] = await (from c in visibles
            join r in resenasVisibles on c.CalificacionId equals r.CalificacionId
            select r.ResenaId).CountAsync(token);
        var resumen = await visibles.GroupBy(c => c.EvaluadoUsuarioId)
            .Select(g => new { Cantidad = g.Count(), Promedio = g.Average(c => (double)c.Estrellas) }).SingleOrDefaultAsync(token);
        if (resumen?.Cantidad >= 3)
            ViewData["Distribucion"] = await visibles.GroupBy(c => c.Estrellas)
                .Select(g => new { Estrellas = g.Key, Cantidad = g.Count() })
                .ToDictionaryAsync(g => g.Estrellas, g => g.Cantidad, token);
        if (antesDe is > 0)
            visibles = visibles.Where(c => c.CalificacionId < antesDe);
        var esVendedor = User.IsInRole(InicializacionRoles.Vendedor);
        var resultados = await (from c in visibles
            join autor in contexto.Users.AsNoTracking() on c.EvaluadorUsuarioId equals autor.Id
            join r in resenasVisibles
                on c.CalificacionId equals r.CalificacionId into resenas
            from r in resenas.DefaultIfEmpty()
            join respuesta in contexto.Set<RespuestaResena>()
                on r.ResenaId equals respuesta.ResenaId into respuestas
            from respuesta in respuestas.DefaultIfEmpty()
            orderby c.CalificacionId descending
            select new CalificacionVisible(c.EvaluadoUsuarioId == Cuenta && r != null && respuesta == null && esVendedor, c.CalificacionId, c.Estrellas, c.PublicadaEn,
                (int?)r.ResenaId, r.TextoResena, respuesta.TextoRespuesta, autor.NombreVisible)).Take(26).ToListAsync(token);
        if (resultados.Count == 26)
        {
            resultados.RemoveAt(25);
            ViewData["Siguiente"] = resultados[^1].Folio;
        }
        return View(new PerfilReputacion(id, usuario.NombreVisible, resumen?.Promedio, resumen?.Cantidad ?? 0, resultados));
    }

    [HttpGet, Authorize(Roles = Participantes)]
    public async Task<IActionResult> Calificar(int id, CancellationToken token)
    {
        if (await CompatibilidadRoles.EsPersonalAsync(contexto, Cuenta, token))
            return Forbid();
        var folio = await contexto.Set<OperacionSimulada>().Where(o => o.OperacionId == id
            && o.EstadoOperacion == 2 && o.TipoOperacion != 3
            && contexto.Set<ParticipacionOperacion>().Any(p => p.OperacionId == id && p.UsuarioId == Cuenta))
            .Select(o => o.IdentificadorOperacion).SingleOrDefaultAsync(token);
        if (folio is null)
            return NotFound();
        var partes = await contexto.Set<ParticipacionOperacion>().AsNoTracking()
            .Where(p => p.OperacionId == id).ToListAsync(token);
        var propia = partes.SingleOrDefault(p => p.UsuarioId == Cuenta);
        if (partes.Count != 2 || propia is null || propia.FuncionParticipante is not (1 or 2 or 3)
            || !User.IsInRole(propia.FuncionParticipante == 2 ? InicializacionRoles.Vendedor : InicializacionRoles.Comprador))
            return Forbid();
        if (!await contexto.Set<CumplimientoOperacionSimulada>().AnyAsync(c => c.OperacionId == id
            && c.PagadaEn != null && c.EntregadaEn != null, token)
            || await contexto.Set<Calificacion>().AnyAsync(c => c.OperacionId == id && c.EvaluadorUsuarioId == Cuenta, token))
            return RedirectToAction("Detalle", "Operaciones", new { id });
        var contraparte = partes.Single(p => p.UsuarioId != Cuenta);
        ViewData["Evaluado"] = await contexto.Users.AsNoTracking().Where(u => u.Id == contraparte.UsuarioId)
            .Select(u => u.NombreVisible).SingleAsync(token);
        ViewData["AccionCalificar"] = propia.FuncionParticipante == 2 ? "Calificar comprador" : "Calificar vendedor";
        ViewData["ArticuloOperacion"] = await OperacionesController.ConsultarArticuloAsync(contexto, id, token);
        ViewData["Folio"] = folio;
        ViewData["Operacion"] = id;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Participantes)]
    public async Task<IActionResult> Calificar(int id, byte estrellas, string? resena, CancellationToken token)
    {
        resena = resena?.Trim();
        if (!ModelState.IsValid || estrellas is < 1 or > 5 || resena?.Length > 1000)
        {
            var formulario = await Calificar(id, token);
            if (formulario is ViewResult)
            {
                ModelState.AddModelError("", "Elige de una a cinco estrellas y escribe como máximo 1000 caracteres.");
                ViewData["ResenaEscrita"] = resena;
                ViewData["EstrellasElegidas"] = estrellas;
            }
            return formulario;
        }
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (await restricciones.BloquearAsync(Cuenta, token) is not { EstadoCuenta: 1 }
            || await CompatibilidadRoles.EsPersonalAsync(contexto, Cuenta, token)
            || !await restricciones.PuedeParticiparAsync(Cuenta, token))
            return Forbid();
        var operacion = await contexto.Set<OperacionSimulada>().FindAsync([id], token);
        if (operacion is not { EstadoOperacion: 2, TipoOperacion: 1 or 2 })
            return NotFound();
        if (!await contexto.Set<CumplimientoOperacionSimulada>().AnyAsync(c => c.OperacionId == id
            && c.PagadaEn != null && c.EntregadaEn != null, token))
            return Conflict("La operación carece de confirmaciones de pago y entrega para una nueva calificación.");
        var partes = await contexto.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id).ToListAsync(token);
        var propia = partes.SingleOrDefault(p => p.UsuarioId == Cuenta);
        if (propia is null || partes.Count != 2 || propia.FuncionParticipante == 4
            || !User.IsInRole(propia.FuncionParticipante == 2 ? InicializacionRoles.Vendedor : InicializacionRoles.Comprador))
            return Forbid();
        if (await contexto.Set<Calificacion>().AnyAsync(c => c.OperacionId == id && c.EvaluadorUsuarioId == Cuenta, token))
            return Conflict("Ya calificaste esta operación.");

        var otra = partes.Single(p => p.UsuarioId != Cuenta);
        var calificacion = new Calificacion { OperacionId = id, EvaluadorUsuarioId = Cuenta,
            EvaluadoUsuarioId = otra.UsuarioId, Estrellas = estrellas, PublicadaEn = reloj.GetUtcNow().UtcDateTime };
        contexto.Add(calificacion);
        await contexto.SaveChangesAsync(token);
        var evento = new EventoAuditoria { AccionCodigo = 501, ActorUsuarioId = Cuenta,
            CalificacionAfectadaId = calificacion.CalificacionId };
        auditoria.Agregar(evento);
        if (!string.IsNullOrEmpty(resena))
        {
            var registro = new Resena { CalificacionId = calificacion.CalificacionId, TextoResena = resena };
            contexto.Add(registro);
            await contexto.SaveChangesAsync(token);
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 502, ActorUsuarioId = Cuenta,
                ResenaAfectadaId = registro.ResenaId });
        }
        await contexto.SaveChangesAsync(token);
        contexto.Add(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = otra.UsuarioId, MensajeConservado = "Recibiste una calificación por una operación completada." });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        TempData["ConfirmacionOperacion"] = "Tu calificación se publicó.";
        return RedirectToAction("Detalle", "Operaciones", new { id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Vendedor)]
    public async Task<IActionResult> Responder(int id, string? texto, CancellationToken token)
    {
        texto = texto?.Trim();
        if (texto is not { Length: > 0 and <= 1000 })
            return BadRequest();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (await restricciones.BloquearAsync(Cuenta, token) is not { EstadoCuenta: 1 }
            || await CompatibilidadRoles.EsPersonalAsync(contexto, Cuenta, token)
            || !await restricciones.PuedeParticiparAsync(Cuenta, token))
            return Forbid();
        var calificacionId = await contexto.Set<Resena>().Where(r => r.ResenaId == id)
            .Select(r => (int?)r.CalificacionId).SingleOrDefaultAsync(token);
        if (calificacionId is null)
            return NotFound();
        var calificacion = await contexto.Set<Calificacion>().FromSqlInterpolated(
            $"SELECT * FROM dbo.Calificacion WITH (UPDLOCK, HOLDLOCK) WHERE CalificacionId = {calificacionId}")
            .SingleAsync(token);
        var resena = await contexto.Set<Resena>().FromSqlInterpolated(
            $"SELECT * FROM dbo.Resena WITH (UPDLOCK, HOLDLOCK) WHERE ResenaId = {id}").SingleAsync(token);
        if (calificacion.EvaluadoUsuarioId != Cuenta || !await contexto.Set<ParticipacionOperacion>()
            .AnyAsync(p => p.OperacionId == calificacion.OperacionId && p.UsuarioId == Cuenta && p.FuncionParticipante == 2, token))
            return Forbid();
        if (calificacion.OcultadaEn != null || resena.OcultadaIndependientementeEn != null
            || await contexto.Set<RespuestaResena>().AnyAsync(r => r.ResenaId == id, token))
            return Conflict("La reseña no admite una respuesta.");
        contexto.Add(new RespuestaResena { ResenaId = id, TextoRespuesta = texto, PublicadaEn = reloj.GetUtcNow().UtcDateTime });
        await contexto.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 503, ActorUsuarioId = Cuenta, RespuestaResenaAfectadaId = id });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Perfil));
    }
}

