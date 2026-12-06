namespace PoliCroupier.Dominio;

public sealed class SancionAplicada
{
    public int SancionId { get; set; }
    public DateTime AplicadaEn { get; set; }
    public int? PropuestaId { get; set; }
    public string? UsuarioAdvertidoId { get; set; }
    public int? ReporteAdvertenciaId { get; set; }
    public DateTime? RevocadaEn { get; set; }
    public string? AdministradorRevocadorId { get; set; }
    public string? MotivoRevocacion { get; set; }
    public DateTime? VencimientoProcesadoEn { get; set; }
}
