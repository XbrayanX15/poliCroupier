using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace PoliCroupier.Presentacion;

public sealed class FiltrosSupervision
{
    [StringLength(100)]
    public string? Buscar { get; set; }

    [Range(1, 5)]
    public byte? Estrellas { get; set; }

    public bool? CalificacionOculta { get; set; }
    public bool? ResenaOculta { get; set; }
    public bool? TieneResena { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public bool AntiguasPrimero { get; set; }
    public int Pagina { get; set; } = 1;

    public bool TieneFiltros => !string.IsNullOrWhiteSpace(Buscar) || Estrellas.HasValue || CalificacionOculta.HasValue
        || ResenaOculta.HasValue || TieneResena.HasValue || Desde.HasValue || Hasta.HasValue;

    public Dictionary<string, string> Rutas(int pagina)
    {
        var ruta = new Dictionary<string, string>();
        void Agregar(string clave, string? valor)
        {
            if (!string.IsNullOrEmpty(valor))
                ruta.Add(clave, valor);
        }

        Agregar("buscar", Buscar);
        Agregar("estrellas", Estrellas?.ToString(CultureInfo.InvariantCulture));
        Agregar("calificacionOculta", CalificacionOculta?.ToString().ToLowerInvariant());
        Agregar("resenaOculta", ResenaOculta?.ToString().ToLowerInvariant());
        Agregar("tieneResena", TieneResena?.ToString().ToLowerInvariant());
        Agregar("desde", Desde?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Agregar("hasta", Hasta?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (AntiguasPrimero)
            ruta.Add("antiguasPrimero", "true");
        if (pagina > 1)
            ruta.Add("pagina", pagina.ToString(CultureInfo.InvariantCulture));
        return ruta;
    }
}

public sealed class CalificacionSupervisada
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
    public int Id { get; init; }
    public string Evaluador { get; init; } = "";
    public string Evaluado { get; init; } = "";
    public byte Estrellas { get; init; }
    public DateTime PublicadaEn { get; init; }
    public bool CalificacionOculta { get; init; }
    public int? ResenaId { get; init; }
    public string? Resena { get; init; }
    public bool ResenaOcultaIndependiente { get; init; }
    public string FolioOperacion { get; init; } = "";
    public byte TipoOperacion { get; init; }
    public string? Articulo { get; init; }

    public string FechaLocal => TimeZoneInfo.ConvertTimeFromUtc(PublicadaEn, Zona)
        .ToString("d MMM yyyy · HH:mm", CultureInfo.GetCultureInfo("es-MX"));
    public string EstadoResena => ResenaId is null ? "Sin reseña" : ResenaOcultaIndependiente ? "Reseña oculta"
        : CalificacionOculta ? "Reseña oculta por calificación" : "Reseña visible";
    public string Tipo => TipoOperacion switch { 1 => "Compra simulada", 2 => "Subasta simulada", _ => "Operación simulada" };
}

public sealed record IndicadoresSupervision(int Total, int ConResena, int CalificacionesOcultas, int ResenasOcultas);
public sealed record ListadoSupervision(FiltrosSupervision Filtros, IndicadoresSupervision Indicadores,
    IReadOnlyList<CalificacionSupervisada> Filas, int Resultados, int Paginas);
public sealed record DetalleSupervision(CalificacionSupervisada Calificacion, string? Respuesta, IReadOnlyList<int> Reportes,
    int? Controversia, FiltrosSupervision Filtros);
