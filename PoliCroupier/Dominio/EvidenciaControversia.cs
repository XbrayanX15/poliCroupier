namespace PoliCroupier.Dominio;

public sealed class EvidenciaControversia
{
    public int ControversiaId { get; set; }
    public byte PosicionEvidencia { get; set; }
    public string UbicacionProtegida { get; set; } = null!;
    public byte FormatoValidado { get; set; }
    public int TamanoArchivo { get; set; }
}
