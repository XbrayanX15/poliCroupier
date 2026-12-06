using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class MedidaUsuario
{
    public int Folio { get; init; }
    public DateTime AplicadaEn { get; init; }
    public byte? Duracion { get; init; }
    public DateTime? RevocadaEn { get; init; }
    public string? Motivo { get; init; }
    public bool EsAdvertencia { get; init; }
    public DateTime? VenceEn => Duracion switch
    {
        1 => AplicadaEn.AddDays(7), 2 => AplicadaEn.AddDays(14),
        3 => AplicadaEn.AddMonths(1), 4 => AplicadaEn.AddMonths(3), _ => null
    };

    public bool Vigente(DateTime ahora) => !EsAdvertencia && RevocadaEn is null && AplicadaEn <= ahora
        && (VenceEn is null || ahora < VenceEn);
}

public sealed class RestriccionesCuenta(ContextoPoliCroupier contexto, TimeProvider reloj, UserManager<Usuario> usuarios)
{
    public async Task<bool> PuedeIniciarComercioAsync(string id, string rol, CancellationToken token) =>
        await BloquearAsync(id, token) is { EstadoCuenta: 1, EstadoVerificacion: 1 } cuenta
        && !await CompatibilidadRoles.EsPersonalAsync(contexto, id, token)
        && await usuarios.IsInRoleAsync(cuenta, rol) && await PuedeParticiparAsync(id, token);

    public IQueryable<MedidaUsuario> Medidas(string cuenta) =>
        from sancion in contexto.Set<SancionAplicada>().AsNoTracking()
        join propuesta in contexto.Set<PropuestaSancion>() on sancion.PropuestaId equals (int?)propuesta.PropuestaId
        join regla in contexto.Set<ReglaPoliticaSancion>() on propuesta.ReglaPoliticaId equals regla.ReglaPoliticaId
        where propuesta.UsuarioAfectadoId == cuenta
        select new MedidaUsuario { Folio = sancion.SancionId, AplicadaEn = sancion.AplicadaEn,
            Duracion = regla.DuracionAutorizada, RevocadaEn = sancion.RevocadaEn,
            Motivo = propuesta.JustificacionDecision ?? propuesta.JustificacionPropuesta, EsAdvertencia = false };

    public async Task<bool> PuedeParticiparAsync(string cuenta, CancellationToken token)
    {
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var medidas = await Medidas(cuenta).Where(m => m.RevocadaEn == null).ToListAsync(token);
        return !medidas.Any(m => m.Vigente(ahora));
    }

    public Task<Usuario?> BloquearAsync(string id, CancellationToken token) =>
        contexto.Users.FromSqlInterpolated(
            $"SELECT * FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK) WHERE UsuarioId = {id}")
            .SingleOrDefaultAsync(token);
}

