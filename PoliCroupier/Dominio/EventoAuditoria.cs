namespace PoliCroupier.Dominio;

public sealed class EventoAuditoria
{
    public int EventoAuditoriaId { get; set; }
    public short AccionCodigo { get; set; }
    public DateTime OcurridoEn { get; set; }
    public string? ActorUsuarioId { get; set; }
    public string? JustificacionHistorica { get; set; }
    public string? UsuarioAfectadoId { get; set; }
    public string? RolContextoId { get; set; }
    public int? OperacionAfectadaId { get; set; }
    public int? PublicacionAfectadaId { get; set; }
    public int? ReporteAfectadoId { get; set; }
    public int? NumeroIntercambioContexto { get; set; }
    public int? ObservacionAfectadaId { get; set; }
    public int? AvisoAfectadoId { get; set; }
    public int? NivelGravedadAfectadoId { get; set; }
    public int? ReglaPoliticaAfectadaId { get; set; }
    public int? PropuestaAfectadaId { get; set; }
    public int? SancionAfectadaId { get; set; }
    public int? CalificacionAfectadaId { get; set; }
    public int? ResenaAfectadaId { get; set; }
    public int? RespuestaResenaAfectadaId { get; set; }
    public int? ControversiaAfectadaId { get; set; }
    public int? ReporteOrigenId { get; set; }
    public int? ControversiaOrigenId { get; set; }
    public int? EntregaCorreoAfectadaId { get; set; }
}
