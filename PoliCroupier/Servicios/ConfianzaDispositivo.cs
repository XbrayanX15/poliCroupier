using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ConfianzaDispositivo(ContextoPoliCroupier db, UserManager<Usuario> usuarios, TimeProvider reloj)
{
    public const string Cookie = "PoliCroupier.Dispositivo";
    public DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    public async Task<bool> EsPrivilegiadoAsync(Usuario cuenta)
    {
        var roles = await usuarios.GetRolesAsync(cuenta);
        return roles.Any(r => r is InicializacionRoles.Administrador or InicializacionRoles.Moderador or InicializacionRoles.Gestor);
    }

    public async Task<bool> ValidarAsync(Usuario usuario, string? cookie, CancellationToken token)
    {
        if (cookie is not { Length: 97 } || !Guid.TryParseExact(cookie[..32], "N", out var id)
            || cookie[32] != '.' || await EsPrivilegiadoAsync(usuario))
            return false;
        var dispositivo = await db.Set<DispositivoConfiable>().AsNoTracking().SingleOrDefaultAsync(
            d => d.DispositivoConfiableId == id && d.UsuarioId == usuario.Id, token);
        return dispositivo is { RevocadoEn: null } && Ahora < dispositivo.ExpiraEn
            && CryptographicOperations.FixedTimeEquals(dispositivo.Verificador, Verificador(usuario, cookie));
    }

    public string Crear(Usuario usuario)
    {
        var id = Guid.NewGuid();
        var token = $"{id:N}.{Convert.ToHexString(RandomNumberGenerator.GetBytes(32))}";
        var ahora = Ahora;
        db.Add(new DispositivoConfiable { DispositivoConfiableId = id, UsuarioId = usuario.Id,
            Verificador = Verificador(usuario, token), EmitidoEn = ahora, ExpiraEn = ahora.AddDays(60) });
        return token;
    }

    public static CookieOptions OpcionesCookie() => new()
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", MaxAge = TimeSpan.FromDays(60)
    };

    private static byte[] Verificador(Usuario usuario, string token) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{token}:{usuario.SecurityStamp}:{usuario.NormalizedEmail}"));
}
