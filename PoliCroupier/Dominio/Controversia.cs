namespace PoliCroupier.Dominio;

public sealed class Controversia
{
    public int ControversiaId { get; set; }
    public int CalificacionId { get; set; }
    public string MotivoInconformidad { get; set; } = null!;
    public DateTime PresentadaEn { get; set; }
    public byte? Decision { get; set; }
    public string? JustificacionResolucion { get; set; }
    public string? GestorResolutorUsuarioId { get; set; }
    public DateTime? ResueltaEn { get; set; }
}
