using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Presentacion;

namespace PoliCroupier.Controladores;

[Authorize(Roles = InicializacionRoles.Gestor)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SupervisionReputacionController(ContextoPoliCroupier contexto) : Controller
{
    private const int PorPagina = 15;
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");

    [HttpGet]
    public async Task<IActionResult> Indice(FiltrosSupervision filtros, CancellationToken token)
    {
        ViewData["EspacioReputacion"] = true;
        if (filtros.Desde > filtros.Hasta)
            ModelState.AddModelError(nameof(filtros.Hasta), "La fecha final debe ser igual o posterior a la inicial.");
        if (filtros.Desde == DateOnly.MinValue || filtros.Hasta == DateOnly.MaxValue)
            ModelState.AddModelError("", "El rango de fechas está fuera del intervalo admitido.");

        await using var lectura = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var indicadores = await (from c in contexto.Set<Calificacion>().AsNoTracking()
            join resena in contexto.Set<Resena>() on c.CalificacionId equals resena.CalificacionId into resenas
            from r in resenas.DefaultIfEmpty()
            group new { c, r } by 1 into grupo
            select new IndicadoresSupervision(grupo.Count(), grupo.Count(x => x.r != null),
                grupo.Count(x => x.c.OcultadaEn != null),
                grupo.Count(x => x.r != null && (x.c.OcultadaEn != null || x.r.OcultadaIndependientementeEn != null))))
            .SingleOrDefaultAsync(token) ?? new(0, 0, 0, 0);

        if (!ModelState.IsValid)
        {
            await lectura.CommitAsync(token);
            return View(new ListadoSupervision(filtros, indicadores, [], 0, 1));
        }

        var consulta = Filtrar(filtros);
        var total = filtros.TieneFiltros ? await consulta.CountAsync(token) : indicadores.Total;
        var paginas = Math.Max(1, (int)Math.Ceiling((double)total / PorPagina));
        filtros.Pagina = Math.Clamp(filtros.Pagina, 1, paginas);
        var ordenada = filtros.AntiguasPrimero ? consulta.OrderBy(c => c.PublicadaEn).ThenBy(c => c.Id)
            : consulta.OrderByDescending(c => c.PublicadaEn).ThenByDescending(c => c.Id);
        var filas = await ordenada.Skip((filtros.Pagina - 1) * PorPagina).Take(PorPagina).ToListAsync(token);
        await lectura.CommitAsync(token);
        return View(new ListadoSupervision(filtros, indicadores, filas, total, paginas));
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, FiltrosSupervision filtros, CancellationToken token)
    {
        ViewData["EspacioReputacion"] = true;
        var calificacion = await Consultar().SingleOrDefaultAsync(c => c.Id == id, token);
        if (calificacion is null)
            return NotFound();

        var respuesta = await contexto.Set<RespuestaResena>().AsNoTracking()
            .Where(r => r.ResenaId == calificacion.ResenaId).Select(r => r.TextoRespuesta).SingleOrDefaultAsync(token);
        var cuenta = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var reportes = await contexto.Set<Reporte>().AsNoTracking().Where(r => r.ResponsableUsuarioId == cuenta
            && (r.CalificacionReportadaId == id || calificacion.ResenaId != null && r.ResenaReportadaId == calificacion.ResenaId))
            .OrderByDescending(r => r.ReporteId).Select(r => r.ReporteId).ToListAsync(token);
        var controversia = await contexto.Set<Controversia>().AsNoTracking().Where(c => c.CalificacionId == id)
            .Select(c => (int?)c.ControversiaId).SingleOrDefaultAsync(token);
        return View(new DetalleSupervision(calificacion, respuesta, reportes, controversia, filtros));
    }

    private IQueryable<CalificacionSupervisada> Filtrar(FiltrosSupervision filtros)
    {
        var consulta = Consultar();
        if (filtros.Buscar?.Trim() is { Length: > 0 } buscar)
            consulta = consulta.Where(c => c.Evaluador.Contains(buscar) || c.Evaluado.Contains(buscar)
                || c.FolioOperacion.Contains(buscar) || c.Articulo != null && c.Articulo.Contains(buscar));
        if (filtros.Estrellas is byte estrellas)
            consulta = consulta.Where(c => c.Estrellas == estrellas);
        if (filtros.CalificacionOculta is bool calificacionOculta)
            consulta = consulta.Where(c => c.CalificacionOculta == calificacionOculta);
        if (filtros.ResenaOculta is bool resenaOculta)
            consulta = consulta.Where(c => c.ResenaId != null && (c.CalificacionOculta || c.ResenaOcultaIndependiente) == resenaOculta);
        if (filtros.TieneResena is bool tieneResena)
            consulta = consulta.Where(c => (c.ResenaId != null) == tieneResena);
        if (filtros.Desde is DateOnly desde)
        {
            var inicio = InicioUtc(desde);
            consulta = consulta.Where(c => c.PublicadaEn >= inicio);
        }
        if (filtros.Hasta is DateOnly hasta)
        {
            var finExclusivo = InicioUtc(hasta.AddDays(1));
            consulta = consulta.Where(c => c.PublicadaEn < finExclusivo);
        }
        return consulta;
    }

    private IQueryable<CalificacionSupervisada> Consultar() =>
        from c in contexto.Set<Calificacion>().AsNoTracking()
        join autor in contexto.Users on c.EvaluadorUsuarioId equals autor.Id
        join evaluado in contexto.Users on c.EvaluadoUsuarioId equals evaluado.Id
        join operacion in contexto.Set<OperacionSimulada>() on c.OperacionId equals operacion.OperacionId
        join resena in contexto.Set<Resena>() on c.CalificacionId equals resena.CalificacionId into resenas
        from r in resenas.DefaultIfEmpty()
        select new CalificacionSupervisada
        {
            Id = c.CalificacionId, Evaluador = autor.NombreVisible, Evaluado = evaluado.NombreVisible,
            Estrellas = c.Estrellas, PublicadaEn = c.PublicadaEn, CalificacionOculta = c.OcultadaEn != null,
            ResenaId = r == null ? null : r.ResenaId, Resena = r == null ? null : r.TextoResena,
            ResenaOcultaIndependiente = r != null && r.OcultadaIndependientementeEn != null,
            FolioOperacion = operacion.IdentificadorOperacion, TipoOperacion = operacion.TipoOperacion,
            Articulo = (from compra in contexto.Set<CompraSimulada>()
                        join a in contexto.Set<ArticuloSimulado>() on compra.ArticuloId equals a.ArticuloId
                        where compra.OperacionId == c.OperacionId select a.Publicacion.Titulo).FirstOrDefault()
                ?? (from subasta in contexto.Set<SubastaSimulada>()
                    join a in contexto.Set<ArticuloSimulado>() on subasta.ArticuloId equals a.ArticuloId
                    where subasta.OperacionId == c.OperacionId select a.Publicacion.Titulo).FirstOrDefault()
        };

    private static DateTime InicioUtc(DateOnly dia) => TimeZoneInfo.ConvertTimeToUtc(dia.ToDateTime(TimeOnly.MinValue), Zona);
}
