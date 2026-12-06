namespace PoliCroupier.Dominio;

public sealed class AvisoEntreResponsables
{
    public int AvisoId { get; set; }
    public int ReporteId { get; set; }
    public string RemitenteUsuarioId { get; set; } = null!;
    public string DestinatarioUsuarioId { get; set; } = null!;
    public string TextoAviso { get; set; } = null!;
    public DateTime EnviadoEn { get; set; }
}
