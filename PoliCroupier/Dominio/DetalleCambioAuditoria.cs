namespace PoliCroupier.Dominio;

public sealed class DetalleCambioAuditoria
{
    public int EventoAuditoriaId { get; set; }
    public short CampoCodigo { get; set; }
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
}
