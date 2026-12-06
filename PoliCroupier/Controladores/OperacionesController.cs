using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record ArticuloOperacion(int ArticuloId, string Titulo, string Imagen, string? Descripcion = null);

[Authorize]
public sealed class OperacionesController(ContextoPoliCroupier contexto, RegistroAuditoria auditoria,
    PoliCroupier.Servicios.CicloComercial ciclo, TimeProvider reloj) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken token)
    {
        var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var operacion = await contexto.Set<OperacionSimulada>().AsNoTracking().SingleOrDefaultAsync(o => o.OperacionId == id, token);
        if (operacion is null)
            return NotFound();
        var partes = await contexto.Set<ParticipacionOperacion>().Where(p => p.OperacionId == id).ToListAsync(token);
        var propia = partes.SingleOrDefault(p => p.UsuarioId == cuenta);
        if (!User.IsInRole(InicializacionRoles.Administrador) && (propia is null || CompatibilidadRoles.EsPersonal(User)))
            return Forbid();
        ViewData["Funcion"] = CompatibilidadRoles.EsPersonal(User) ? null : propia?.FuncionParticipante;
        ViewData["PuedeIntervenirCumplimiento"] = User.IsInRole(InicializacionRoles.Administrador) && propia is null;
        var ids = partes.Where(p => p.UsuarioId != cuenta).Select(p => p.UsuarioId).ToArray();
        ViewData["Contraparte"] = await contexto.Users.Where(u => ids.Contains(u.Id))
            .Select(u => u.NombreVisible).ToListAsync(token);
        ViewData["Compra"] = await contexto.Set<CompraSimulada>().FindAsync([id], token);
        ViewData["Pronostico"] = await contexto.Set<PronosticoSimulado>().FindAsync([id], token);
        ViewData["Subasta"] = await contexto.Set<SubastaSimulada>().SingleOrDefaultAsync(s => s.OperacionId == id, token);
        ViewData["ArticuloOperacion"] = await ConsultarArticuloAsync(contexto, id, token);
        if (propia is not null)
        {
            var otorgada = await contexto.Set<Calificacion>().AsNoTracking()
                .SingleOrDefaultAsync(c => c.OperacionId == id && c.EvaluadorUsuarioId == cuenta, token);
            ViewData["CalificacionOtorgada"] = otorgada;
            if (otorgada is { OcultadaEn: null })
                ViewData["ResenaOtorgada"] = await contexto.Set<Resena>().AsNoTracking()
                    .Where(r => r.CalificacionId == otorgada.CalificacionId && r.OcultadaIndependientementeEn == null)
                    .Select(r => r.TextoResena).SingleOrDefaultAsync(token);
        }
        ViewData["Cumplimiento"] = await contexto.Set<CumplimientoOperacionSimulada>().FindAsync([id], token);
        var hitos = await (from evento in contexto.Set<EventoAuditoria>().AsNoTracking()
            join usuario in contexto.Users on evento.ActorUsuarioId equals usuario.Id
            where evento.OperacionAfectadaId == id && (evento.AccionCodigo == 213 || evento.AccionCodigo == 214
                || evento.AccionCodigo == 215 || evento.AccionCodigo == 227 || evento.AccionCodigo == 228)
            orderby evento.EventoAuditoriaId descending
            select new { evento.AccionCodigo, usuario.NombreVisible, evento.JustificacionHistorica }).ToListAsync(token);
        ViewData["ActoresHitos"] = hitos.GroupBy(h => h.AccionCodigo)
            .ToDictionary(g => g.Key, g => (g.First().NombreVisible, g.First().JustificacionHistorica));
        ViewData["ResultadosCumplimiento"] = await contexto.Set<EventoAuditoria>().AsNoTracking()
            .Where(e => e.OperacionAfectadaId == id && e.AccionCodigo >= 224 && e.AccionCodigo <= 226)
            .OrderByDescending(e => e.EventoAuditoriaId).Take(20).ToListAsync(token);
        return View(operacion);
    }
    [HttpGet]
    public async Task<IActionResult> Indice(string? folio, byte? tipo, int? antesDe, string? ambito, string? papel, CancellationToken token, byte? estado = null)
    {
        var consulta = contexto.Set<OperacionSimulada>().AsNoTracking();
        var personal = ambito == "personal" || !User.IsInRole(InicializacionRoles.Administrador);
        if (personal && CompatibilidadRoles.EsPersonal(User))
            return Forbid();
        if (personal)
        {
            var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier);
            consulta = consulta.Where(o => contexto.Set<ParticipacionOperacion>()
                .Any(p => p.OperacionId == o.OperacionId && p.UsuarioId == cuenta
                    && (papel == "compra" ? p.FuncionParticipante == 1
                        : papel != "venta" || p.FuncionParticipante == 2)));
        }
        if (!string.IsNullOrWhiteSpace(folio))
            consulta = consulta.Where(o => o.IdentificadorOperacion.Contains(folio.Trim()));
        if (tipo == 4 && personal)
        {
            var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier);
            consulta = consulta.Where(o => o.TipoOperacion == 1 && contexto.Set<ParticipacionOperacion>()
                .Any(p => p.OperacionId == o.OperacionId && p.UsuarioId == cuenta && p.FuncionParticipante == 2));
        }
        else if (tipo is >= 1 and <= 3)
            consulta = consulta.Where(o => o.TipoOperacion == tipo);
        if (personal && tipo == 1 && papel != "venta")
        {
            var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier);
            consulta = consulta.Where(o => contexto.Set<ParticipacionOperacion>()
                .Any(p => p.OperacionId == o.OperacionId && p.UsuarioId == cuenta && p.FuncionParticipante == 1));
        }
        if (estado is 1 or 2)
            consulta = consulta.Where(o => o.EstadoOperacion == estado);
        if (personal)
        {
            var etapas = from op in consulta
                         join pago in contexto.Set<CumplimientoOperacionSimulada>() on op.OperacionId equals pago.OperacionId into pagos
                         from pago in pagos.DefaultIfEmpty()
                         let etapa = op.EstadoOperacion == 2 ? 4 : pago == null ? 0 :
                             pago.PagadaEn == null ? 1 : pago.EnviadaEn != null ? 3 : pago.PagoConfirmadoEn == null ? 5 : 2
                         group op by etapa into grupo
                         select new { Etapa = grupo.Key, Total = grupo.Count() };
            var totales = await etapas.ToDictionaryAsync(e => e.Etapa, e => e.Total, token);
            ViewData["EtapasOperaciones"] = totales;
            ViewData["TotalOperaciones"] = totales.Values.Sum();
        }
        List<OperacionSimulada> pagina;
        if (personal)
        {
            var historial = from op in consulta
                join ciclo in contexto.Set<CumplimientoOperacionSimulada>().AsNoTracking()
                    on op.OperacionId equals ciclo.OperacionId into ciclos
                from ciclo in ciclos.DefaultIfEmpty()
                let ultimaActividad = contexto.Set<EventoAuditoria>().Where(e => e.OperacionAfectadaId == op.OperacionId)
                    .Max(e => (DateTime?)e.OcurridoEn)
                select new
                {
                    Operacion = op, Grupo = op.EstadoOperacion == 2 ? 0 : 1,
                    Fecha = op.EstadoOperacion == 2 ? ciclo.EntregadaEn : ultimaActividad ??
                        ciclo.EnviadaEn ?? ciclo.PagoConfirmadoEn ?? ciclo.PagadaEn ?? (DateTime?)ciclo.AcordadaEn
                };
            if (antesDe is > 0)
            {
                var cursor = await historial.Where(x => x.Operacion.OperacionId == antesDe)
                    .Select(x => new { x.Grupo, x.Fecha }).SingleOrDefaultAsync(token);
                if (cursor is not null)
                {
                    historial = historial.Where(x => x.Grupo > cursor.Grupo || x.Grupo == cursor.Grupo
                        && (cursor.Fecha.HasValue
                            ? x.Fecha == null || x.Fecha < cursor.Fecha || x.Fecha == cursor.Fecha && x.Operacion.OperacionId < antesDe
                            : x.Fecha == null && x.Operacion.OperacionId < antesDe));
                }
            }
            var filas = await historial.OrderBy(x => x.Grupo).ThenByDescending(x => x.Fecha)
                .ThenByDescending(x => x.Operacion.OperacionId).Take(26).ToListAsync(token);
            ViewData["FechasHistorial"] = filas.ToDictionary(x => x.Operacion.OperacionId, x => x.Fecha);
            pagina = filas.Select(x => x.Operacion).ToList();
        }
        else
        {
            if (antesDe is > 0)
                consulta = consulta.Where(o => o.OperacionId < antesDe);
            pagina = await consulta.OrderByDescending(o => o.OperacionId).Take(26).ToListAsync(token);
        }
        if (pagina.Count == 26)
        {
            pagina.RemoveAt(25);
            ViewData["Siguiente"] = pagina[^1].OperacionId;
        }
        ViewData["Folio"] = folio;
        ViewData["Tipo"] = tipo;
        ViewData["EstadoOperacion"] = estado;
        ViewData["Personal"] = personal;
        ViewData["Papel"] = personal ? papel : null;
        var ids = pagina.Select(o => o.OperacionId).ToArray();
        ViewData["Pagos"] = await contexto.Set<CumplimientoOperacionSimulada>().AsNoTracking()
            .Where(c => ids.Contains(c.OperacionId)).ToDictionaryAsync(c => c.OperacionId, token);
        var articulos = from a in contexto.Set<ArticuloSimulado>()
            where a.Publicacion.EstadoVisibilidad == 1 && !a.RevisionRequerida
            select new { a.ArticuloId, a.Publicacion.Titulo, a.Imagen };
        var referencias = contexto.Set<CompraSimulada>().Where(c => ids.Contains(c.OperacionId))
            .Select(c => new { Operacion = c.OperacionId, c.ArticuloId })
            .Concat(contexto.Set<SubastaSimulada>().Where(s => s.OperacionId.HasValue && ids.Contains(s.OperacionId.Value))
                .Select(s => new { Operacion = s.OperacionId!.Value, s.ArticuloId }));
        ViewData["Articulos"] = await (from r in referencias join a in articulos on r.ArticuloId equals a.ArticuloId
            select new { r.Operacion, Articulo = new ArticuloOperacion(a.ArticuloId, a.Titulo, a.Imagen) })
            .ToDictionaryAsync(a => a.Operacion, a => a.Articulo, token);
        var participante = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (personal)
        {
            ViewData["Funciones"] = await contexto.Set<ParticipacionOperacion>().AsNoTracking()
                .Where(p => ids.Contains(p.OperacionId) && p.UsuarioId == participante)
                .ToDictionaryAsync(p => p.OperacionId, p => p.FuncionParticipante, token);
            ViewData["Pronosticos"] = await contexto.Set<PronosticoSimulado>().AsNoTracking()
                .Where(p => ids.Contains(p.OperacionId)).ToDictionaryAsync(p => p.OperacionId, token);
        }
        ViewData["Contrapartes"] = (await (from p in contexto.Set<ParticipacionOperacion>()
            join u in contexto.Users on p.UsuarioId equals u.Id
            where ids.Contains(p.OperacionId) && (!personal || p.UsuarioId != participante)
            select new { p.OperacionId, u.NombreVisible }).ToListAsync(token))
            .ToLookup(p => p.OperacionId, p => p.NombreVisible);
        return View(pagina);
    }

    internal static Task<ArticuloOperacion?> ConsultarArticuloAsync(ContextoPoliCroupier db, int operacion, CancellationToken token) =>
        db.Set<ArticuloSimulado>().AsNoTracking()
            .Where(a => a.Publicacion.EstadoVisibilidad == 1 && !a.RevisionRequerida
                && (db.Set<CompraSimulada>().Any(c => c.OperacionId == operacion && c.ArticuloId == a.ArticuloId)
                    || db.Set<SubastaSimulada>().Any(s => s.OperacionId == operacion && s.ArticuloId == a.ArticuloId)))
            .Select(a => new ArticuloOperacion(a.ArticuloId, a.Publicacion.Titulo, a.Imagen, a.Publicacion.Descripcion))
            .SingleOrDefaultAsync(token);

    [Authorize(Roles = InicializacionRoles.Administrador)]
    [HttpGet]
    public IActionResult Nueva() => View();

    [Authorize(Roles = InicializacionRoles.Administrador)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Nueva(string? folio, byte tipo, byte estado, string? descripcion,
        string? correoPrincipal, string? correoSecundario, decimal? importe, CancellationToken token)
    {
        folio = folio?.Trim();
        descripcion = descripcion?.Trim();
        var requiereSegundo = tipo is 1 or 2;
        if (!ModelState.IsValid || folio is not { Length: > 0 and <= 64 }
            || descripcion is not { Length: > 0 and <= 1000 } || tipo is < 1 or > 3 || estado is < 1 or > 2
            || string.IsNullOrWhiteSpace(correoPrincipal)
            || (requiereSegundo && string.IsNullOrWhiteSpace(correoSecundario))
            || (requiereSegundo && (estado != 1 || !MercadoController.ImporteValido(importe ?? 0)))
            || (tipo == 3 && !string.IsNullOrWhiteSpace(correoSecundario)))
            return Error("Revisa los datos de la operación y los participantes requeridos.");

        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var principal = await BuscarCuentaAsync(correoPrincipal, token);
        var haySecundario = !string.IsNullOrWhiteSpace(correoSecundario);
        var secundario = haySecundario ? await BuscarCuentaAsync(correoSecundario!, token) : null;
        if (principal is null || (haySecundario && secundario is null) || principal == secundario)
            return Error("Verifica que los participantes existan y sean cuentas distintas.");

        try
        {
            var operacion = new OperacionSimulada { IdentificadorOperacion = folio, TipoOperacion = tipo,
                EstadoOperacion = estado, DescripcionSimulacion = descripcion };
            contexto.Add(operacion);
            await contexto.SaveChangesAsync(token);
            contexto.Add(new ParticipacionOperacion { OperacionId = operacion.OperacionId, UsuarioId = principal,
                FuncionParticipante = tipo == 3 ? (byte)4 : (byte)2 });
            if (secundario is not null)
                contexto.Add(new ParticipacionOperacion { OperacionId = operacion.OperacionId, UsuarioId = secundario,
                    FuncionParticipante = tipo == 1 ? (byte)1 : (byte)3 });
            if (requiereSegundo)
                ciclo.Abrir(operacion.OperacionId, importe!.Value, reloj.GetUtcNow().UtcDateTime, tipo == 2);
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 201,
                ActorUsuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier), OperacionAfectadaId = operacion.OperacionId });
            await contexto.SaveChangesAsync(token);
            await transaccion.CommitAsync(token);
            return RedirectToAction(nameof(Indice));
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Error("El folio ya está registrado.");
        }
    }

    private Task<string?> BuscarCuentaAsync(string correo, CancellationToken token)
    {
        var normalizado = correo.Trim().ToUpperInvariant();
        return contexto.Users.Where(u => u.NormalizedEmail == normalizado).Select(u => u.Id).SingleOrDefaultAsync(token);
    }

    private IActionResult Error(string mensaje)
    {
        ModelState.AddModelError("", mensaje);
        return View();
    }
}
