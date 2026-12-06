using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record RevisionMostrada(RevisionComercial Revision, ArticuloSimulado Articulo, SubastaSimulada? Subasta);

public sealed record RevisionesDelVendedor(
    IReadOnlyList<RevisionMostrada> Articulos,
    ILookup<int, RevisionComercial> Historial,
    IReadOnlyDictionary<string, int> Totales,
    string? Estado, int Pagina, int Paginas);

public sealed record ResolucionComercial(RevisionComercial Revision, string? Responsable);

public sealed record BandejaRevisionComercial(
    RevisionesDelVendedor Listado,
    IReadOnlyDictionary<string, string> Vendedores,
    ILookup<int, ResolucionComercial> Resoluciones);

[Authorize]
public sealed class RevisionComercialController(ContextoPoliCroupier db, ComercioSimulado comercio,
    RestriccionesCuenta restricciones, RegistroAuditoria auditoria, RegistroNotificaciones avisos,
    RepositorioEvidencia archivos) : Controller
{
    private const string Revisores = InicializacionRoles.Moderador + "," + InicializacionRoles.Administrador;
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private bool PuedeRevisar => User.IsInRole(InicializacionRoles.Moderador) || User.IsInRole(InicializacionRoles.Administrador);

    [HttpGet]
    public async Task<IActionResult> Indice(bool bandeja, string? estado, int pagina, CancellationToken token)
    {
        if (bandeja ? !PuedeRevisar : CompatibilidadRoles.EsPersonal(User))
            return Forbid();
        var historial = db.Set<RevisionComercial>().AsNoTracking();
        var consulta = from r in historial
            join a in db.Set<ArticuloSimulado>().Include(a => a.Publicacion).Include(a => a.Categoria) on r.ArticuloId equals a.ArticuloId
            join s in db.Set<SubastaSimulada>() on a.ArticuloId equals s.ArticuloId into subastas
            from s in subastas.DefaultIfEmpty()
            where bandeja || a.Publicacion.AutorUsuarioId == Cuenta
            select new { Revision = r, Articulo = a, Subasta = s };
        const int porPagina = 24;
        var actuales = from ficha in consulta
            where bandeja || !historial.Any(r => r.ArticuloId == ficha.Revision.ArticuloId
                && r.RevisionComercialId > ficha.Revision.RevisionComercialId)
            let r = ficha.Revision
            let situacion = r.RevisadaEn == null ? "pendiente"
                : r.Autenticado == true && r.ValuacionAceptada == true && (ficha.Subasta == null || r.SubastaValidada == true)
                    ? "aprobado" : "rechazado"
            select new { Ficha = ficha, Estado = situacion };
        var totales = await actuales.GroupBy(f => f.Estado)
            .Select(g => new { Estado = g.Key, Total = g.Count() }).ToDictionaryAsync(g => g.Estado, g => g.Total, token);
        estado = estado is "pendiente" or "aprobado" or "rechazado" ? estado : null;
        var total = estado is null ? totales.Values.Sum() : totales.GetValueOrDefault(estado);
        var paginas = Math.Max(1, (int)Math.Ceiling(total / (double)porPagina));
        pagina = Math.Clamp(pagina, 1, paginas);
        var articulos = await actuales.Where(f => estado == null || f.Estado == estado)
            .OrderByDescending(f => f.Ficha.Revision.RevisionComercialId)
            .Skip((pagina - 1) * porPagina).Take(porPagina)
            .Select(f => new RevisionMostrada(f.Ficha.Revision, f.Ficha.Articulo, f.Ficha.Subasta)).ToListAsync(token);
        var ids = articulos.Select(f => f.Articulo.ArticuloId).ToArray();
        var anteriores = await historial.Where(r => ids.Contains(r.ArticuloId))
            .OrderByDescending(r => r.RevisionComercialId).ToListAsync(token);
        var listado = new RevisionesDelVendedor(articulos, anteriores.ToLookup(r => r.ArticuloId),
            totales, estado, pagina, paginas);
        if (!bandeja)
            return View("MisArticulos", listado);

        var autores = articulos.Select(f => f.Articulo.Publicacion.AutorUsuarioId);
        var responsables = anteriores.Select(r => r.RevisorId).OfType<string>();
        var cuentas = autores.Concat(responsables).Distinct().ToArray();
        var nombres = await db.Users.AsNoTracking().Where(u => cuentas.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        var resoluciones = anteriores.Where(r => r.RevisadaEn.HasValue).ToLookup(r => r.ArticuloId,
            r => new ResolucionComercial(r, r.RevisorId is { } id ? nombres.GetValueOrDefault(id) : null));
        return View(new BandejaRevisionComercial(listado, nombres, resoluciones));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Foto(int id, CancellationToken token)
    {
        var puedeRevisar = PuedeRevisar;
        var imagen = await db.Set<ArticuloSimulado>().AsNoTracking()
            .Where(a => a.ArticuloId == id && (puedeRevisar || a.Publicacion.AutorUsuarioId == Cuenta)
                && db.Set<RevisionComercial>().Any(r => r.ArticuloId == a.ArticuloId))
            .Select(a => a.Imagen).SingleOrDefaultAsync(token);
        if (imagen?.Split(':') is not [var clave, var formato] || formato is not ("1" or "2"))
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        try { return File(archivos.Abrir(clave), formato == "1" ? "image/jpeg" : "image/png"); }
        catch (IOException) { return NotFound(); }
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Revisores)]
    public async Task<IActionResult> Decidir(int id, bool? autentico, bool? valuado, bool? subastaValida,
        decimal estimado, string? justificacion, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (autentico is null || valuado is null)
            return Error("Selecciona un resultado de autenticación y otro de valuación.", true);
        if (!ModelState.IsValid || !MercadoController.ImporteValido(estimado) || justificacion is not { Length: > 0 and <= 1000 })
            return Error("Indica un valor estimado y la justificación.", true);
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var r = await db.Set<RevisionComercial>().FindAsync([id], token);
        if (r is not { RevisadaEn: null })
            return Conflict();
        var articulo = await db.Set<ArticuloSimulado>().Include(a => a.Publicacion).SingleAsync(a => a.ArticuloId == r.ArticuloId, token);
        if (articulo.Publicacion.AutorUsuarioId == Cuenta)
            return Forbid();
        var subasta = await db.Set<SubastaSimulada>().SingleOrDefaultAsync(s => s.ArticuloId == r.ArticuloId, token);
        if (subasta is not null && subastaValida is null)
            return Error("Selecciona un resultado para las condiciones de la subasta.", true);
        var ahora = comercio.Ahora;
        r.Autenticado = autentico;
        r.ValuacionAceptada = valuado;
        r.SubastaValidada = subasta is null ? null : subastaValida;
        r.ValorEstimado = estimado;
        r.RevisorId = Cuenta;
        r.RevisadaEn = ahora;
        r.Justificacion = justificacion;
        var aprobada = autentico == true && valuado == true && (subasta is null || subastaValida == true);
        articulo.RevisionRequerida = !aprobada;
        if (aprobada && subasta is { Estado: 1 })
        {
            var duracion = subasta.CierraEn - subasta.AbreEn;
            subasta.AbreEn = ahora;
            subasta.CierraEn = ahora + duracion;
        }
        var evento = new EventoAuditoria { AccionCodigo = 220, ActorUsuarioId = Cuenta,
            PublicacionAfectadaId = articulo.PublicacionId, JustificacionHistorica = $"Revisión comercial {id}: {justificacion}" };
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        await avisos.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = articulo.Publicacion.AutorUsuarioId,
            MensajeConservado = aprobada ? "Tu artículo fue aprobado en la revisión comercial."
                : "Tu artículo fue rechazado. Consulta la decisión en Mis artículos en revisión." }, token);
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Indice), new { bandeja = true });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Vendedor)]
    public async Task<IActionResult> Corregir(int id, string? descripcion, decimal importe, IFormFile? imagen, CancellationToken token)
    {
        descripcion = descripcion?.Trim();
        if (!ModelState.IsValid || descripcion is not { Length: > 0 and <= 2000 } || !MercadoController.ImporteValido(importe))
            return Error("Revisa el valor y la descripción.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (!await restricciones.PuedeIniciarComercioAsync(Cuenta, InicializacionRoles.Vendedor, token))
            return Forbid();
        var articulo = await db.Set<ArticuloSimulado>().Include(a => a.Publicacion)
            .SingleOrDefaultAsync(a => a.ArticuloId == id && a.Publicacion.AutorUsuarioId == Cuenta, token);
        if (articulo is null || articulo.Publicacion.EstadoVisibilidad != 1)
            return NotFound();
        if (await db.Set<RevisionComercial>().AnyAsync(r => r.ArticuloId == id && r.RevisadaEn == null, token)
            || await db.Set<CompraSimulada>().AnyAsync(c => c.ArticuloId == id, token))
            return Error("El artículo ya tiene una revisión pendiente o se vendió.");
        var subasta = await db.Set<SubastaSimulada>().SingleOrDefaultAsync(s => s.ArticuloId == id, token);
        if (subasta is not null && (!articulo.RevisionRequerida || subasta.Estado != 1))
            return Error("Las condiciones de una subasta aprobada o cerrada se conservan.");
        if (imagen is not null && (!articulo.RevisionRequerida || !await db.Set<RevisionComercial>()
            .AnyAsync(r => r.ArticuloId == id && r.RevisadaEn != null, token)))
            return Error("Solo puedes sustituir la fotografía de un artículo rechazado.");

        RepositorioEvidencia.LoteEvidencia? carga = null;
        try
        {
            if (imagen is not null)
                carga = await archivos.GuardarAsync([imagen], token);
        }
        catch (InvalidDataException ex)
        {
            return Error(ex.Message);
        }
        catch (IOException)
        {
            return Error("No se pudo guardar la fotografía. Inténtalo nuevamente.");
        }
        using var lote = carga;
        if (lote is not null)
        {
            var foto = lote.Archivos.Single();
            if (foto.Formato is not (1 or 2))
                return Error("La fotografía debe ser JPG o PNG.");
            articulo.Imagen = $"{foto.Clave}:{foto.Formato}";
        }
        articulo.Publicacion.Descripcion = descripcion;
        articulo.RevisionRequerida = true;
        if (subasta is null) articulo.Precio = importe;
        else subasta.PrecioInicial = importe;
        var revision = new RevisionComercial { ArticuloId = id, ValorPropuesto = importe, PresentadaEn = comercio.Ahora };
        db.Add(revision);
        await db.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 219, ActorUsuarioId = Cuenta,
            PublicacionAfectadaId = articulo.PublicacionId,
            JustificacionHistorica = $"Artículo remitido a nueva revisión {revision.RevisionComercialId}."
                + (lote is not null ? " Se sustituyó la fotografía." : "") });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        lote?.Conservar();
        return RedirectToAction(nameof(Indice));
    }

    private IActionResult Error(string mensaje, bool bandeja = false)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Indice), new { bandeja });
    }
}
