namespace PoliCroupier.Dominio;

public sealed class Calificacion
{
    public int CalificacionId { get; set; }
    public int OperacionId { get; set; }
    public string EvaluadorUsuarioId { get; set; } = null!;
    public string EvaluadoUsuarioId { get; set; } = null!;
    public byte Estrellas { get; set; }
    public DateTime PublicadaEn { get; set; }
    public DateTime? OcultadaEn { get; set; }
}
