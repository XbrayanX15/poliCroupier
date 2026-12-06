using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public static class CompatibilidadRoles
{
    public static bool EsPersonal(string rol) =>
        rol is InicializacionRoles.Administrador or InicializacionRoles.Moderador or InicializacionRoles.Gestor;

    public static bool EsComercial(string rol) => rol is InicializacionRoles.Comprador or InicializacionRoles.Vendedor;

    public static bool EsPersonal(ClaimsPrincipal cuenta) =>
        cuenta.IsInRole(InicializacionRoles.Administrador) || cuenta.IsInRole(InicializacionRoles.Moderador)
        || cuenta.IsInRole(InicializacionRoles.Gestor);

    public static Task<bool> EsPersonalAsync(ContextoPoliCroupier db, string id, CancellationToken token) =>
        (from asignacion in db.UserRoles
         join rol in db.Roles on asignacion.RoleId equals rol.Id
         where asignacion.UserId == id && (rol.Name == InicializacionRoles.Administrador
             || rol.Name == InicializacionRoles.Moderador || rol.Name == InicializacionRoles.Gestor)
         select rol.Id).AnyAsync(token);

    public static async Task<CompromisosComerciales> ConsultarAsync(ContextoPoliCroupier db, string id, CancellationToken token)
    {
        var operaciones = await (from p in db.Set<ParticipacionOperacion>()
            join o in db.Set<OperacionSimulada>() on p.OperacionId equals o.OperacionId
            where p.UsuarioId == id && o.EstadoOperacion == 1 && o.TipoOperacion != 3
            orderby o.OperacionId select o.IdentificadorOperacion).ToListAsync(token);
        var publicaciones = await (from a in db.Set<ArticuloSimulado>()
            where a.Publicacion.AutorUsuarioId == id && a.Publicacion.EstadoVisibilidad == 1
                && (!a.RevisionRequerida || db.Set<RevisionComercial>().Any(r => r.ArticuloId == a.ArticuloId && r.RevisadaEn == null))
                && (a.Modalidad == 1 && !db.Set<CompraSimulada>().Any(c => c.ArticuloId == a.ArticuloId)
                    || a.Modalidad == 2 && db.Set<SubastaSimulada>().Any(s => s.ArticuloId == a.ArticuloId && s.Estado == 1))
            orderby a.ArticuloId select "#" + a.ArticuloId + " " + a.Publicacion.Titulo).ToListAsync(token);
        var subastas = await (from s in db.Set<SubastaSimulada>()
            join a in db.Set<ArticuloSimulado>() on s.ArticuloId equals a.ArticuloId
            where s.Estado == 1 && a.Publicacion.EstadoVisibilidad == 1 && (a.Publicacion.AutorUsuarioId == id
                && (!a.RevisionRequerida || db.Set<RevisionComercial>().Any(r => r.ArticuloId == a.ArticuloId && r.RevisadaEn == null))
                || db.Set<PujaSimulada>().Any(p => p.SubastaId == s.SubastaId && p.UsuarioId == id))
            orderby s.SubastaId select "#" + s.SubastaId + " " + a.Publicacion.Titulo).ToListAsync(token);
        var apuestas = await (from p in db.Set<PronosticoSimulado>()
            join o in db.Set<OperacionSimulada>() on p.OperacionId equals o.OperacionId
            join e in db.Set<EventoDeportivoSimulado>() on p.EventoDeportivoId equals e.EventoDeportivoId
            where p.UsuarioId == id && (o.EstadoOperacion == 1 || e.Resultado == null)
            orderby o.OperacionId select o.IdentificadorOperacion).ToListAsync(token);
        return new(operaciones, publicaciones, subastas, apuestas);
    }
}

public sealed record CompromisosComerciales(IReadOnlyList<string> Operaciones, IReadOnlyList<string> Publicaciones,
    IReadOnlyList<string> Subastas, IReadOnlyList<string> Apuestas)
{
    public bool Existen => Operaciones.Count + Publicaciones.Count + Subastas.Count + Apuestas.Count > 0;
}
