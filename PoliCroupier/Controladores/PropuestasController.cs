using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record PropuestasPagina(IReadOnlyList<PropuestaSancion> Propuestas,
    IReadOnlyList<ReglaPoliticaSancion> Reglas, IReadOnlyDictionary<int, int> Sanciones);
public sealed record MedidaPropuesta(string Nivel, byte? Duracion);

[Authorize(Roles = InicializacionRoles.Moderador + "," + InicializacionRoles.Administrador)]
public sealed class PropuestasController(RegistroNotificaciones notificaciones, ContextoPoliCroupier contexto, RestriccionesCuenta restricciones,
    RegistroAuditoria auditoria, TimeProvider reloj, ComercioSimulado comercio) : Controller
{
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Indice(int? antesDe, int? casoOperacion, byte? casoTipo, CancellationToken token)
    {
        var administrador = User.IsInRole(InicializacionRoles.Administrador);
        ViewData["CasoOperacion"] = casoOperacion;
        ViewData["CasoTipo"] = casoTipo;
        var propuestas = await contexto.Set<PropuestaSancion>().AsNoTracking()
            .Where(p => (administrador || p.ModeradorProponenteId == Cuenta) && (antesDe == null || p.PropuestaId < antesDe))
            .OrderByDescending(p => p.PropuestaId).Take(26).ToListAsync(token);
        if (propuestas.Count == 26)
        {
            propuestas.RemoveAt(25);
            ViewData["Siguiente"] = propuestas[^1].PropuestaId;
        }
        var reglas = await contexto.Set<ReglaPoliticaSancion>().AsNoTracking().Where(r => r.RetiradaEn == null)
            .OrderBy(r => r.ReglaPoliticaId).Take(100).ToListAsync(token);
        var ids = propuestas.Select(p => p.PropuestaId).ToArray();
        var aplicadas = await contexto.Set<SancionAplicada>().AsNoTracking()
            .Where(s => s.PropuestaId != null && ids.Contains(s.PropuestaId.Value) && s.RevocadaEn == null)
            .ToDictionaryAsync(s => s.PropuestaId!.Value, s => s.SancionId, token);
        var personas = propuestas.SelectMany(p => new[] { p.UsuarioAfectadoId, p.ModeradorProponenteId }).Distinct().ToArray();
        ViewData["PersonasPropuesta"] = await contexto.Users.AsNoTracking().Where(u => personas.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        var versiones = propuestas.Select(p => p.ReglaPoliticaId).Distinct().ToArray();
        ViewData["MedidasPropuesta"] = await (from regla in contexto.Set<ReglaPoliticaSancion>()
            join nivel in contexto.Set<NivelGravedad>() on regla.NivelGravedadId equals nivel.NivelGravedadId
            where versiones.Contains(regla.ReglaPoliticaId)
            select new { regla.ReglaPoliticaId, Medida = new MedidaPropuesta(nivel.NombreNivel, regla.DuracionAutorizada) })
            .ToDictionaryAsync(x => x.ReglaPoliticaId, x => x.Medida, token);
        return View(new PropuestasPagina(propuestas, reglas, aplicadas));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Moderador)]
    public async Task<IActionResult> Presentar(string? correo, int reglaId, int? reporteId,
        string? justificacion, string? antecedentes, int? casoOperacion, byte? casoTipo, CancellationToken token)
    {
        if (!TextoValido(justificacion) || !TextoValido(antecedentes) || string.IsNullOrWhiteSpace(correo))
            return Error("Completa la identificación, la justificación y los antecedentes.");
        var destino = correo.Trim().ToUpperInvariant();
        var afectado = await contexto.Users.Where(u => u.NormalizedEmail == destino).Select(u => u.Id).SingleOrDefaultAsync(token);
        if (afectado is null || afectado == Cuenta)
            return Error("Selecciona otra cuenta válida.");

        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (casoOperacion.HasValue != casoTipo.HasValue || (casoOperacion.HasValue && reporteId.HasValue))
            return Error("Indica un único antecedente válido.");
        if (casoOperacion is int operacionCaso && casoTipo is byte tipoCaso)
        {
            await comercio.CoordinarAsync(token);
            var caso = await contexto.Set<CasoIncumplimiento>().FindAsync([operacionCaso, tipoCaso], token);
            if (caso is null || caso.ResponsableId != Cuenta || caso.CerradoEn is null
                || !await contexto.Set<ParticipacionOperacion>().AnyAsync(p => p.OperacionId == operacionCaso && p.UsuarioId == afectado
                    && (tipoCaso == 1 ? p.FuncionParticipante == 3 : tipoCaso != 2 || p.FuncionParticipante == 2), token)
                || await contexto.Set<PropuestaSancion>().AnyAsync(p => p.CasoOperacionId == operacionCaso && p.CasoTipo == tipoCaso, token))
                return Error("El caso debe estar cerrado por el responsable, corresponder a la cuenta y carecer de una propuesta previa.");
        }
        if (await LeerReglaCoordinadaAsync(reglaId, token) is not { RetiradaEn: null })
            return Error("La versión de política ya no está vigente.");
        if (reporteId is int folio)
        {
            var reporte = await contexto.Set<Reporte>().FromSqlInterpolated(
                $"SELECT * FROM dbo.Reporte WITH (UPDLOCK, HOLDLOCK) WHERE ReporteId = {folio}").SingleOrDefaultAsync(token);
            if (reporte is null || reporte.TipoCasoIncumplimiento != null || reporte.ResponsableUsuarioId != Cuenta || reporte.Estado is not (2 or 3)
                || !await CorrespondeAsync(reporte, afectado, token))
                return Error("El reporte debe estar asignado y vinculado a la cuenta propuesta.");
        }

        var propuesta = new PropuestaSancion { UsuarioAfectadoId = afectado, ModeradorProponenteId = Cuenta,
            ReglaPoliticaId = reglaId, ReporteOrigenId = reporteId, CasoOperacionId = casoOperacion, CasoTipo = casoTipo,
            PresentadaEn = reloj.GetUtcNow().UtcDateTime,
            JustificacionPropuesta = justificacion!.Trim(), ResumenAntecedentes = antecedentes!.Trim() };
        contexto.Add(propuesta);
        await contexto.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 406, ActorUsuarioId = Cuenta,
            PropuestaAfectadaId = propuesta.PropuestaId, JustificacionHistorica = propuesta.JustificacionPropuesta });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Decidir(int id, bool autorizar, string? justificacion, CancellationToken token)
    {
        if (!TextoValido(justificacion))
            return Error("La decisión requiere justificación.");
        var referencia = await contexto.Set<PropuestaSancion>().AsNoTracking().Where(p => p.PropuestaId == id)
            .Select(p => new { p.UsuarioAfectadoId, p.ReglaPoliticaId }).SingleOrDefaultAsync(token);
        if (referencia is null)
            return NotFound();

        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var afectado = await restricciones.BloquearAsync(referencia.UsuarioAfectadoId, token);
        var regla = await LeerReglaCoordinadaAsync(referencia.ReglaPoliticaId, token);
        var propuesta = await contexto.Set<PropuestaSancion>().FromSqlInterpolated(
            $"SELECT * FROM dbo.PropuestaSancion WITH (UPDLOCK, HOLDLOCK) WHERE PropuestaId = {id}").SingleAsync(token);
        if (propuesta.DecisionAdministrativa is not null)
            return Error("La propuesta ya fue decidida.");
        var ahora = reloj.GetUtcNow().UtcDateTime;
        if (autorizar && (regla is not { RetiradaEn: null } || regla.VigenteDesde > ahora))
            return Error("La versión exacta dejó de estar vigente. Registra un rechazo justificado.");
        if (autorizar && regla!.DuracionAutorizada is null && (afectado?.Id == Cuenta
            || await contexto.Set<Reporte>().AnyAsync(r => r.ResponsableUsuarioId == propuesta.UsuarioAfectadoId
                && (r.Estado == 2 || r.Estado == 3), token)
            || await contexto.Set<CasoIncumplimiento>().AnyAsync(c => c.ResponsableId == propuesta.UsuarioAfectadoId
                && c.CerradoEn == null, token)))
            return Error("La baja definitiva no puede aplicarse a esta cuenta mientras deba conservar el acceso.");

        propuesta.DecisionAdministrativa = autorizar ? (byte)1 : (byte)2;
        propuesta.AdministradorDecisorId = Cuenta;
        propuesta.DecididaEn = ahora;
        propuesta.JustificacionDecision = justificacion!.Trim();
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = autorizar ? (short)407 : (short)408,
            ActorUsuarioId = Cuenta, PropuestaAfectadaId = id, JustificacionHistorica = propuesta.JustificacionDecision });
        if (autorizar)
        {
            if (regla!.DuracionAutorizada is null && afectado is not null)
            {
                afectado.SecurityStamp = Guid.NewGuid().ToString();
                afectado.ConcurrencyStamp = Guid.NewGuid().ToString();
            }
            var sancion = new SancionAplicada { PropuestaId = id, AplicadaEn = ahora };
            contexto.Add(sancion);
            await contexto.SaveChangesAsync(token);
            var evento = new EventoAuditoria { AccionCodigo = regla!.DuracionAutorizada is null ? (short)411 : (short)410,
                ActorUsuarioId = Cuenta, SancionAfectadaId = sancion.SancionId,
                JustificacionHistorica = propuesta.JustificacionDecision };
            auditoria.Agregar(evento);
            await contexto.SaveChangesAsync(token);
            await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                DestinatarioUsuarioId = propuesta.UsuarioAfectadoId,
                MensajeConservado = $"Se aplicó la sanción {sancion.SancionId}." }, token);
        }
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = InicializacionRoles.Administrador)]
    public async Task<IActionResult> Revocar(int id, string? justificacion, CancellationToken token)
    {
        if (!TextoValido(justificacion))
            return Error("La revocación requiere justificación.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var sancion = await contexto.Set<SancionAplicada>().FromSqlInterpolated(
            $"SELECT * FROM dbo.SancionAplicada WITH (UPDLOCK, HOLDLOCK) WHERE SancionId = {id}").SingleOrDefaultAsync(token);
        if (sancion?.PropuestaId is not int propuestaId)
            return NotFound();
        var datos = await (from propuesta in contexto.Set<PropuestaSancion>()
            join regla in contexto.Set<ReglaPoliticaSancion>() on propuesta.ReglaPoliticaId equals regla.ReglaPoliticaId
            where propuesta.PropuestaId == propuestaId
            select new { propuesta.UsuarioAfectadoId, regla.DuracionAutorizada }).SingleAsync(token);
        var ahora = reloj.GetUtcNow().UtcDateTime;
        var estado = new MedidaUsuario { Folio = id, AplicadaEn = sancion.AplicadaEn,
            Duracion = datos.DuracionAutorizada, RevocadaEn = sancion.RevocadaEn };
        if (!estado.Vigente(ahora) || sancion.VencimientoProcesadoEn != null)
            return Error("Solo se pueden revocar sanciones efectivas.");
        sancion.RevocadaEn = ahora;
        sancion.AdministradorRevocadorId = Cuenta;
        sancion.MotivoRevocacion = justificacion!.Trim();
        var evento = new EventoAuditoria { AccionCodigo = 412, ActorUsuarioId = Cuenta,
            SancionAfectadaId = id, JustificacionHistorica = sancion.MotivoRevocacion };
        auditoria.Agregar(evento);
        await contexto.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = datos.UsuarioAfectadoId, MensajeConservado = $"Se revocó la sanción {id}." }, token);
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice));
    }

    private async Task<ReglaPoliticaSancion?> LeerReglaCoordinadaAsync(int id, CancellationToken token)
    {
        var nivel = await contexto.Set<ReglaPoliticaSancion>().Where(r => r.ReglaPoliticaId == id)
            .Select(r => (int?)r.NivelGravedadId).SingleOrDefaultAsync(token);
        if (nivel is null)
            return null;
        await contexto.Set<NivelGravedad>().FromSqlInterpolated(
            $"SELECT * FROM dbo.NivelGravedad WITH (UPDLOCK, HOLDLOCK) WHERE NivelGravedadId = {nivel}").SingleAsync(token);
        return await contexto.Set<ReglaPoliticaSancion>().SingleAsync(r => r.ReglaPoliticaId == id, token);
    }

    private async Task<bool> CorrespondeAsync(Reporte reporte, string cuenta, CancellationToken token) =>
        reporte.UsuarioReportadoId == cuenta
        || (reporte.PublicacionReportadaId is int publicacion && await contexto.Set<PublicacionSimulada>()
            .AnyAsync(p => p.PublicacionId == publicacion && p.AutorUsuarioId == cuenta, token))
        || (reporte.OperacionReportadaId is int operacion && await contexto.Set<ParticipacionOperacion>()
            .AnyAsync(p => p.OperacionId == operacion && p.UsuarioId == cuenta, token));

    private static bool TextoValido(string? texto) => texto?.Trim() is { Length: > 0 and <= 2000 };

    private IActionResult Error(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Indice));
    }
}

