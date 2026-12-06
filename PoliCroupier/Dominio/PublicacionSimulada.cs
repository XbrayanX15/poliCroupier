namespace PoliCroupier.Dominio;

public sealed class PublicacionSimulada
{
    public int PublicacionId { get; set; }
    public string AutorUsuarioId { get; set; } = null!;
    public string Titulo { get; set; } = null!;
    public string Descripcion { get; set; } = null!;
    public byte EstadoVisibilidad { get; set; }
}
