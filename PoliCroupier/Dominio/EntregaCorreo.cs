namespace PoliCroupier.Dominio;

public sealed class EntregaCorreo
{
    public int NotificacionId { get; set; }
    public string CorreoDestino { get; set; } = null!;
    public DateTime ProgramadaEn { get; set; }
}
