namespace PoliCroupier.Dominio;

public sealed class EvidenciaReporte
{
    public int EvidenciaId { get; set; }
    public int ReporteId { get; set; }
    public int? NumeroIntercambio { get; set; }
    public byte PosicionEvidencia { get; set; }
    public string UbicacionProtegida { get; set; } = null!;
    public byte FormatoValidado { get; set; }
    public int TamanoArchivo { get; set; }
}
