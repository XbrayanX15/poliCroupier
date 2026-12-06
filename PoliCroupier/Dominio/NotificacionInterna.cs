namespace PoliCroupier.Dominio;

public sealed class NotificacionInterna
{
    public int NotificacionId { get; set; }
    public int EventoAuditoriaId { get; set; }
    public string DestinatarioUsuarioId { get; set; } = null!;
    public string? MensajeConservado { get; set; }
    public DateTime? FechaLectura { get; set; }
}
