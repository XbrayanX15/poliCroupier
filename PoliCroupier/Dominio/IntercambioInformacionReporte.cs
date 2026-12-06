namespace PoliCroupier.Dominio;

public sealed class IntercambioInformacionReporte
{
    public int ReporteId { get; set; }
    public int NumeroIntercambio { get; set; }
    public string DatosSolicitados { get; set; } = null!;
    public string JustificacionSolicitud { get; set; } = null!;
    public DateTime SolicitadoEn { get; set; }
    public string? TextoRespuesta { get; set; }
    public DateTime? RespondidoEn { get; set; }
    public string? UsuarioReportadoDestinatarioId { get; set; }
    public DateTime? CerradoSinRespuestaEn { get; set; }
}
