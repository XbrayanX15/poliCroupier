namespace PoliCroupier.Dominio;

public sealed class ObservacionReporte
{
    public int ObservacionId { get; set; }
    public int ReporteId { get; set; }
    public string Texto { get; set; } = null!;
    public DateTime RegistradaEn { get; set; }
}
