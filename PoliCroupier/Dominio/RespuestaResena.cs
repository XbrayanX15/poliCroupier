namespace PoliCroupier.Dominio;

public sealed class RespuestaResena
{
    public int ResenaId { get; set; }
    public string TextoRespuesta { get; set; } = null!;
    public DateTime PublicadaEn { get; set; }
}
