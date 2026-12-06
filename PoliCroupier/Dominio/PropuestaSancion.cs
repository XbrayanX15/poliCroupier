namespace PoliCroupier.Dominio;

public sealed class PropuestaSancion
{
    public int PropuestaId { get; set; }
    public string UsuarioAfectadoId { get; set; } = null!;
    public string ModeradorProponenteId { get; set; } = null!;
    public int ReglaPoliticaId { get; set; }
    public DateTime PresentadaEn { get; set; }
    public string JustificacionPropuesta { get; set; } = null!;
    public string ResumenAntecedentes { get; set; } = null!;
    public int? ReporteOrigenId { get; set; }
    public int? CasoOperacionId { get; set; }
    public byte? CasoTipo { get; set; }
    public byte? DecisionAdministrativa { get; set; }
    public string? AdministradorDecisorId { get; set; }
    public DateTime? DecididaEn { get; set; }
    public string? JustificacionDecision { get; set; }
}
