namespace PoliCroupier.Dominio;

public sealed class IntentoEntregaCorreo
{
    public int NotificacionId { get; set; }
    public byte NumeroIntento { get; set; }
    public DateTime IniciadoEn { get; set; }
    public DateTime? FinalizadoEn { get; set; }
    public byte? Resultado { get; set; }
    public string? MotivoFallo { get; set; }
}
