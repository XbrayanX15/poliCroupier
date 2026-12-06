using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Controladores;

public sealed class FilaResumen
{
    public required string Folio { get; init; }
    public required string Concepto { get; init; }
    public DateTime? Fecha { get; init; }
    public int Estado { get; init; }
}
public sealed record InformeResumen(string Categoria, int Total, int Pagina, IReadOnlyList<FilaResumen> Filas);

[Authorize(Roles = InicializacionRoles.Administrador)]
public sealed class ResumenController(ContextoPoliCroupier contexto) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Indice(string categoria = "usuarios", int? estado = null, DateOnly? desde = null,
        DateOnly? hasta = null, int pagina = 1, CancellationToken token = default)
    {
        if (pagina is < 1 or > 100000 || hasta == DateOnly.MaxValue || (desde != null && hasta != null && desde > hasta))
            return BadRequest("Revisa la página y el intervalo.");
        IQueryable<FilaResumen>? consulta = categoria switch
        {
            "usuarios" => contexto.Users.AsNoTracking()
                .Select(u => new FilaResumen { Folio = u.Id, Concepto = u.NombreVisible, Estado = u.EstadoCuenta }),
            "reportes" => contexto.Set<Reporte>().AsNoTracking()
                .Select(r => new FilaResumen { Folio = r.ReporteId.ToString(), Concepto = "Reporte",
                    Fecha = r.RegistradoEn, Estado = r.Estado }),
            "sanciones" => from s in contexto.Set<SancionAplicada>().AsNoTracking()
                join p in contexto.Set<PropuestaSancion>() on s.PropuestaId equals (int?)p.PropuestaId into propuestas
                from p in propuestas.DefaultIfEmpty()
                join r in contexto.Set<ReglaPoliticaSancion>() on p.ReglaPoliticaId equals r.ReglaPoliticaId into reglas
                from r in reglas.DefaultIfEmpty()
                select new FilaResumen { Folio = s.SancionId.ToString(), Concepto = s.PropuestaId == null ? "Advertencia"
                    : r.DuracionAutorizada == null ? "Baja definitiva" : "Suspensión", Fecha = s.AplicadaEn,
                    Estado = s.PropuestaId == null ? 0 : r.DuracionAutorizada == null ? 2 : 1 },
            "operaciones" => contexto.Set<OperacionSimulada>().AsNoTracking()
                .Select(o => new FilaResumen { Folio = o.IdentificadorOperacion,
                    Concepto = o.TipoOperacion == 1 ? "Compra" : o.TipoOperacion == 2 ? "Subasta" : "Apuesta deportiva",
                    Estado = o.EstadoOperacion }),
            _ => null
        };
        if (consulta is null)
            return NotFound();
        if (estado is int codigo)
            consulta = consulta.Where(f => f.Estado == codigo);
        if (categoria is "reportes" or "sanciones")
        {
            if (desde is DateOnly inicio)
            {
                var fecha = inicio.ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(f => f.Fecha >= fecha);
            }
            if (hasta is DateOnly fin)
            {
                var fecha = fin.AddDays(1).ToDateTime(TimeOnly.MinValue);
                consulta = consulta.Where(f => f.Fecha < fecha);
            }
        }

        await using var lectura = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable, token);
        var total = await consulta.CountAsync(token);
        var ordenadas = categoria is "reportes" or "sanciones"
            ? consulta.OrderByDescending(f => f.Fecha).ThenBy(f => f.Folio)
            : consulta.OrderBy(f => f.Folio);
        var filas = await ordenadas
            .Skip((pagina - 1) * 25).Take(25).ToListAsync(token);
        await lectura.CommitAsync(token);

        ViewData["Desde"] = desde?.ToString("yyyy-MM-dd");
        ViewData["Hasta"] = hasta?.ToString("yyyy-MM-dd");
        ViewData["Estado"] = estado;
        return View(new InformeResumen(categoria, total, pagina, filas));
    }
}
