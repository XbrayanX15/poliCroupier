using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record MotivoParaReporte(string Tipo, byte Codigo, string Texto)
{
    public string Valor => $"{Tipo}:{Codigo}";
}

public sealed record DestinoParaReporte(string Tipo, string Referencia, string Titulo, string? Detalle,
    string? Etiqueta = null, FichaArticulo? Articulo = null, byte TipoOperacion = 0, IReadOnlyList<byte>? Incumplimientos = null,
    bool PuedeReportarPago = false);

public sealed record ContenidoReputacion(byte Estrellas, string Autor, string Evaluado, bool CalificacionOculta,
    string? Resena, bool ResenaOculta, string? Respuesta);

public sealed record FichaMiReporte(Reporte Reporte, string Motivo, string Tipo, string? Elemento,
    FichaArticulo? Articulo, string Area, DateTime Presentado, DateTime? Actualizado);

[Authorize]
public sealed class ReportesController(RegistroNotificaciones notificaciones, ContextoPoliCroupier contexto, RestriccionesCuenta restricciones, ComercioSimulado comercio,
    UserManager<Usuario> usuarios, RegistroAuditoria auditoria, TimeProvider reloj, RepositorioEvidencia evidencias) : Controller
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
    private string Cuenta => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private const string Responsables = InicializacionRoles.Moderador + "," + InicializacionRoles.Gestor;
    private static readonly IReadOnlyList<MotivoParaReporte> Motivos =
    [
        new("usuario", 1, "Conducta indebida"), new("usuario", 9, "Irregularidad de identidad"),
        new("publicacion", 2, "Contenido inapropiado"), new("publicacion", 3, "Información engañosa"),
        new("publicacion", 10, "Irregularidad de autenticación"), new("publicacion", 11, "Irregularidad de valuación"),
        new("resena", 2, "Contenido inapropiado en la reseña"), new("resena", 3, "Información engañosa en la reseña"),
        new("calificacion", 5, "Calificación indebida"),
        new("operacion", 4, "Inconsistencia en la simulación"), new("operacion", 6, "Incumplimiento de pago"),
        new("operacion", 7, "Incumplimiento de envío"), new("operacion", 8, "Incumplimiento de entrega"),
        new("operacion", 12, "Irregularidad de adjudicación o condiciones"), new("operacion", 13, "Irregularidad deportiva"),
        new("operacion", 14, "Pago registrado no recibido")
    ];
    private static bool DeReputacion(Reporte reporte) => reporte.CalificacionReportadaId != null || reporte.ResenaReportadaId != null;

    [HttpGet]
    public async Task<IActionResult> Indice(bool bandeja, byte? estado, int? antesDe, int? seleccion, CancellationToken token, bool reputacion = false, string? grupo = null)
    {
        var consulta = contexto.Set<Reporte>().AsNoTracking();
        if (bandeja)
        {
            consulta = consulta.Where(r => r.TipoCasoIncumplimiento == null);
            var moderador = User.IsInRole(InicializacionRoles.Moderador);
            var gestor = User.IsInRole(InicializacionRoles.Gestor);
            if (!moderador && !gestor)
                return Forbid();
            if (reputacion && !gestor)
                return Forbid();
            reputacion = reputacion || gestor && !moderador;
            ViewData["EspacioReputacion"] = reputacion;
            consulta = consulta.Where(r => (r.Estado == 1 || r.ResponsableUsuarioId == Cuenta)
                && (r.CalificacionReportadaId != null || r.ResenaReportadaId != null ? gestor : moderador && !reputacion));
        }
        else
        {
            consulta = consulta.Where(r => r.DenuncianteUsuarioId == Cuenta);
        }

        await using var lectura = bandeja ? null : await contexto.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, token);
        ViewData["Totales"] = await consulta.GroupBy(r => r.Estado)
                .Select(g => new { Estado = g.Key, Total = g.Count() })
                .ToDictionaryAsync(g => g.Estado, g => g.Total, token);
        if (bandeja && reputacion && grupo is "activos" or "cerrados")
        {
            ViewData["GrupoReportes"] = grupo;
            consulta = grupo == "activos" ? consulta.Where(r => r.Estado == 2 || r.Estado == 3)
                : consulta.Where(r => r.Estado == 4 || r.Estado == 5);
        }
        if (estado is >= 1 and <= 5)
            consulta = consulta.Where(r => r.Estado == estado);
        if (antesDe is > 0)
            consulta = consulta.Where(r => r.ReporteId < antesDe);
        var reportes = await consulta.OrderByDescending(r => r.ReporteId).Take(26).ToListAsync(token);
        if (reportes.Count == 26)
        {
            reportes.RemoveAt(25);
            ViewData["Siguiente"] = reportes[^1].ReporteId;
        }
        ViewData["Bandeja"] = bandeja;
        ViewData["Estado"] = !bandeja && estado is not (>= 1 and <= 5) ? null : estado;
        if (lectura is not null)
        {
            await lectura.CommitAsync(token);
            ViewData["Fichas"] = await ConsultarMisFichasAsync(reportes, token);
        }
        else
        {
            ViewData["FichasModeracion"] = (await ConsultarMisFichasAsync(reportes, token, true))
                .ToDictionary(f => f.Reporte.ReporteId);
            var ids = reportes.Select(r => r.ReporteId).ToArray();
            ViewData["ConteoEvidencias"] = await contexto.Set<EvidenciaReporte>().AsNoTracking()
                .Where(e => ids.Contains(e.ReporteId)).GroupBy(e => e.ReporteId)
                .Select(g => new { Id = g.Key, Total = g.Count() }).ToDictionaryAsync(e => e.Id, e => e.Total, token);
        }
        ViewData["Seleccion"] = reportes.FirstOrDefault(r => r.ReporteId == seleccion) ?? reportes.FirstOrDefault();
        return View(reportes);
    }

    private async Task<FichaMiReporte[]> ConsultarMisFichasAsync(List<Reporte> reportes, CancellationToken token, bool moderacion = false)
    {
        if (reportes.Count == 0)
            return [];

        var ids = reportes.Select(r => r.ReporteId).ToArray();
        var usuarios = reportes.Select(r => r.UsuarioReportadoId).OfType<string>().Distinct().ToArray();
        var publicaciones = reportes.Where(r => r.PublicacionReportadaId.HasValue)
            .Select(r => r.PublicacionReportadaId!.Value).Distinct().ToArray();
        var operaciones = reportes.Where(r => r.OperacionReportadaId.HasValue)
            .Select(r => r.OperacionReportadaId!.Value).Distinct().ToArray();

        var nombres = await contexto.Users.AsNoTracking().Where(u => usuarios.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        var titulos = await contexto.Set<PublicacionSimulada>().AsNoTracking()
            .Where(p => publicaciones.Contains(p.PublicacionId) && (moderacion || (p.EstadoVisibilidad == 1
                && !contexto.Set<ArticuloSimulado>().Any(a => a.PublicacionId == p.PublicacionId && a.RevisionRequerida))))
            .ToDictionaryAsync(p => p.PublicacionId, p => p.Titulo, token);
        var articulos = await MercadoController.ConsultarArticulos(contexto)
            .Where(f => publicaciones.Contains(f.Articulo.PublicacionId))
            .ToDictionaryAsync(f => f.Articulo.PublicacionId, token);
        var folios = await contexto.Set<OperacionSimulada>().AsNoTracking()
            .Where(o => operaciones.Contains(o.OperacionId) && (moderacion || contexto.Set<ParticipacionOperacion>()
                .Any(p => p.OperacionId == o.OperacionId && p.UsuarioId == Cuenta)))
            .ToDictionaryAsync(o => o.OperacionId, o => o.IdentificadorOperacion, token);
        var cambios = await contexto.Set<IntercambioInformacionReporte>().AsNoTracking()
            .Where(i => ids.Contains(i.ReporteId) && (moderacion || i.UsuarioReportadoDestinatarioId == null)).GroupBy(i => i.ReporteId)
            .Select(g => new { Id = g.Key, Fecha = g.Max(i => i.RespondidoEn ?? i.SolicitadoEn) })
            .ToDictionaryAsync(i => i.Id, i => i.Fecha, token);

        return reportes.Select(r =>
        {
            var tipo = r.UsuarioReportadoId != null ? "usuario" : r.PublicacionReportadaId != null ? "publicacion"
                : r.OperacionReportadaId != null ? "operacion" : r.CalificacionReportadaId != null ? "calificacion" : "resena";
            var elemento = tipo switch
            {
                "usuario" => nombres.GetValueOrDefault(r.UsuarioReportadoId!),
                "publicacion" => titulos.GetValueOrDefault(r.PublicacionReportadaId!.Value),
                "operacion" => folios.GetValueOrDefault(r.OperacionReportadaId!.Value),
                _ => null
            };
            DateTime? intercambio = cambios.TryGetValue(r.ReporteId, out var fecha) ? fecha : null;
            var actualizado = new[] { r.TomadoEn, r.CerradoEn, intercambio }.Max();
            return new FichaMiReporte(r, Motivos.FirstOrDefault(m => m.Tipo == tipo && m.Codigo == r.MotivoCodigo)?.Texto
                ?? "Reporte presentado", tipo, elemento,
                r.PublicacionReportadaId is int publicacion ? articulos.GetValueOrDefault(publicacion) : null,
                DeReputacion(r) ? "Gestión de Reputación" : "Moderación",
                TimeZoneInfo.ConvertTimeFromUtc(r.RegistradoEn, Zona),
                actualizado is DateTime ultima ? TimeZoneInfo.ConvertTimeFromUtc(ultima, Zona) : null);
        }).ToArray();
    }

    [HttpGet]
    public async Task<IActionResult> Nuevo(string? destino, string? referencia, CancellationToken token)
    {
        if (await PrepararNuevoAsync(destino, referencia, token) is null && (!string.IsNullOrEmpty(destino) || !string.IsNullOrEmpty(referencia)))
            ModelState.AddModelError("objeto", "El elemento ya no está disponible para reportarlo. Selecciona otro.");
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Nuevo(string? destino, string? objeto, string? descripcion, List<IFormFile>? archivos, CancellationToken token)
    {
        ViewData["Descripcion"] = descripcion;
        descripcion = descripcion?.Trim();
        objeto = objeto?.Trim();
        var seleccion = await PrepararNuevoAsync(destino, objeto, token);
        var opcion = Motivos.FirstOrDefault(m => m.Valor == destino);
        if (seleccion is null)
            ModelState.AddModelError("objeto", "Selecciona un elemento disponible para reportarlo.");
        if (opcion is null || seleccion is not null && !EsCompatible(opcion, seleccion))
            ModelState.AddModelError("destino", "Selecciona un motivo compatible con el elemento reportado.");
        if (descripcion is not { Length: > 0 and <= 2000 })
            ModelState.AddModelError("descripcion", "Escribe una descripción de entre 1 y 2000 caracteres.");
        if (!ModelState.IsValid || seleccion is null || opcion is null || descripcion is null)
            return View();
        var motivo = opcion.Codigo;

        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (motivo is >= 6 and <= 8 or 14)
            await comercio.CoordinarAsync(token);
        if (await restricciones.BloquearAsync(Cuenta, token) is not { EstadoCuenta: 1 }
            || !await restricciones.PuedeParticiparAsync(Cuenta, token))
            return ErrorNuevo("Tu cuenta no puede presentar reportes en este momento.");

        var ahora = reloj.GetUtcNow();
        var dia = TimeZoneInfo.ConvertTime(ahora, Zona).Date;
        var inicio = TimeZoneInfo.ConvertTimeToUtc(dia, Zona);
        var fin = TimeZoneInfo.ConvertTimeToUtc(dia.AddDays(1), Zona);
        if (await contexto.Set<Reporte>().CountAsync(r => r.DenuncianteUsuarioId == Cuenta
            && r.RegistradoEn >= inicio && r.RegistradoEn < fin, token) >= 5)
            return ErrorNuevo("Ya alcanzaste el límite diario de cinco reportes.");

        var reporte = new Reporte { Estado = 1, DenuncianteUsuarioId = Cuenta, MotivoCodigo = motivo,
            Descripcion = descripcion, RegistradoEn = ahora.UtcDateTime };
        if (!await AsignarObjetoAsync(reporte, opcion.Tipo, seleccion.Referencia, token))
        {
            ViewData["Elemento"] = null;
            return ErrorNuevo("El elemento no está disponible para reportarlo.", "objeto");
        }
        if (motivo is >= 6 and <= 8 && reporte.OperacionReportadaId is int operacion)
        {
            var clase = (byte)(motivo - 5);
            var caso = await contexto.Set<CasoIncumplimiento>().FindAsync([operacion, clase], token);
            if (caso is null)
            {
                var ciclo = await contexto.Set<CumplimientoOperacionSimulada>().FindAsync([operacion], token);
                if (ciclo is null || CicloComercial.TipoVencido(ciclo, comercio.Ahora) != clase)
                    return ErrorNuevo("El incumplimiento aún no corresponde al estado de la operación.", "destino");
                contexto.Add(new CasoIncumplimiento { OperacionId = operacion, Tipo = clase, DetectadoEn = comercio.Ahora });
            }
            reporte.TipoCasoIncumplimiento = clase;
        }

        try
        {
            using var lote = await evidencias.GuardarAsync(archivos, token);
            contexto.Add(reporte);
            await contexto.SaveChangesAsync(token);
            AsociarEvidencias(reporte.ReporteId, null, lote);
            var evento = new EventoAuditoria { AccionCodigo = 301, ActorUsuarioId = Cuenta,
                ReporteAfectadoId = reporte.ReporteId };
            auditoria.Agregar(evento);
            await contexto.SaveChangesAsync(token);
            await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                DestinatarioUsuarioId = Cuenta, MensajeConservado = "Tu reporte fue registrado correctamente." }, token);
            if (motivo == 14)
            {
                var moderadores = await (from u in contexto.Users.AsNoTracking()
                    join ur in contexto.UserRoles on u.Id equals ur.UserId
                    join r in contexto.Roles on ur.RoleId equals r.Id
                    where r.Name == InicializacionRoles.Moderador && u.EstadoCuenta == 1 && u.EstadoVerificacion == 1 && u.Id != Cuenta
                    select u.Id).ToListAsync(token);
                foreach (var moderador in moderadores)
                    await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                        DestinatarioUsuarioId = moderador, MensajeConservado = "Hay una irregularidad de pago simulada en la bandeja de Moderación." }, token);
            }
            await contexto.SaveChangesAsync(token);
            await transaccion.CommitAsync(token);
            lote.Conservar();
            TempData["ConfirmacionOperacion"] = "Reporte registrado y enviado al área responsable.";
            return RedirectToAction(nameof(Indice));
        }
        catch (InvalidDataException ex)
        {
            return ErrorNuevo(ex.Message, "archivos");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return ErrorNuevo("Ya hay un reporte abierto sobre ese objeto y motivo.", "destino");
        }
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Responsables)]
    public async Task<IActionResult> Tomar(int id, CancellationToken token)
    {
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var usuario = await restricciones.BloquearAsync(Cuenta, token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        if (reporte.TipoCasoIncumplimiento != null)
            return Conflict("Toma la investigación en la bandeja de casos de incumplimiento.");
        var rol = DeReputacion(reporte) ? InicializacionRoles.Gestor : InicializacionRoles.Moderador;
        if (usuario is not { EstadoCuenta: 1, EstadoVerificacion: 1 } || !await usuarios.IsInRoleAsync(usuario, rol))
            return Forbid();
        if (reporte.Estado != 1)
        {
            TempData["Error"] = "El reporte ya fue tomado.";
            return RedirectToAction(nameof(Indice), new { bandeja = true });
        }
        reporte.ResponsableUsuarioId = Cuenta;
        reporte.TomadoEn = reloj.GetUtcNow().UtcDateTime;
        reporte.Estado = 2;
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 302, ActorUsuarioId = Cuenta, ReporteAfectadoId = id });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        TempData["ConfirmacionReporte"] = "El reporte quedó bajo tu responsabilidad.";
        return RedirectToAction(nameof(Indice), new { bandeja = true, reputacion = DeReputacion(reporte), seleccion = id });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Responsables)]
    public async Task<IActionResult> Cerrar(int id, string? justificacion, byte medida, string? destinatarioAdvertencia, CancellationToken token)
    {
        justificacion = justificacion?.Trim();
        if (justificacion is not { Length: > 0 and <= 2000 } || medida > 4)
            return BadRequest();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        if (medida == 2)
            await comercio.CoordinarAsync(token);
        var usuario = await restricciones.BloquearAsync(Cuenta, token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        if (!await EsResponsableAsync(usuario, reporte))
            return Forbid();
        var sinRespuesta = reporte.Estado == 2 && !DeReputacion(reporte)
            ? await contexto.Set<IntercambioInformacionReporte>().SingleOrDefaultAsync(i => i.ReporteId == id
                && i.UsuarioReportadoDestinatarioId != null && i.RespondidoEn == null && i.CerradoSinRespuestaEn == null, token)
            : null;
        if (reporte.Estado != 2)
            return Conflict("El reporte no se encuentra en revisión.");

        var ahora = reloj.GetUtcNow().UtcDateTime;
        var destinatariosEfecto = new List<string>();
        EventoAuditoria? efecto = null;
        if (medida == 1)
        {
            var candidatos = await DestinatariosAdvertenciaAsync(reporte, token);
            var advertido = destinatarioAdvertencia is null && candidatos.Count == 1 ? candidatos.Keys.Single()
                : destinatarioAdvertencia is not null && candidatos.ContainsKey(destinatarioAdvertencia) ? destinatarioAdvertencia : null;
            if (advertido is null)
                return BadRequest("Identifica una cuenta destinataria válida para la advertencia.");
            var sancion = new SancionAplicada { AplicadaEn = ahora, UsuarioAdvertidoId = advertido,
                ReporteAdvertenciaId = id };
            contexto.Add(sancion);
            await contexto.SaveChangesAsync(token);
            efecto = new EventoAuditoria { AccionCodigo = 409, SancionAfectadaId = sancion.SancionId };
            destinatariosEfecto.Add(advertido);
        }
        else if (medida == 2 && reporte.PublicacionReportadaId is int publicacionId)
        {
            var publicacion = await contexto.Set<PublicacionSimulada>().FromSqlInterpolated(
                $"SELECT * FROM dbo.PublicacionSimulada WITH (UPDLOCK, HOLDLOCK) WHERE PublicacionId = {publicacionId}").SingleAsync(token);
            if (publicacion!.EstadoVisibilidad == 1)
            {
                publicacion.EstadoVisibilidad = 2;
                await comercio.CancelarSubastaOcultaAsync(publicacionId, Cuenta, token);
                efecto = new EventoAuditoria { AccionCodigo = 203, PublicacionAfectadaId = publicacionId, ReporteOrigenId = id };
            }
        }
        else if (medida == 3 && reporte.ResenaReportadaId is int resenaId)
        {
            var resena = await contexto.Set<Resena>().FromSqlInterpolated(
                $"SELECT * FROM dbo.Resena WITH (UPDLOCK, HOLDLOCK) WHERE ResenaId = {resenaId}").SingleAsync(token);
            if (resena.OcultadaIndependientementeEn is null)
            {
                resena.OcultadaIndependientementeEn = ahora;
                efecto = new EventoAuditoria { AccionCodigo = 507, ResenaAfectadaId = resenaId, ReporteOrigenId = id };
                destinatariosEfecto.Add(await contexto.Set<Calificacion>().Where(c => c.CalificacionId == resena.CalificacionId)
                    .Select(c => c.EvaluadorUsuarioId).SingleAsync(token));
            }
        }
        else if (medida == 4 && reporte.CalificacionReportadaId is int calificacionId)
        {
            var calificacion = await contexto.Set<Calificacion>().FromSqlInterpolated(
                $"SELECT * FROM dbo.Calificacion WITH (UPDLOCK, HOLDLOCK) WHERE CalificacionId = {calificacionId}").SingleAsync(token);
            if (calificacion.OcultadaEn is null)
            {
                calificacion.OcultadaEn = ahora;
                efecto = new EventoAuditoria { AccionCodigo = 506, CalificacionAfectadaId = calificacionId, ReporteOrigenId = id };
                destinatariosEfecto.Add(calificacion.EvaluadorUsuarioId);
                destinatariosEfecto.Add(calificacion.EvaluadoUsuarioId);
            }
        }
        else if (medida != 0)
        {
            return BadRequest("La medida no es aplicable al objeto del reporte.");
        }

        reporte.Estado = medida == 0 ? (byte)5 : (byte)4;
        reporte.CerradoEn = ahora;
        reporte.JustificacionCierre = justificacion;
        reporte.MedidaAplicada = medida == 0 ? null : medida;
        if (sinRespuesta is not null)
        {
            sinRespuesta.CerradoSinRespuestaEn = ahora;
            var cierreSolicitud = new EventoAuditoria { AccionCodigo = 309, ActorUsuarioId = Cuenta,
                ReporteAfectadoId = id, NumeroIntercambioContexto = sinRespuesta.NumeroIntercambio };
            auditoria.Agregar(cierreSolicitud);
            await contexto.SaveChangesAsync(token);
            await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = cierreSolicitud.EventoAuditoriaId,
                DestinatarioUsuarioId = sinRespuesta.UsuarioReportadoDestinatarioId!,
                MensajeConservado = "La solicitud de Moderación se cerró sin respuesta." }, token);
        }
        var evento = new EventoAuditoria { AccionCodigo = medida == 0 ? (short)308 : (short)307,
            ActorUsuarioId = Cuenta, ReporteAfectadoId = id, JustificacionHistorica = justificacion };
        auditoria.Agregar(evento);
        if (efecto is not null)
        {
            efecto.ActorUsuarioId = Cuenta;
            efecto.JustificacionHistorica = justificacion;
            auditoria.Agregar(efecto);
        }
        await contexto.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = reporte.DenuncianteUsuarioId,
            MensajeConservado = medida == 0 ? $"Se rechazó el reporte {id}." : $"Se resolvió el reporte {id} con una medida." }, token);
        if (efecto is not null)
        {
            foreach (var destinatario in destinatariosEfecto.Distinct().Where(d => d != reporte.DenuncianteUsuarioId))
                await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = efecto.EventoAuditoriaId,
                    DestinatarioUsuarioId = destinatario, MensajeConservado = "Se aplicó una medida de moderación que afecta a tu cuenta o contenido." }, token);
        }
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Indice), new { bandeja = true, reputacion = DeReputacion(reporte) });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Responsables)]
    public async Task<IActionResult> Observar(int id, string? texto, CancellationToken token)
    {
        texto = texto?.Trim();
        if (texto is not { Length: > 0 and <= 2000 })
            return BadRequest();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var usuario = await restricciones.BloquearAsync(Cuenta, token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        if (!await EsResponsableAsync(usuario, reporte))
            return Forbid();
        if (reporte.Estado is not (2 or 3))
            return Conflict();
        var observacion = new ObservacionReporte { ReporteId = id, Texto = texto,
            RegistradaEn = reloj.GetUtcNow().UtcDateTime };
        contexto.Add(observacion);
        await contexto.SaveChangesAsync(token);
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 305, ActorUsuarioId = Cuenta,
            ObservacionAfectadaId = observacion.ObservacionId });
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id, CancellationToken token)
    {
        var reporte = await contexto.Set<Reporte>().AsNoTracking().SingleOrDefaultAsync(r => r.ReporteId == id, token);
        if (reporte is null)
            return NotFound();
        var responsable = reporte.ResponsableUsuarioId == Cuenta
            && User.IsInRole(DeReputacion(reporte) ? InicializacionRoles.Gestor : InicializacionRoles.Moderador);
        var caso = await ConsultarCasoAsync(reporte, token);
        if (!responsable && reporte.DenuncianteUsuarioId != Cuenta
            && !(User.IsInRole(InicializacionRoles.Moderador) && caso?.ResponsableId == Cuenta))
            return Forbid();
        ViewData["CasoRelacionado"] = caso?.CerradoEn is not null ? "Investigación concluida." : caso is null ? null : "Investigación de incumplimiento abierta.";
        ViewData["Responsable"] = responsable;
        if (responsable && DeReputacion(reporte))
        {
            ViewData["EspacioReputacion"] = true;
            ViewData["ContenidoReputacion"] = await (from c in contexto.Set<Calificacion>().AsNoTracking()
                join autor in contexto.Users on c.EvaluadorUsuarioId equals autor.Id
                join evaluado in contexto.Users on c.EvaluadoUsuarioId equals evaluado.Id
                where c.CalificacionId == reporte.CalificacionReportadaId
                    || contexto.Set<Resena>().Any(r => r.ResenaId == reporte.ResenaReportadaId && r.CalificacionId == c.CalificacionId)
                let resena = contexto.Set<Resena>().FirstOrDefault(r => r.CalificacionId == c.CalificacionId)
                select new ContenidoReputacion(c.Estrellas, autor.NombreVisible, evaluado.NombreVisible,
                    c.OcultadaEn != null, resena == null ? null : resena.TextoResena,
                    resena != null && (c.OcultadaEn != null || resena.OcultadaIndependientementeEn != null),
                    resena == null ? null : contexto.Set<RespuestaResena>().Where(a => a.ResenaId == resena.ResenaId)
                        .Select(a => a.TextoRespuesta).FirstOrDefault())).SingleOrDefaultAsync(token);
        }
        ViewData["FichaDetalle"] = (await ConsultarMisFichasAsync([reporte], token, responsable && User.IsInRole(InicializacionRoles.Moderador))).Single();
        if (responsable)
        {
            if (!DeReputacion(reporte) && reporte.Estado == 2)
                ViewData["DestinatariosSolicitud"] = await DestinatariosSolicitudAsync(reporte, token);
            ViewData["NombreDenunciante"] = await contexto.Users.AsNoTracking().Where(u => u.Id == reporte.DenuncianteUsuarioId)
                .Select(u => u.NombreVisible).SingleOrDefaultAsync(token);
            ViewData["DestinatariosAdvertencia"] = reporte.Estado == 2
                ? await DestinatariosAdvertenciaAsync(reporte, token) : new Dictionary<string, string>();
            var rol = DeReputacion(reporte) ? InicializacionRoles.Moderador : InicializacionRoles.Gestor;
            ViewData["RolAviso"] = rol;
            ViewData["DestinatariosAviso"] = await (from u in contexto.Users.AsNoTracking()
                join ur in contexto.UserRoles on u.Id equals ur.UserId
                join r in contexto.Roles on ur.RoleId equals r.Id
                where r.Name == rol && u.EstadoCuenta == 1 && u.Id != Cuenta
                orderby u.NombreVisible
                select new { u.Id, u.NombreVisible }).ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        }
        var intercambios = contexto.Set<IntercambioInformacionReporte>().AsNoTracking()
            .Where(i => i.ReporteId == id && (responsable || i.UsuarioReportadoDestinatarioId == null));
        ViewData["Evidencias"] = await contexto.Set<EvidenciaReporte>().AsNoTracking().Where(e => e.ReporteId == id
            && (e.NumeroIntercambio == null || intercambios.Any(i => i.NumeroIntercambio == e.NumeroIntercambio))).ToListAsync(token);
        ViewData["Denunciante"] = reporte.DenuncianteUsuarioId == Cuenta;
        ViewData["Intercambios"] = await intercambios.OrderByDescending(i => i.NumeroIntercambio).Take(100).ToListAsync(token);
        if (responsable)
        {
            var destinatarios = ((List<IntercambioInformacionReporte>)ViewData["Intercambios"]!).Select(i => i.UsuarioReportadoDestinatarioId)
                .OfType<string>().Distinct().ToArray();
            ViewData["DestinatariosHistoricos"] = await contexto.Users.AsNoTracking().Where(u => destinatarios.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
        }
        ViewData["Observaciones"] = responsable
            ? await contexto.Set<ObservacionReporte>().AsNoTracking().Where(o => o.ReporteId == id)
                .OrderByDescending(o => o.ObservacionId).Take(100).ToListAsync(token)
            : [];
        return View(reporte);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Responsables)]
    public async Task<IActionResult> Solicitar(int id, string? datos, string? justificacion, CancellationToken token, string? destinatarioReportado = null)
    {
        datos = datos?.Trim();
        justificacion = justificacion?.Trim();
        if (datos is not { Length: > 0 and <= 2000 } || justificacion is not { Length: > 0 and <= 2000 })
            return BadRequest();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var usuario = await restricciones.BloquearAsync(Cuenta, token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        if (!await EsResponsableAsync(usuario, reporte))
            return Forbid();
        if (destinatarioReportado is not null && (DeReputacion(reporte) ||
            !(await DestinatariosSolicitudAsync(reporte, token)).ContainsKey(destinatarioReportado)))
            return Forbid();
        if (reporte.Estado != 2)
            return Conflict();
        if (await contexto.Set<IntercambioInformacionReporte>().AnyAsync(i => i.ReporteId == id
            && i.RespondidoEn == null && i.CerradoSinRespuestaEn == null, token))
            return Conflict("Ya hay una solicitud pendiente para este reporte.");
        var numero = (await contexto.Set<IntercambioInformacionReporte>().Where(i => i.ReporteId == id)
            .MaxAsync(i => (int?)i.NumeroIntercambio, token) ?? 0) + 1;
        var intercambio = new IntercambioInformacionReporte { ReporteId = id, NumeroIntercambio = numero,
            DatosSolicitados = datos, JustificacionSolicitud = justificacion, SolicitadoEn = reloj.GetUtcNow().UtcDateTime,
            UsuarioReportadoDestinatarioId = destinatarioReportado };
        contexto.Add(intercambio);
        if (destinatarioReportado is null) reporte.Estado = 3;
        await contexto.SaveChangesAsync(token);
        var evento = new EventoAuditoria { AccionCodigo = 303, ActorUsuarioId = Cuenta, ReporteAfectadoId = id,
            NumeroIntercambioContexto = numero, JustificacionHistorica = justificacion };
        auditoria.Agregar(evento);
        await contexto.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = destinatarioReportado ?? reporte.DenuncianteUsuarioId,
            MensajeConservado = destinatarioReportado is null ? $"Se solicitó información para el reporte {id}."
                : "El área de Moderación solicita información relacionada con una situación en revisión." }, token);
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        TempData["ConfirmacionReporte"] = "La solicitud de información se envió al destinatario.";
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Responder(int id, int numero, string? respuesta, List<IFormFile>? archivos, CancellationToken token)
    {
        respuesta = respuesta?.Trim();
        if (respuesta?.Length > 2000 || (string.IsNullOrEmpty(respuesta) && archivos is not { Count: > 0 }))
            return BadRequest();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        var intercambio = await contexto.Set<IntercambioInformacionReporte>().FindAsync([id, numero], token);
        if (intercambio is null || (intercambio.UsuarioReportadoDestinatarioId ?? reporte.DenuncianteUsuarioId) != Cuenta)
            return Forbid();
        if (reporte.Estado != (intercambio.UsuarioReportadoDestinatarioId is null ? 3 : 2) || intercambio.RespondidoEn is not null || intercambio.CerradoSinRespuestaEn is not null)
            return Conflict();
        var alReportado = intercambio.UsuarioReportadoDestinatarioId is not null;
        RepositorioEvidencia.LoteEvidencia lote;
        try { lote = await evidencias.GuardarAsync(archivos, token); }
        catch (InvalidDataException ex) { TempData["Error"] = ex.Message; return alReportado
            ? RedirectToAction(nameof(SolicitudesModeracion), new { id, numero }) : RedirectToAction(nameof(Detalle), new { id }); }
        using var limpieza = lote;
        AsociarEvidencias(id, numero, lote);
        intercambio.TextoRespuesta = string.IsNullOrEmpty(respuesta) ? null : respuesta;
        intercambio.RespondidoEn = reloj.GetUtcNow().UtcDateTime;
        reporte.Estado = 2;
        var evento = new EventoAuditoria { AccionCodigo = 304, ActorUsuarioId = Cuenta, ReporteAfectadoId = id,
            NumeroIntercambioContexto = numero };
        auditoria.Agregar(evento);
        await contexto.SaveChangesAsync(token);
        if (alReportado && reporte.ResponsableUsuarioId is string moderador)
        {
            await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
                DestinatarioUsuarioId = moderador, MensajeConservado = "Se recibió una respuesta a una solicitud de Moderación." }, token);
            await contexto.SaveChangesAsync(token);
        }
        await transaccion.CommitAsync(token);
        lote.Conservar();
        TempData["ConfirmacionReporte"] = "Tu respuesta quedó registrada.";
        return alReportado ? RedirectToAction(nameof(SolicitudesModeracion), new { id, numero })
            : RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Evidencia(int id, CancellationToken token, bool vista = false)
    {
        var archivo = await contexto.Set<EvidenciaReporte>().AsNoTracking().SingleOrDefaultAsync(e => e.EvidenciaId == id, token);
        if (archivo is null)
            return NotFound();
        var reporte = await contexto.Set<Reporte>().AsNoTracking().SingleAsync(r => r.ReporteId == archivo.ReporteId, token);
        var caso = await ConsultarCasoAsync(reporte, token);
        var destinatario = archivo.NumeroIntercambio is int numero
            ? await contexto.Set<IntercambioInformacionReporte>().Where(i => i.ReporteId == reporte.ReporteId && i.NumeroIntercambio == numero)
                .Select(i => i.UsuarioReportadoDestinatarioId).SingleOrDefaultAsync(token) : null;
        if ((destinatario ?? reporte.DenuncianteUsuarioId) != Cuenta && !(reporte.ResponsableUsuarioId == Cuenta
            && User.IsInRole(DeReputacion(reporte) ? InicializacionRoles.Gestor : InicializacionRoles.Moderador))
            && !(destinatario is null && User.IsInRole(InicializacionRoles.Moderador) && caso?.ResponsableId == Cuenta))
            return Forbid();
        var extension = archivo.FormatoValidado switch { 1 => "jpg", 2 => "png", _ => "pdf" };
        Response.Headers.XContentTypeOptions = "nosniff";
        try
        {
            var flujo = evidencias.Abrir(archivo.UbicacionProtegida);
            if (vista && archivo.FormatoValidado is 1 or 2)
                return File(flujo, archivo.FormatoValidado == 1 ? "image/jpeg" : "image/png");
            return File(flujo, "application/octet-stream", $"evidencia-{id}.{extension}");
        }
        catch (FileNotFoundException) { return NotFound(); }
    }

    private void AsociarEvidencias(int reporteId, int? numero, RepositorioEvidencia.LoteEvidencia lote)
    {
        byte posicion = 0;
        foreach (var archivo in lote.Archivos)
            contexto.Add(new EvidenciaReporte { ReporteId = reporteId, NumeroIntercambio = numero,
                PosicionEvidencia = ++posicion, UbicacionProtegida = archivo.Clave,
                FormatoValidado = archivo.Formato, TamanoArchivo = archivo.Tamano });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Responsables)]
    public async Task<IActionResult> Avisar(int id, string? destinatario, string? texto, CancellationToken token)
    {
        texto = texto?.Trim();
        if (texto is not { Length: > 0 and <= 2000 } || string.IsNullOrWhiteSpace(destinatario))
            return BadRequest();
        var destino = await contexto.Users.SingleOrDefaultAsync(u => u.Id == destinatario, token);
        if (destino is null || destino.Id == Cuenta)
            return BadRequest("Selecciona otra cuenta responsable.");
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var usuario = await restricciones.BloquearAsync(Cuenta, token);
        var reporte = await BloquearReporteAsync(id, token);
        if (reporte is null)
            return NotFound();
        if (!await EsResponsableAsync(usuario, reporte))
            return Forbid();
        var rolDestino = DeReputacion(reporte) ? InicializacionRoles.Moderador : InicializacionRoles.Gestor;
        if (destino.EstadoCuenta != 1 || !await usuarios.IsInRoleAsync(destino, rolDestino))
            return BadRequest("El destinatario debe tener el rol correspondiente.");
        var aviso = new AvisoEntreResponsables { ReporteId = id, RemitenteUsuarioId = Cuenta,
            DestinatarioUsuarioId = destino.Id, TextoAviso = texto, EnviadoEn = reloj.GetUtcNow().UtcDateTime };
        contexto.Add(aviso);
        await contexto.SaveChangesAsync(token);
        var evento = new EventoAuditoria { AccionCodigo = 306, ActorUsuarioId = Cuenta, AvisoAfectadoId = aviso.AvisoId };
        auditoria.Agregar(evento);
        await contexto.SaveChangesAsync(token);
        await notificaciones.AgregarAsync(new NotificacionInterna { EventoAuditoriaId = evento.EventoAuditoriaId,
            DestinatarioUsuarioId = destino.Id }, token);
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private Task<Dictionary<string, string>> DestinatariosAdvertenciaAsync(Reporte reporte, CancellationToken token)
    {
        var cuentas = contexto.Users.AsNoTracking();
        return cuentas.Where(u => u.Id == reporte.UsuarioReportadoId
            || (reporte.PublicacionReportadaId != null && contexto.Set<PublicacionSimulada>()
                .Any(p => p.PublicacionId == reporte.PublicacionReportadaId && p.AutorUsuarioId == u.Id))
            || (reporte.OperacionReportadaId != null && contexto.Set<ParticipacionOperacion>()
                .Any(p => p.OperacionId == reporte.OperacionReportadaId && p.UsuarioId == u.Id)))
            .OrderBy(u => u.NombreVisible).ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
    }

    private async Task<Dictionary<string, string>> DestinatariosSolicitudAsync(Reporte reporte, CancellationToken token)
    {
        var relacionados = await DestinatariosAdvertenciaAsync(reporte, token);
        var ids = relacionados.Keys.Where(id => id != reporte.DenuncianteUsuarioId && id != Cuenta).ToArray();
        return await contexto.Users.AsNoTracking().Where(u => ids.Contains(u.Id) && u.EstadoCuenta == 1)
            .OrderBy(u => u.NombreVisible).ToDictionaryAsync(u => u.Id, u => u.NombreVisible, token);
    }

    [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SolicitudesModeracion(int? id, int? numero, CancellationToken token)
    {
        var solicitudes = await contexto.Set<IntercambioInformacionReporte>().AsNoTracking()
            .Where(i => i.UsuarioReportadoDestinatarioId == Cuenta && (!id.HasValue || i.ReporteId == id)
                && (!numero.HasValue || i.NumeroIntercambio == numero))
            .OrderByDescending(i => i.SolicitadoEn).Take(75).ToListAsync(token);
        if (id.HasValue && solicitudes.Count == 0)
            return NotFound();
        var ids = solicitudes.Select(i => i.ReporteId).Distinct().ToArray();
        ViewData["ElementosSolicitud"] = await contexto.Set<Reporte>().AsNoTracking().Where(r => ids.Contains(r.ReporteId))
            .ToDictionaryAsync(r => r.ReporteId, r => r.OperacionReportadaId != null ? "Operación simulada"
                : r.PublicacionReportadaId != null ? "Publicación de tu cuenta" : "Tu cuenta", token);
        ViewData["EvidenciasPropias"] = await (from e in contexto.Set<EvidenciaReporte>().AsNoTracking()
            join i in contexto.Set<IntercambioInformacionReporte>() on new { e.ReporteId, e.NumeroIntercambio }
                equals new { i.ReporteId, NumeroIntercambio = (int?)i.NumeroIntercambio }
            where ids.Contains(i.ReporteId) && i.UsuarioReportadoDestinatarioId == Cuenta select e).ToListAsync(token);
        return View(solicitudes);
    }

    private async Task<bool> EsResponsableAsync(Usuario? usuario, Reporte reporte) =>
        usuario is { EstadoCuenta: 1, EstadoVerificacion: 1 } && reporte.ResponsableUsuarioId == Cuenta
        && await usuarios.IsInRoleAsync(usuario, DeReputacion(reporte) ? InicializacionRoles.Gestor : InicializacionRoles.Moderador);

    private Task<Reporte?> BloquearReporteAsync(int id, CancellationToken token) =>
        contexto.Set<Reporte>().FromSqlInterpolated(
            $"SELECT * FROM dbo.Reporte WITH (UPDLOCK, HOLDLOCK) WHERE ReporteId = {id}").SingleOrDefaultAsync(token);

    private async Task<bool> AsignarObjetoAsync(Reporte reporte, string tipo, string objeto, CancellationToken token)
    {
        if (reporte.MotivoCodigo is 1 or 9 && tipo == "usuario")
        {
            reporte.UsuarioReportadoId = await contexto.Users.Where(u => u.Id == objeto && u.Id != Cuenta)
                .Select(u => u.Id).SingleOrDefaultAsync(token);
            return reporte.UsuarioReportadoId != null;
        }
        if (!int.TryParse(objeto, out var id) || id <= 0)
            return false;

        switch (reporte.MotivoCodigo)
        {
            case 2 or 3 or 10 or 11 when tipo == "publicacion" && await contexto.Set<PublicacionSimulada>().AnyAsync(p => p.PublicacionId == id
                && p.EstadoVisibilidad == 1 && !contexto.Set<ArticuloSimulado>().Any(a => a.PublicacionId == id && a.RevisionRequerida), token):
                reporte.PublicacionReportadaId = id;
                return true;
            case 2 or 3 when tipo == "resena" && await (from r in contexto.Set<Resena>() join c in contexto.Set<Calificacion>()
                on r.CalificacionId equals c.CalificacionId where r.ResenaId == id
                && r.OcultadaIndependientementeEn == null && c.OcultadaEn == null select r.ResenaId).AnyAsync(token):
                reporte.ResenaReportadaId = id;
                return true;
            case 4 or 6 or 7 or 8 or 12 or 13 or 14 when tipo == "operacion" && await contexto.Set<ParticipacionOperacion>().AnyAsync(o => o.OperacionId == id
                && o.UsuarioId == Cuenta, token):
                if (reporte.MotivoCodigo is 12 or 13 && !await contexto.Set<OperacionSimulada>().AnyAsync(
                    o => o.OperacionId == id && o.TipoOperacion == (reporte.MotivoCodigo == 12 ? 2 : 3), token))
                    return false;
                if (reporte.MotivoCodigo == 14 && !await PuedeReportarPagoAsync(id, token))
                    return false;
                reporte.OperacionReportadaId = id;
                return true;
            case 5 when tipo == "calificacion" && await contexto.Set<Calificacion>().AnyAsync(c => c.CalificacionId == id && c.OcultadaEn == null, token):
                reporte.CalificacionReportadaId = id;
                return true;
            default:
                return false;
        }
    }

    private async Task<DestinoParaReporte?> PrepararNuevoAsync(string? destino, string? referencia, CancellationToken token)
    {
        var tipo = destino?.Split(':', 2)[0];
        var elemento = referencia is { Length: > 0 and <= 256 }
            ? await ConsultarDestinoAsync(tipo, referencia, token) : null;
        ViewData["Elemento"] = elemento;
        ViewData["Destino"] = destino;
        ViewData["Motivos"] = elemento is null ? [] : Motivos.Where(m => EsCompatible(m, elemento)).ToArray();
        return elemento;
    }

    private async Task<DestinoParaReporte?> ConsultarDestinoAsync(string? tipo, string referencia, CancellationToken token)
    {
        if (tipo == "usuario")
        {
            var cuenta = await contexto.Users.AsNoTracking().Where(u => u.Id == referencia && u.Id != Cuenta)
                .Select(u => new { u.Id, u.NombreVisible, u.EstadoVerificacion }).SingleOrDefaultAsync(token);
            return cuenta is null ? null : new(tipo, cuenta.Id, cuenta.NombreVisible, null,
                cuenta.EstadoVerificacion == 1 ? "Identidad verificada" : "Sin verificación visible");
        }

        if (tipo is null || !int.TryParse(referencia, out var id) || id <= 0)
            return null;
        var clave = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        switch (tipo)
        {
            case "publicacion":
                var publicacion = await (from p in contexto.Set<PublicacionSimulada>().AsNoTracking()
                    join u in contexto.Users on p.AutorUsuarioId equals u.Id
                    where p.PublicacionId == id && p.EstadoVisibilidad == 1
                        && !contexto.Set<ArticuloSimulado>().Any(a => a.PublicacionId == id && a.RevisionRequerida)
                    select new { p.Titulo, u.NombreVisible }).SingleOrDefaultAsync(token);
                if (publicacion is null)
                    return null;
                var articulo = await MercadoController.ConsultarArticulos(contexto)
                    .FirstOrDefaultAsync(f => f.Articulo.PublicacionId == id, token);
                return new(tipo, clave, publicacion.Titulo, "Publicado por " + publicacion.NombreVisible,
                    articulo is null ? null : articulo.Subasta is null ? "Venta directa" : "Subasta", articulo);
            case "calificacion":
                var estrellas = await contexto.Set<Calificacion>().AsNoTracking()
                    .Where(c => c.CalificacionId == id && c.OcultadaEn == null)
                    .Select(c => (byte?)c.Estrellas).SingleOrDefaultAsync(token);
                return estrellas is null ? null : new(tipo, clave, "Calificación", null, $"{estrellas} de 5 estrellas");
            case "resena":
                var resena = await (from r in contexto.Set<Resena>().AsNoTracking()
                    join c in contexto.Set<Calificacion>() on r.CalificacionId equals c.CalificacionId
                    where r.ResenaId == id && r.OcultadaIndependientementeEn == null && c.OcultadaEn == null
                    select new { r.TextoResena, c.Estrellas }).SingleOrDefaultAsync(token);
                return resena is null ? null : new(tipo, clave, "Reseña", resena.TextoResena, $"{resena.Estrellas} de 5 estrellas");
            case "operacion":
                var operacion = await (from o in contexto.Set<OperacionSimulada>().AsNoTracking()
                    join p in contexto.Set<ParticipacionOperacion>() on o.OperacionId equals p.OperacionId
                    where o.OperacionId == id && p.UsuarioId == Cuenta
                    select o).SingleOrDefaultAsync(token);
                if (operacion is null)
                    return null;
                var casos = await contexto.Set<CasoIncumplimiento>().AsNoTracking().Where(c => c.OperacionId == id)
                    .Select(c => c.Tipo).ToListAsync(token);
                var ciclo = await contexto.Set<CumplimientoOperacionSimulada>().AsNoTracking()
                    .SingleOrDefaultAsync(c => c.OperacionId == id, token);
                if (ciclo is not null)
                    casos.Add(CicloComercial.TipoVencido(ciclo, comercio.Ahora));
                var puedeReportarPago = await PuedeReportarPagoAsync(id, token);
                var detalle = operacion.DescripcionSimulacion;
                if (puedeReportarPago && ciclo?.PagadaEn is DateTime pago)
                {
                    var comprador = await (from p in contexto.Set<ParticipacionOperacion>()
                        join u in contexto.Users on p.UsuarioId equals u.Id
                        where p.OperacionId == id && (p.FuncionParticipante == 1 || p.FuncionParticipante == 3)
                        select u.NombreVisible).SingleAsync(token);
                    detalle += $" · Comprador: {comprador} · {ciclo.Importe:N2} MXN simulados · Pago registrado {TimeZoneInfo.ConvertTimeFromUtc(pago, Zona):dd/MM/yyyy HH:mm} (Ciudad de México)";
                }
                return new(tipo, clave, operacion.IdentificadorOperacion, detalle,
                    operacion.TipoOperacion switch { 1 => "Compra simulada", 2 => "Subasta simulada", _ => "Apuesta deportiva simulada" },
                    TipoOperacion: operacion.TipoOperacion, Incumplimientos: casos, PuedeReportarPago: puedeReportarPago);
            default:
                return null;
        }
    }

    private static bool EsCompatible(MotivoParaReporte motivo, DestinoParaReporte elemento) =>
        motivo.Tipo == elemento.Tipo && (motivo.Codigo switch
        {
            6 or 7 or 8 => elemento.Incumplimientos?.Contains((byte)(motivo.Codigo - 5)) == true,
            12 => elemento.TipoOperacion == 2,
            13 => elemento.TipoOperacion == 3,
            14 => elemento.PuedeReportarPago,
            _ => true
        });

    private Task<bool> PuedeReportarPagoAsync(int operacion, CancellationToken token) =>
        contexto.Set<CumplimientoOperacionSimulada>().AnyAsync(c => c.OperacionId == operacion
            && c.PagadaEn != null && c.PagoConfirmadoEn == null && c.EnviadaEn == null
            && contexto.Set<OperacionSimulada>().Any(o => o.OperacionId == operacion && o.EstadoOperacion == 1)
            && contexto.Set<ParticipacionOperacion>().Any(p => p.OperacionId == operacion && p.UsuarioId == Cuenta
                && p.FuncionParticipante == 2), token);

    private IActionResult ErrorNuevo(string mensaje, string campo = "")
    {
        ModelState.AddModelError(campo, mensaje);
        return View("Nuevo");
    }

    private Task<CasoIncumplimiento?> ConsultarCasoAsync(Reporte reporte, CancellationToken token) =>
        reporte.OperacionReportadaId is int id && reporte.TipoCasoIncumplimiento is byte tipo
            ? contexto.Set<CasoIncumplimiento>().AsNoTracking().SingleOrDefaultAsync(c => c.OperacionId == id && c.Tipo == tipo, token)
            : Task.FromResult<CasoIncumplimiento?>(null);
}








