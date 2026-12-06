namespace PoliCroupier.Dominio;

public sealed class DesafioAcceso
{
    public string UsuarioId { get; set; } = null!;
    public Guid DesafioId { get; set; }
    public DateTime EmitidoEn { get; set; }
    public byte[] VerificadorCodigo { get; set; } = [];
    public short VersionClaveVerificador { get; set; }
    public byte EstadoEntrega { get; set; }
    public byte CantidadIntentosEntrega { get; set; }
    public DateTime? ConsumidoEn { get; set; }
}
