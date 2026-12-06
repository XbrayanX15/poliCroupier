using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using PoliCroupier.Dominio;

namespace PoliCroupier.Servicios;

public sealed class IdentidadPrincipal(UserManager<Usuario> usuarios, RoleManager<Rol> roles,
    IOptions<IdentityOptions> opciones) : UserClaimsPrincipalFactory<Usuario, Rol>(usuarios, roles, opciones)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(Usuario usuario)
    {
        var identidad = await base.GenerateClaimsAsync(usuario);
        var rolesActuales = identidad.FindAll(identidad.RoleClaimType).ToArray();
        if (rolesActuales.Any(r => CompatibilidadRoles.EsPersonal(r.Value)))
        {
            foreach (var rol in rolesActuales.Where(r => CompatibilidadRoles.EsComercial(r.Value)))
                identidad.RemoveClaim(rol);
        }
        identidad.AddClaim(new Claim("nombre_visible", usuario.NombreVisible));
        return identidad;
    }
}
