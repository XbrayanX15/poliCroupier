namespace PoliCroupier.Dominio;

public sealed class OperacionSimulada
{
    public int OperacionId { get; set; }
    public string IdentificadorOperacion { get; set; } = null!;
    public byte TipoOperacion { get; set; }
    public byte EstadoOperacion { get; set; }
    public string DescripcionSimulacion { get; set; } = null!;
}
