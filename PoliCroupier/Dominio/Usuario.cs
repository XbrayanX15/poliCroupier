using Microsoft.AspNetCore.Identity;

namespace PoliCroupier.Dominio;

public sealed class Usuario : IdentityUser
{
    public string NombreVisible { get; set; } = null!;
    public byte EstadoCuenta { get; set; }
    public byte EstadoVerificacion { get; set; }
    public DateTime? FechaActualizacionVerificacion { get; set; }
}
