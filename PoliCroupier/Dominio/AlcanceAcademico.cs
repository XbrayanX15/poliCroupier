namespace PoliCroupier.Dominio;

public sealed class PerfilIdentidad
{
    public string UsuarioId { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string ApellidoPaterno { get; set; } = "";
    public string? ApellidoMaterno { get; set; }
    public DateOnly Nacimiento { get; set; }
}

public sealed class ExpedienteIdentidad
{
    public int ExpedienteIdentidadId { get; set; }
    public string UsuarioId { get; set; } = "";
    public string Nombres { get; set; } = "";
    public string ApellidoPaterno { get; set; } = "";
    public string? ApellidoMaterno { get; set; }
    public DateOnly Nacimiento { get; set; }
    public string CurpFicticia { get; set; } = "";
    public string TarjetaDemo { get; set; } = "";
    public DateTime PresentadoEn { get; set; }
    public byte Estado { get; set; }
    public string? RevisorId { get; set; }
    public DateTime? RevisadoEn { get; set; }
    public string? Justificacion { get; set; }
}

public sealed class DocumentoIdentidad
{
    public int ExpedienteIdentidadId { get; set; }
    public byte Tipo { get; set; }
    public string ClavePrivada { get; set; } = "";
}

public sealed class CumplimientoOperacionSimulada
{
    public int OperacionId { get; set; }
    public decimal Importe { get; set; }
    public DateTime AcordadaEn { get; set; }
    public DateTime? PagoVenceEn { get; set; }
    public DateTime? PagadaEn { get; set; }
    public string? ConfirmadorPagoId { get; set; }
    public DateTime? PagoConfirmadoEn { get; set; }
    public string? ReceptorPagoId { get; set; }
    public bool PagoHabilitaEnvio => PagoConfirmadoEn.HasValue || EnviadaEn.HasValue;
    public DateTime? EnvioVenceEn { get; set; }
    public DateTime? EnviadaEn { get; set; }
    public string? ConfirmadorEnvioId { get; set; }
    public string? ReferenciaEnvio { get; set; }
    public DateTime? EntregaVenceEn { get; set; }
    public DateTime? EntregadaEn { get; set; }
    public string? ConfirmadorEntregaId { get; set; }
}

public sealed class CasoIncumplimiento
{
    public int OperacionId { get; set; }
    public byte Tipo { get; set; }
    public DateTime DetectadoEn { get; set; }
    public DateTime? ConfirmadoAutomaticamenteEn { get; set; }
    public string? ResponsableId { get; set; }
    public DateTime? CerradoEn { get; set; }
    public string? Decision { get; set; }
}

public sealed class DispositivoConfiable
{
    public Guid DispositivoConfiableId { get; set; }
    public string UsuarioId { get; set; } = "";
    public byte[] Verificador { get; set; } = [];
    public DateTime EmitidoEn { get; set; }
    public DateTime ExpiraEn { get; set; }
    public DateTime? RevocadoEn { get; set; }
}

public sealed class RevisionComercial
{
    public int RevisionComercialId { get; set; }
    public int ArticuloId { get; set; }
    public DateTime PresentadaEn { get; set; }
    public decimal ValorPropuesto { get; set; }
    public decimal? ValorEstimado { get; set; }
    public bool? Autenticado { get; set; }
    public bool? ValuacionAceptada { get; set; }
    public bool? SubastaValidada { get; set; }
    public string? RevisorId { get; set; }
    public DateTime? RevisadaEn { get; set; }
    public string? Justificacion { get; set; }
}
