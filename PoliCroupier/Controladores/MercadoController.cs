using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed class FichaArticulo
{
    public required ArticuloSimulado Articulo { get; init; }
    public required string Vendedor { get; init; }
    public SubastaSimulada? Subasta { get; init; }
    public bool Vendido { get; init; }
    public bool PendienteDePago { get; init; }
    public bool PendienteDeConfirmacion { get; init; }
    public decimal? PujaActual { get; init; }
}
public sealed record PortadaMercado(IReadOnlyList<FichaArticulo> Publicaciones, IReadOnlyList<FichaArticulo> Subastas,
    IReadOnlyList<EventoDeportivoSimulado> Eventos, IReadOnlyList<CategoriaArticulo> Categorias, bool TieneSeguimiento,
    IReadOnlyDictionary<string, double> Reputacion, ILookup<int, OpcionPronostico> Cuotas, DateTime Ahora);

[Authorize]
public sealed class MercadoController(ContextoPoliCroupier db, ComercioSimulado comercio,
    RestriccionesCuenta restricciones, RegistroAuditoria auditoria, RepositorioEvidencia archivos,
    CicloComercial ciclo) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Inicio(CancellationToken token)
    {
        var ahora = comercio.Ahora;
        var seguimiento = User.Identity?.IsAuthenticated == true && await (from p in db.Set<ParticipacionOperacion>()
            join o in db.Set<OperacionSimulada>() on p.OperacionId equals o.OperacionId
            where p.UsuarioId == Cuenta && o.EstadoOperacion == 1 && o.TipoOperacion != 3
            select o.OperacionId).AnyAsync(token);
        var publicaciones = await Fichas().Where(x => !x.Vendido && x.Subasta == null)
            .OrderByDescending(x => x.Articulo.ArticuloId).Take(4).ToListAsync(token);
        var subastas = await Fichas().Where(x => x.Subasta != null && x.Subasta.Estado == 1 && x.Subasta.CierraEn > ahora)
            .OrderBy(x => x.Subasta!.CierraEn).ThenBy(x => x.Articulo.ArticuloId).Take(5).ToListAsync(token);
        var eventos = await db.Set<EventoDeportivoSimulado>().Where(e => e.Resultado == null && e.ComienzaEn > ahora)
            .OrderBy(e => e.ComienzaEn).ThenBy(e => e.EventoDeportivoId).Take(4).ToListAsync(token);
        var vendedores = subastas.Select(x => x.Articulo.Publicacion.AutorUsuarioId).Distinct().ToArray();
        var reputacion = await db.Set<Calificacion>().AsNoTracking()
            .Where(c => vendedores.Contains(c.EvaluadoUsuarioId) && c.OcultadaEn == null)
            .GroupBy(c => c.EvaluadoUsuarioId).Where(g => g.Count() >= 3)
            .Select(g => new { Usuario = g.Key, Promedio = g.Average(c => (double)c.Estrellas) })
            .ToDictionaryAsync(x => x.Usuario, x => x.Promedio, token);
        var ids = eventos.Select(e => e.EventoDeportivoId).ToArray();
        var cuotas = await db.Set<OpcionPronostico>().AsNoTracking().Where(o => ids.Contains(o.EventoDeportivoId))
            .OrderBy(o => o.NumeroOpcion).ToListAsync(token);
        return View(new PortadaMercado(publicaciones, subastas, eventos,
            await db.Set<CategoriaArticulo>().OrderBy(c => c.Nombre).ToListAsync(token), seguimiento,
            reputacion, cuotas.ToLookup(o => o.EventoDeportivoId), ahora));
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Catalogo(byte modalidad = 1, int? categoria = null, string? buscar = null,
        int? antesDe = null, CancellationToken token = default)
    {
        if (modalidad is not (1 or 2))
            return NotFound();
        await CargarCategoriasAsync(token);
        ViewData["Modalidad"] = modalidad;
        ViewData["Categoria"] = categoria;
        ViewData["Buscar"] = buscar;
        var consulta = Fichas().Where(x => x.Articulo.Modalidad == modalidad);
        if (categoria != null)
            consulta = consulta.Where(x => x.Articulo.CategoriaArticuloId == categoria);
        if (!string.IsNullOrWhiteSpace(buscar))
            consulta = consulta.Where(x => x.Articulo.Publicacion.Titulo.Contains(buscar.Trim()));
        if (modalidad == 2)
            ViewData["TotalSubastas"] = await consulta.CountAsync(token);
        if (antesDe != null)
            consulta = consulta.Where(x => x.Articulo.ArticuloId < antesDe);
        var pagina = await consulta.OrderByDescending(x => x.Articulo.ArticuloId).Take(25).ToListAsync(token);
        if (pagina.Count == 25)
        {
            pagina.RemoveAt(24);
            ViewData["Siguiente"] = pagina[^1].Articulo.ArticuloId;
        }
        if (modalidad == 2)
        {
            var vendedores = pagina.Select(x => x.Articulo.Publicacion.AutorUsuarioId).Distinct().ToArray();
            ViewData["ReputacionSubastas"] = await db.Set<Calificacion>().AsNoTracking()
                .Where(c => vendedores.Contains(c.EvaluadoUsuarioId) && c.OcultadaEn == null)
                .GroupBy(c => c.EvaluadoUsuarioId).Where(g => g.Count() >= 3)
                .Select(g => new { Usuario = g.Key, Promedio = g.Average(c => (double)c.Estrellas), Total = g.Count() })
                .ToDictionaryAsync(x => x.Usuario, x => (x.Promedio, x.Total), token);
            ViewData["AhoraSubastas"] = comercio.Ahora;
            return View("ExplorarSubastas", pagina);
        }
        return View(pagina);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Articulo(int id, CancellationToken token)
    {
        var ficha = await Fichas().SingleOrDefaultAsync(x => x.Articulo.ArticuloId == id, token);
        if (ficha is null)
            return NotFound();
        ViewData["Ahora"] = comercio.Ahora;
        ViewData["Propio"] = ficha.Articulo.Publicacion.AutorUsuarioId == Cuenta;
        ViewData["ModalidadNavegacion"] = ficha.Articulo.Modalidad;
        var verificado = User.Identity?.IsAuthenticated == true
            && await db.Users.AnyAsync(u => u.Id == Cuenta && u.EstadoVerificacion == 1, token);
        ViewData["Verificado"] = verificado;
        ViewData["Habilitado"] = verificado && !CompatibilidadRoles.EsPersonal(User) && await restricciones.PuedeParticiparAsync(Cuenta, token);
        var vendedorId = ficha.Articulo.Publicacion.AutorUsuarioId;
        ViewData["VendedorPersonal"] = await CompatibilidadRoles.EsPersonalAsync(db, vendedorId, token);
        ViewData["VendedorVerificado"] = await db.Users.AnyAsync(u => u.Id == vendedorId && u.EstadoVerificacion == 1, token);
        var reputacion = await db.Set<Calificacion>().Where(c => c.EvaluadoUsuarioId == vendedorId && c.OcultadaEn == null)
            .GroupBy(c => c.EvaluadoUsuarioId)
            .Select(g => new { Cantidad = g.Count(), Promedio = g.Average(c => (double)c.Estrellas) })
            .SingleOrDefaultAsync(token);
        ViewData["VendedorCalificaciones"] = reputacion?.Cantidad ?? 0;
        if (reputacion?.Cantidad >= 3)
            ViewData["VendedorPromedio"] = reputacion.Promedio;
        if (ficha.Subasta is { } subasta)
        {
            if (subasta is { Estado: 2, OperacionId: int operacionId })
                ViewData["ImporteFinal"] = await db.Set<CumplimientoOperacionSimulada>()
                    .Where(c => c.OperacionId == operacionId).Select(c => (decimal?)c.Importe)
                    .SingleOrDefaultAsync(token);
            var pujas = db.Set<PujaSimulada>().Where(p => p.SubastaId == subasta.SubastaId);
            ViewData["TotalPujas"] = await pujas.CountAsync(token);
            ViewData["Pujas"] = await pujas
                .OrderByDescending(p => p.PujaId).Select(p => new PujaPublica(p.Importe, p.PresentadaEn, p.UsuarioId == Cuenta))
                .Take(25).ToListAsync(token);
        }
        return View(ficha);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Imagen(int id, CancellationToken token)
    {
        var imagen = await Fichas().Where(f => f.Articulo.ArticuloId == id).Select(f => f.Articulo.Imagen).SingleOrDefaultAsync(token);
        if (imagen is null)
            return NotFound();
        if (imagen is "demo-control" or "demo-tenis" or "demo-camiseta")
            return Redirect(Url.Content($"~/img/{imagen}.png"));
        var partes = imagen.Split(':');
        if (partes is not [var clave, var formato] || formato is not ("1" or "2"))
            return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        try { return File(archivos.Abrir(clave), formato == "1" ? "image/jpeg" : "image/png"); }
        catch (IOException) { return NotFound(); }
    }

    [HttpGet, Authorize(Roles = InicializacionRoles.Vendedor)]
    public async Task<IActionResult> Publicar(CancellationToken token)
    {
        if (await CompatibilidadRoles.EsPersonalAsync(db, Cuenta, token))
            return Forbid();
        if (!await db.Users.AnyAsync(u => u.Id == Cuenta && u.EstadoVerificacion == 1, token))
            return AvisarVerificacion();
        await CargarCategoriasAsync(token);
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Vendedor)]
    public async Task<IActionResult> Publicar(string? titulo, string? descripcion, int categoria, byte modalidad,
        decimal importe, decimal? incremento, int? horas, IFormFile? imagen, short? anio, byte modalidadSubasta, CancellationToken token)
    {
        titulo = titulo?.Trim();
        descripcion = descripcion?.Trim();
        if (!ModelState.IsValid || titulo is not { Length: > 0 and <= 150 } || descripcion is not { Length: > 0 and <= 2000 }
            || modalidad is not (1 or 2) || !ImporteValido(importe) || imagen is null
            || anio is < 1800 || anio > comercio.Ahora.Year + 1
            || (modalidad == 2 && modalidadSubasta is < 1 or > 4)
            || (modalidad == 2 && (!ImporteValido(incremento ?? 0) || horas is null or < 1 or > 720)))
            return await ErrorPublicarAsync("Revisa todos los datos del artículo.", token);
        if (!await db.Set<CategoriaArticulo>().AnyAsync(c => c.CategoriaArticuloId == categoria, token))
            return await ErrorPublicarAsync("Selecciona una categoría disponible.", token);

        try
        {
            using var lote = await archivos.GuardarAsync([imagen], token);
            var archivo = lote.Archivos.Single();
            if (archivo.Formato is not (1 or 2))
                return await ErrorPublicarAsync("La imagen debe ser JPG o PNG.", token);
            await using var tx = await db.Database.BeginTransactionAsync(token);
            await comercio.CoordinarAsync(token);
            if (!await PuedeAsync(InicializacionRoles.Vendedor, token))
                return await DenegarComercioAsync(token);
            var publicacion = new PublicacionSimulada { AutorUsuarioId = Cuenta, Titulo = titulo,
                Descripcion = descripcion, EstadoVisibilidad = 1 };
            var articulo = new ArticuloSimulado { Publicacion = publicacion, CategoriaArticuloId = categoria,
                Imagen = $"{archivo.Clave}:{archivo.Formato}", Modalidad = modalidad, Precio = modalidad == 1 ? importe : null,
                Anio = anio, RevisionRequerida = true };
            db.Add(articulo);
            await db.SaveChangesAsync(token);
            db.Add(new RevisionComercial { ArticuloId = articulo.ArticuloId, ValorPropuesto = importe, PresentadaEn = comercio.Ahora });
            if (modalidad == 2)
            {
                var ahora = comercio.Ahora;
                db.Add(new SubastaSimulada { ArticuloId = articulo.ArticuloId, AbreEn = ahora,
                    CierraEn = ahora.AddHours(horas!.Value), Estado = 1, PrecioInicial = importe, IncrementoMinimo = incremento!.Value,
                    ModalidadSubasta = modalidadSubasta });
            }
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 202, ActorUsuarioId = Cuenta,
                PublicacionAfectadaId = publicacion.PublicacionId });
            await db.SaveChangesAsync(token);
            lote.Conservar();
            await tx.CommitAsync(token);
            return RedirectToAction("Indice", "RevisionComercial");
        }
        catch (InvalidDataException error) { return await ErrorPublicarAsync(error.Message, token); }
    }

    [HttpGet, Authorize(Roles = InicializacionRoles.Comprador)]
    public async Task<IActionResult> ConfirmarCompra(int id, CancellationToken token)
    {
        if (!await PuedeAsync(InicializacionRoles.Comprador, token))
            return await DenegarComercioAsync(token);
        var ficha = await Fichas().SingleOrDefaultAsync(x => x.Articulo.ArticuloId == id, token);
        if (ficha is null)
            return NotFound();
        if (ficha.Vendido || ficha.Articulo.Precio is null || ficha.Articulo.Publicacion.AutorUsuarioId == Cuenta
            || await CompatibilidadRoles.EsPersonalAsync(db, ficha.Articulo.Publicacion.AutorUsuarioId, token))
            return ErrorArticulo(id, "Este artículo no está disponible para compra.");
        return View(ficha);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Comprador)]
    public async Task<IActionResult> Comprar(int id, CancellationToken token)
    {
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (!await PuedeAsync(InicializacionRoles.Comprador, token))
            return await DenegarComercioAsync(token);
        var ficha = await Fichas().SingleOrDefaultAsync(x => x.Articulo.ArticuloId == id, token);
        if (ficha is null)
            return NotFound();
        if (ficha.Vendido || ficha.Articulo.Precio is not decimal precio || ficha.Articulo.Publicacion.AutorUsuarioId == Cuenta
            || await CompatibilidadRoles.EsPersonalAsync(db, ficha.Articulo.Publicacion.AutorUsuarioId, token))
            return ErrorArticulo(id, "Este artículo no está disponible para compra.");
        var op = await comercio.CrearOperacionAsync(1, 1, $"Compra de {ficha.Articulo.Publicacion.Titulo}", token,
            (Cuenta, 1), (ficha.Articulo.Publicacion.AutorUsuarioId, 2));
        db.Add(new CompraSimulada { OperacionId = op.OperacionId, ArticuloId = id, ImporteAcordado = precio });
        ciclo.Abrir(op.OperacionId, precio, comercio.Ahora, false);
        var evento = new EventoAuditoria { AccionCodigo = 204, ActorUsuarioId = Cuenta, OperacionAfectadaId = op.OperacionId };
        auditoria.Agregar(evento);
        await db.SaveChangesAsync(token);
        db.Add(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = ficha.Articulo.Publicacion.AutorUsuarioId,
            MensajeConservado = "Se registró una compra simulada de tu artículo. Está pendiente de pago." });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        TempData["ConfirmacionOperacion"] = "Compra registrada. Confirma el pago simulado para continuar.";
        return RedirectToAction("Detalle", "Operaciones", new { id = op.OperacionId });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Comprador)]
    public async Task<IActionResult> Pujar(int id, decimal importe, CancellationToken token)
    {
        if (!ModelState.IsValid || !ImporteValido(importe))
            return ErrorArticulo(id, "Indica un importe válido con hasta dos decimales.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        if (!await PuedeAsync(InicializacionRoles.Comprador, token))
            return await DenegarComercioAsync(token);
        var ficha = await Fichas().SingleOrDefaultAsync(x => x.Articulo.ArticuloId == id, token);
        var ahora = comercio.Ahora;
        if (ficha?.Subasta is not { Estado: 1, ModalidadSubasta: 1 } subasta || ficha.Articulo.Publicacion.AutorUsuarioId == Cuenta
            || ahora < subasta.AbreEn || ahora >= subasta.CierraEn
            || await CompatibilidadRoles.EsPersonalAsync(db, ficha.Articulo.Publicacion.AutorUsuarioId, token))
            return ErrorArticulo(id, "La subasta no admite pujas para esta cuenta.");
        var minimo = ficha.PujaActual is decimal actual ? actual + subasta.IncrementoMinimo : subasta.PrecioInicial;
        if (importe < minimo)
            return ErrorArticulo(id, $"La puja mínima vigente es {minimo:N2}.");
        var puja = new PujaSimulada { SubastaId = subasta.SubastaId, UsuarioId = Cuenta,
            Importe = importe, PresentadaEn = ahora };
        db.Add(puja);
        await db.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 205, ActorUsuarioId = Cuenta,
            PublicacionAfectadaId = ficha.Articulo.PublicacionId, JustificacionHistorica = $"Puja {puja.PujaId} en subasta {subasta.SubastaId}." });
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Articulo), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Actividad(CancellationToken token)
    {
        if (CompatibilidadRoles.EsPersonal(User))
            return Forbid();
        var pujas = await (from p in db.Set<PujaSimulada>()
            join s in db.Set<SubastaSimulada>() on p.SubastaId equals s.SubastaId
            join a in db.Set<ArticuloSimulado>() on s.ArticuloId equals a.ArticuloId
            where p.UsuarioId == Cuenta orderby p.PujaId descending
            select new EntradaPuja(a.ArticuloId, a.Publicacion.Titulo, s.Estado, p.Importe, p.PresentadaEn))
            .Take(50).ToListAsync(token);
        var propias = await Fichas(false).Where(f => f.Articulo.Publicacion.AutorUsuarioId == Cuenta)
            .OrderByDescending(f => f.Articulo.ArticuloId).Take(50).ToListAsync(token);
        var operaciones = await (from p in db.Set<ParticipacionOperacion>()
            join o in db.Set<OperacionSimulada>() on p.OperacionId equals o.OperacionId
            where p.UsuarioId == Cuenta
            group o by o.TipoOperacion into tipos
            select new { Tipo = tipos.Key, Total = tipos.Count() })
            .ToDictionaryAsync(o => o.Tipo, o => o.Total, token);
        var reportes = await db.Set<Reporte>().CountAsync(r => r.DenuncianteUsuarioId == Cuenta, token);
        var controversias = await (from c in db.Set<Controversia>()
            join calificacion in db.Set<Calificacion>() on c.CalificacionId equals calificacion.CalificacionId
            where calificacion.EvaluadoUsuarioId == Cuenta select c).CountAsync(token);
        var sanciones = await restricciones.Medidas(Cuenta).CountAsync(token);
        return View(new ActividadPersonal(propias, pujas, operaciones, reportes, controversias, sanciones));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> ResultadoEscenario(int id, string? compradorCorreo, decimal? importe, CancellationToken token)
    {
        if (!ModelState.IsValid)
            return ErrorArticulo(id, "Verifica el resultado ficticio.");
        await using var tx = await db.Database.BeginTransactionAsync(token);
        await comercio.CoordinarAsync(token);
        var ficha = await Fichas().SingleOrDefaultAsync(x => x.Articulo.ArticuloId == id, token);
        var subasta = await db.Set<SubastaSimulada>().SingleOrDefaultAsync(s => s.ArticuloId == id, token);
        var ahora = comercio.Ahora;
        if (ficha is null || subasta is not { Estado: 1, ModalidadSubasta: > 1 } || subasta.CierraEn > ahora)
            return ErrorArticulo(id, "El escenario debe estar aprobado, haber vencido y carecer de resultado.");

        if (string.IsNullOrWhiteSpace(compradorCorreo))
        {
            subasta.Estado = 3;
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 222, ActorUsuarioId = Cuenta,
                PublicacionAfectadaId = ficha.Articulo.PublicacionId, JustificacionHistorica = $"Escenario {subasta.SubastaId} sin adjudicación." });
        }
        else
        {
            var correo = compradorCorreo.Trim().ToUpperInvariant();
            var comprador = await (from u in db.Users
                join ur in db.UserRoles on u.Id equals ur.UserId
                join r in db.Roles on ur.RoleId equals r.Id
                where u.NormalizedEmail == correo && r.Name == InicializacionRoles.Comprador
                select u.Id).SingleOrDefaultAsync(token);
            if (comprador is null || comprador == ficha.Articulo.Publicacion.AutorUsuarioId || !ImporteValido(importe ?? 0)
                || await CompatibilidadRoles.EsPersonalAsync(db, comprador, token)
                || await CompatibilidadRoles.EsPersonalAsync(db, ficha.Articulo.Publicacion.AutorUsuarioId, token))
                return ErrorArticulo(id, "Selecciona una cuenta compradora distinta y un importe válido.");
            var op = await comercio.CrearOperacionAsync(2, 1, $"Adjudicación de escenario: {ficha.Articulo.Publicacion.Titulo}",
                token, (ficha.Articulo.Publicacion.AutorUsuarioId, 2), (comprador, 3));
            subasta.Estado = 2;
            subasta.OperacionId = op.OperacionId;
            ciclo.Abrir(op.OperacionId, importe!.Value, ahora, true);
            var evento = new EventoAuditoria { AccionCodigo = 223, ActorUsuarioId = Cuenta, OperacionAfectadaId = op.OperacionId };
            auditoria.Agregar(evento);
            await ciclo.NotificarAsync(evento, comprador, "Se registró una adjudicación ficticia. El pago simulado vence en 72 horas.", token);
        }
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return RedirectToAction(nameof(Articulo), new { id });
    }

    internal static IQueryable<FichaArticulo> ConsultarArticulos(ContextoPoliCroupier db, bool visibles = true) =>
        from a in db.Set<ArticuloSimulado>().AsNoTracking().Include(a => a.Publicacion).Include(a => a.Categoria)
        join u in db.Users on a.Publicacion.AutorUsuarioId equals u.Id
        join s in db.Set<SubastaSimulada>() on a.ArticuloId equals s.ArticuloId into subastas
        from s in subastas.DefaultIfEmpty()
        where !visibles || (a.Publicacion.EstadoVisibilidad == 1 && !a.RevisionRequerida)
        select new FichaArticulo
        {
            Articulo = a,
            Vendedor = u.NombreVisible,
            Subasta = s,
            Vendido = db.Set<CompraSimulada>().Any(c => c.ArticuloId == a.ArticuloId),
            PendienteDePago = (from compra in db.Set<CompraSimulada>()
                join cumplimiento in db.Set<CumplimientoOperacionSimulada>() on compra.OperacionId equals cumplimiento.OperacionId
                where compra.ArticuloId == a.ArticuloId && cumplimiento.PagadaEn == null
                select compra.OperacionId).Any(),
            PendienteDeConfirmacion = (from compra in db.Set<CompraSimulada>()
                join cumplimiento in db.Set<CumplimientoOperacionSimulada>() on compra.OperacionId equals cumplimiento.OperacionId
                where compra.ArticuloId == a.ArticuloId && cumplimiento.PagadaEn != null
                    && cumplimiento.PagoConfirmadoEn == null && cumplimiento.EnviadaEn == null
                select compra.OperacionId).Any(),
            PujaActual = db.Set<PujaSimulada>().Where(p => p.SubastaId == s!.SubastaId).Max(p => (decimal?)p.Importe)
        };

    private IQueryable<FichaArticulo> Fichas(bool visibles = true) => ConsultarArticulos(db, visibles);

    private Task<bool> PuedeAsync(string rol, CancellationToken token) =>
        restricciones.PuedeIniciarComercioAsync(Cuenta, rol, token);

    private async Task<IActionResult> DenegarComercioAsync(CancellationToken token) =>
        !await CompatibilidadRoles.EsPersonalAsync(db, Cuenta, token)
            && await db.Users.AnyAsync(u => u.Id == Cuenta && u.EstadoVerificacion != 1, token)
            ? AvisarVerificacion()
            : Forbid();

    private IActionResult AvisarVerificacion()
    {
        TempData["RestriccionComercial"] = "Para publicar, comprar o pujar, primero necesitas que se apruebe tu verificación de identidad. Aquí puedes presentar tus documentos o consultar su estado.";
        return RedirectToAction("Indice", "Identidad");
    }

    internal static bool ImporteValido(decimal importe) => importe > 0 && importe <= 9999999999.99m
        && decimal.Round(importe, 2) == importe;

    private async Task CargarCategoriasAsync(CancellationToken token) => ViewData["Categorias"] =
        await db.Set<CategoriaArticulo>().OrderBy(c => c.Nombre).ToListAsync(token);

    private async Task<IActionResult> ErrorPublicarAsync(string mensaje, CancellationToken token)
    {
        ModelState.AddModelError("", mensaje);
        await CargarCategoriasAsync(token);
        return View(nameof(Publicar));
    }

    private IActionResult ErrorArticulo(int id, string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Articulo), new { id });
    }
}

public sealed record PujaPublica(decimal Importe, DateTime Fecha, bool Propia);
public sealed record EntradaPuja(int ArticuloId, string Titulo, byte Estado, decimal Importe, DateTime Fecha);
public sealed record ActividadPersonal(IReadOnlyList<FichaArticulo> Articulos, IReadOnlyList<EntradaPuja> Pujas,
    IReadOnlyDictionary<byte, int> Operaciones, int Reportes, int Controversias, int Sanciones);
