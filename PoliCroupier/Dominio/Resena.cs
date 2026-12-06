namespace PoliCroupier.Dominio;

public sealed class Resena
{
    public int ResenaId { get; set; }
    public int CalificacionId { get; set; }
    public string TextoResena { get; set; } = null!;
    public DateTime? OcultadaIndependientementeEn { get; set; }
}
