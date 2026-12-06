namespace PoliCroupier.Dominio;

public sealed class CategoriaArticulo
{
    public int CategoriaArticuloId { get; set; }
    public string Nombre { get; set; } = "";
}

public sealed class ArticuloSimulado
{
    public int ArticuloId { get; set; }
    public int PublicacionId { get; set; }
    public int CategoriaArticuloId { get; set; }
    public byte Modalidad { get; set; }
    public string Imagen { get; set; } = "";
    public decimal? Precio { get; set; }
    public short? Anio { get; set; }
    public bool RevisionRequerida { get; set; }
    public PublicacionSimulada Publicacion { get; set; } = null!;
    public CategoriaArticulo Categoria { get; set; } = null!;
}

public sealed class CompraSimulada
{
    public int OperacionId { get; set; }
    public int ArticuloId { get; set; }
    public decimal ImporteAcordado { get; set; }
}

public sealed class SubastaSimulada
{
    public int SubastaId { get; set; }
    public int ArticuloId { get; set; }
    public DateTime AbreEn { get; set; }
    public DateTime CierraEn { get; set; }
    public decimal PrecioInicial { get; set; }
    public decimal IncrementoMinimo { get; set; }
    public byte Estado { get; set; }
    public byte ModalidadSubasta { get; set; } = 1;
    public int? OperacionId { get; set; }
}

public sealed class PujaSimulada
{
    public int PujaId { get; set; }
    public int SubastaId { get; set; }
    public string UsuarioId { get; set; } = "";
    public decimal Importe { get; set; }
    public DateTime PresentadaEn { get; set; }
}

public sealed class EventoDeportivoSimulado
{
    public int EventoDeportivoId { get; set; }
    public byte Deporte { get; set; }
    public string Local { get; set; } = "";
    public string Visitante { get; set; } = "";
    public string Imagen { get; set; } = "";
    public DateTime ComienzaEn { get; set; }
    public DateTime CierraEn { get; set; }
    public byte? Resultado { get; set; }
}

public sealed class OpcionPronostico
{
    public int EventoDeportivoId { get; set; }
    public byte NumeroOpcion { get; set; }
    public string Etiqueta { get; set; } = "";
    public decimal Cuota { get; set; }
}

public sealed class PronosticoSimulado
{
    public int OperacionId { get; set; }
    public int EventoDeportivoId { get; set; }
    public byte NumeroOpcion { get; set; }
    public string UsuarioId { get; set; } = "";
    public decimal ImporteFicticio { get; set; }
    public decimal CuotaAcordada { get; set; }
}
