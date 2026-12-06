namespace PoliCroupier.Dominio;

public sealed class NivelGravedad
{
    public int NivelGravedadId { get; set; }
    public string CodigoNivel { get; set; } = null!;
    public string NombreNivel { get; set; } = null!;
    public byte OrdenGravedad { get; set; }
    public DateTime? RetiradoEn { get; set; }
}
