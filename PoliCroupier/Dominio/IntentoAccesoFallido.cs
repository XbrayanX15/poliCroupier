namespace PoliCroupier.Dominio;

public sealed class IntentoAccesoFallido
{
    public long IntentoId { get; set; }
    public string? UsuarioId { get; set; }
    public DateTime OcurridoEn { get; set; }
    public byte ClaseFallo { get; set; }
}
