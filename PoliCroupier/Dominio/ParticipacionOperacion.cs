namespace PoliCroupier.Dominio;

public sealed class ParticipacionOperacion
{
    public int OperacionId { get; set; }
    public string UsuarioId { get; set; } = null!;
    public byte FuncionParticipante { get; set; }
}
