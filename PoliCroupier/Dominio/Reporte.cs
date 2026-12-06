namespace PoliCroupier.Dominio;

public sealed class Reporte
{
    public int ReporteId { get; set; }
    public string DenuncianteUsuarioId { get; set; } = null!;
    public byte MotivoCodigo { get; set; }
    public string Descripcion { get; set; } = null!;
    public DateTime RegistradoEn { get; set; }
    public byte Estado { get; set; }
    public string? UsuarioReportadoId { get; set; }
    public int? PublicacionReportadaId { get; set; }
    public int? OperacionReportadaId { get; set; }
    public byte? TipoCasoIncumplimiento { get; set; }
    public int? CalificacionReportadaId { get; set; }
    public int? ResenaReportadaId { get; set; }
    public string? ResponsableUsuarioId { get; set; }
    public DateTime? TomadoEn { get; set; }
    public DateTime? CerradoEn { get; set; }
    public string? JustificacionCierre { get; set; }
    public byte? MedidaAplicada { get; set; }
}
