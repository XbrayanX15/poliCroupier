namespace PoliCroupier.Dominio;

public sealed class ReglaPoliticaSancion
{
    public int ReglaPoliticaId { get; set; }
    public int NivelGravedadId { get; set; }
    public byte TipoMedida { get; private set; }
    public DateTime VigenteDesde { get; set; }
    public byte? DuracionAutorizada { get; set; }
    public DateTime? RetiradaEn { get; set; }
}
