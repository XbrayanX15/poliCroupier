using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

internal static class CatalogoAuditoria
{
    private static readonly string[] Referencias =
    [
        nameof(EventoAuditoria.UsuarioAfectadoId), nameof(EventoAuditoria.RolContextoId),
        nameof(EventoAuditoria.OperacionAfectadaId), nameof(EventoAuditoria.PublicacionAfectadaId),
        nameof(EventoAuditoria.ReporteAfectadoId), nameof(EventoAuditoria.NumeroIntercambioContexto),
        nameof(EventoAuditoria.ObservacionAfectadaId), nameof(EventoAuditoria.AvisoAfectadoId),
        nameof(EventoAuditoria.NivelGravedadAfectadoId), nameof(EventoAuditoria.ReglaPoliticaAfectadaId),
        nameof(EventoAuditoria.PropuestaAfectadaId), nameof(EventoAuditoria.SancionAfectadaId),
        nameof(EventoAuditoria.CalificacionAfectadaId), nameof(EventoAuditoria.ResenaAfectadaId),
        nameof(EventoAuditoria.RespuestaResenaAfectadaId), nameof(EventoAuditoria.ControversiaAfectadaId),
        nameof(EventoAuditoria.ReporteOrigenId), nameof(EventoAuditoria.ControversiaOrigenId),
        nameof(EventoAuditoria.EntregaCorreoAfectadaId)
    ];

    internal static string RestriccionReferencias => string.Join(" OR\n", new[]
    {
        Rama("101, 102"),
        Rama("103, 104", true, false, "UsuarioAfectadoId"),
        Rama("105, 106", false, false, "UsuarioAfectadoId"),
        Rama("107, 108", false, false, "UsuarioAfectadoId", "RolContextoId"),
        Rama("201", false, false, "OperacionAfectadaId"),
        Rama("202", false, false, "PublicacionAfectadaId"),
        Rama("203", false, false, "PublicacionAfectadaId", "ReporteOrigenId"),
        Rama("204, 206", false, false, "OperacionAfectadaId"),
        Rama("205", false, true, "PublicacionAfectadaId"),
        Rama("207", true, false, "OperacionAfectadaId"),
        Rama("208", true, false, "PublicacionAfectadaId"),
        Rama("209, 210", false, true),
        Rama("211", false, true, "PublicacionAfectadaId"),
        Rama("212", false, false, "UsuarioAfectadoId", "RolContextoId"),
        Rama("213, 214, 215", false, false, "OperacionAfectadaId"),
        Rama("216", true, true, "OperacionAfectadaId"),
        Rama("217, 218", false, true, "OperacionAfectadaId"),
        Rama("219, 220", false, true, "PublicacionAfectadaId"),
        Rama("221", false, true),
        Rama("222", false, true, "PublicacionAfectadaId"),
        Rama("223", false, false, "OperacionAfectadaId"),
        Rama("224, 225, 226", false, true, "OperacionAfectadaId"),
        Rama("227", false, false, "OperacionAfectadaId"),
        Rama("228", false, true, "OperacionAfectadaId"),
        Rama("109, 110, 111", false, true, "UsuarioAfectadoId"),
        Rama("112, 113, 114"),
        Rama("301, 302, 307, 308", false, false, "ReporteAfectadoId"),
        Rama("303, 304", false, false, "ReporteAfectadoId", "NumeroIntercambioContexto"),
        Rama("309", false, false, "ReporteAfectadoId", "NumeroIntercambioContexto"),
        Rama("305", false, false, "ObservacionAfectadaId"),
        Rama("306", false, false, "AvisoAfectadoId"),
        Rama("401, 402", false, false, "NivelGravedadAfectadoId"),
        Rama("403", false, true, "NivelGravedadAfectadoId"),
        Rama("404", false, false, "ReglaPoliticaAfectadaId"),
        // El nivel de la versión retirada se obtiene de ReglaPoliticaSancion.
        Rama("405", false, true, "ReglaPoliticaAfectadaId"),
        Rama("406, 407, 408", false, false, "PropuestaAfectadaId"),
        Rama("409, 410, 411, 412", false, false, "SancionAfectadaId"),
        Rama("413", true, false, "SancionAfectadaId"),
        Rama("501", false, false, "CalificacionAfectadaId"),
        Rama("502", false, false, "ResenaAfectadaId"),
        Rama("503", false, false, "RespuestaResenaAfectadaId"),
        Rama("504, 505", false, false, "ControversiaAfectadaId"),
        Rama("506", false, false, "CalificacionAfectadaId", "ReporteOrigenId"),
        Rama("506", false, false, "CalificacionAfectadaId", "ControversiaOrigenId"),
        Rama("507", false, false, "ResenaAfectadaId", "ReporteOrigenId"),
        Rama("601", true, false, "EntregaCorreoAfectadaId"),
        Rama("602", true, true, "EntregaCorreoAfectadaId")
    });

    private static string Rama(string codigos, bool automatica = false, bool exigeJustificacion = false,
        params string[] obligatorias)
    {
        var condiciones = new List<string>
        {
            $"[AccionCodigo] IN ({codigos})",
            automatica ? "[ActorUsuarioId] IS NULL" : "[ActorUsuarioId] IS NOT NULL"
        };

        if (exigeJustificacion)
        {
            condiciones.Add("[JustificacionHistorica] IS NOT NULL");
        }

        condiciones.AddRange(Referencias.Select(referencia =>
            $"[{referencia}] IS {(obligatorias.Contains(referencia) ? "NOT " : "")}NULL"));

        return "(" + string.Join(" AND ", condiciones) + ")";
    }
}
