using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ElegibilidadAcceso(ContextoPoliCroupier contexto, TimeProvider reloj)
{
    public async Task<bool> PermiteAccesoAsync(Usuario usuario, CancellationToken cancelacion)
    {
        var ahora = reloj.GetUtcNow();
        return usuario.EstadoCuenta == 1 && !(usuario.LockoutEnd > ahora)
            && !await (
                from sancion in contexto.Set<SancionAplicada>()
                join propuesta in contexto.Set<PropuestaSancion>()
                    on sancion.PropuestaId equals (int?)propuesta.PropuestaId
                join regla in contexto.Set<ReglaPoliticaSancion>()
                    on propuesta.ReglaPoliticaId equals regla.ReglaPoliticaId
                where propuesta.UsuarioAfectadoId == usuario.Id
                    && regla.DuracionAutorizada == null && sancion.RevocadaEn == null
                    && sancion.AplicadaEn <= ahora.UtcDateTime
                select sancion.SancionId).AnyAsync(cancelacion);
    }

    public async Task ValidarSesionAsync(Microsoft.AspNetCore.Authentication.Cookies.CookieValidatePrincipalContext cookie)
    {
        var acceso = cookie.HttpContext.RequestServices.GetRequiredService<SignInManager<Usuario>>();
        var usuario = await acceso.ValidateSecurityStampAsync(cookie.Principal);
        if (usuario is null || !await PermiteAccesoAsync(usuario, cookie.HttpContext.RequestAborted))
        {
            cookie.RejectPrincipal();
            await acceso.SignOutAsync();
            return;
        }
        cookie.ReplacePrincipal(await acceso.CreateUserPrincipalAsync(usuario));
    }
}
