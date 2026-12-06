using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class ModalidadesComerciales(UserManager<Usuario> usuarios, ContextoPoliCroupier db, RegistroAuditoria auditoria)
{
    public async Task HabilitarAsync(Usuario cuenta, byte modalidad, CancellationToken token)
    {
        if (await CompatibilidadRoles.EsPersonalAsync(db, cuenta.Id, token))
            throw new InvalidOperationException("Las cuentas del personal no pueden activar modalidades comerciales.");

        var roles = modalidad switch
        {
            1 => new[] { InicializacionRoles.Comprador },
            2 => new[] { InicializacionRoles.Vendedor },
            3 => new[] { InicializacionRoles.Comprador, InicializacionRoles.Vendedor },
            _ => throw new ArgumentOutOfRangeException(nameof(modalidad))
        };

        foreach (var rol in roles)
        {
            if (await usuarios.IsInRoleAsync(cuenta, rol))
                continue;
            var resultado = await usuarios.AddToRoleAsync(cuenta, rol);
            if (!resultado.Succeeded)
                throw new InvalidOperationException("No se confirmó la modalidad comercial.");
            var nombre = usuarios.NormalizeName(rol);
            var id = await db.Roles.Where(r => r.NormalizedName == nombre).Select(r => r.Id).SingleAsync(token);
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 212, ActorUsuarioId = cuenta.Id,
                UsuarioAfectadoId = cuenta.Id, RolContextoId = id });
        }
        await db.SaveChangesAsync(token);
    }
}
