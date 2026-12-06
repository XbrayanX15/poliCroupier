using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record ConfirmacionRol(string Id, string Nombre, string Rol, string[] Retirados, CompromisosComerciales Compromisos);

[Authorize(Roles = InicializacionRoles.Administrador)]
public sealed class CuentasController(ContextoPoliCroupier contexto, UserManager<Usuario> usuarios,
    RegistroAuditoria auditoria, ComercioSimulado comercio) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Indice(string? buscar, string? despuesDe, CancellationToken token)
    {
        var consulta = contexto.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(buscar))
            consulta = consulta.Where(u => u.NombreVisible.Contains(buscar) || u.Email!.Contains(buscar));
        if (!string.IsNullOrEmpty(despuesDe))
            consulta = consulta.Where(u => string.Compare(u.Id, despuesDe) > 0);
        var cuentas = await consulta.OrderBy(u => u.Id).Take(26).ToListAsync(token);
        if (cuentas.Count == 26)
        {
            cuentas.RemoveAt(25);
            ViewData["Siguiente"] = cuentas[^1].Id;
        }
        ViewData["Buscar"] = buscar;
        var ids = cuentas.Select(c => c.Id).ToArray();
        ViewData["RolesPorCuenta"] = (await (from asignacion in contexto.UserRoles
            join rol in contexto.Roles on asignacion.RoleId equals rol.Id
            where ids.Contains(asignacion.UserId)
            orderby rol.Name
            select new { asignacion.UserId, rol.Name }).ToListAsync(token))
            .ToLookup(r => r.UserId, r => r.Name!);
        return View(cuentas);
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(string id, CancellationToken token)
    {
        var cuenta = await contexto.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id, token);
        if (cuenta is null)
            return NotFound();
        TempData.Remove("ConfirmacionRolPersonal");
        ViewData["RolesAsignados"] = await usuarios.GetRolesAsync(cuenta);
        ViewData["Roles"] = InicializacionRoles.Catalogo;
        return View(cuenta);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cambiar(string id, string accion, byte? estado, string? rol, CancellationToken token, string? confirmarRoles = null)
    {
        await using var transaccion = await contexto.Database.BeginTransactionAsync(token);
        var promocion = accion == "asignar" && rol is not null && CompatibilidadRoles.EsPersonal(rol);
        if (promocion)
            await comercio.CoordinarAsync(token);
        var cuenta = await contexto.Users.FromSqlInterpolated(
            $"SELECT * FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK) WHERE UsuarioId = {id}")
            .SingleOrDefaultAsync(token);
        if (cuenta is null)
            return NotFound();

        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var evento = new EventoAuditoria { ActorUsuarioId = actor, UsuarioAfectadoId = id };
        short campo;
        string anterior;
        string nuevo;
        IdentityResult resultado;
        string[] retirar = [];

        if (accion == "cuenta" && estado is 0 or 1)
        {
            if (estado == 0 && (id == actor || await TienePendientesAsync(id, null, token)))
                return Error(id, id == actor ? "No puedes deshabilitar tu propia cuenta."
                    : "La cuenta tiene reportes pendientes de resolución.");
            if (cuenta.EstadoCuenta == estado)
                return RedirectToAction(nameof(Detalle), new { id });
            campo = 101;
            anterior = cuenta.EstadoCuenta.ToString();
            cuenta.EstadoCuenta = estado.Value;
            nuevo = estado.Value.ToString();
            evento.AccionCodigo = 105;
            resultado = await usuarios.UpdateSecurityStampAsync(cuenta);
        }
        else if (accion == "verificacion" && estado is 0 or 1 or 2)
        {
            return RedirectToAction("Indice", "Identidad", new { bandeja = true });
        }
        else if (accion is "asignar" or "retirar" && rol is not null && InicializacionRoles.Catalogo.Contains(rol))
        {
            var presente = await usuarios.IsInRoleAsync(cuenta, rol);
            var asignar = accion == "asignar";
            if (presente == asignar)
                return RedirectToAction(nameof(Detalle), new { id });
            var asignados = await usuarios.GetRolesAsync(cuenta);
            if (asignar && CompatibilidadRoles.EsComercial(rol) && asignados.Any(CompatibilidadRoles.EsPersonal))
                return Error(id, "Una cuenta del personal no puede recibir roles comerciales.");
            if (promocion)
            {
                retirar = asignados.Where(CompatibilidadRoles.EsComercial).OrderBy(r => r, StringComparer.Ordinal).ToArray();
                var compromisos = await CompatibilidadRoles.ConsultarAsync(contexto, id, token);
                var cambios = "confirmar:" + string.Join(",", retirar);
                var confirmacionEsperada = $"{actor}:{id}:{rol}:{cambios}";
                if (compromisos.Existen || confirmarRoles != cambios
                    || TempData["ConfirmacionRolPersonal"] as string != confirmacionEsperada)
                {
                    if (compromisos.Existen)
                        TempData.Remove("ConfirmacionRolPersonal");
                    else
                        TempData["ConfirmacionRolPersonal"] = confirmacionEsperada;
                    return View("ConfirmarRol", new ConfirmacionRol(id, cuenta.NombreVisible, rol, retirar, compromisos));
                }
            }
            if (!asignar && ((actor == id && rol == InicializacionRoles.Administrador)
                || (rol is InicializacionRoles.Moderador or InicializacionRoles.Gestor
                    && await TienePendientesAsync(id, rol, token))))
                return Error(id, "La cuenta aún requiere el rol seleccionado.");
            var nombre = usuarios.NormalizeName(rol);
            evento.RolContextoId = await contexto.Roles.Where(r => r.NormalizedName == nombre).Select(r => r.Id).SingleAsync(token);
            evento.AccionCodigo = asignar ? (short)107 : (short)108;
            campo = 106;
            anterior = presente ? "1" : "0";
            nuevo = asignar ? "1" : "0";
            resultado = asignar ? await usuarios.AddToRoleAsync(cuenta, rol) : await usuarios.RemoveFromRoleAsync(cuenta, rol);
        }
        else
        {
            return BadRequest();
        }

        if (!resultado.Succeeded)
            return Error(id, "No se confirmó el cambio.");
        foreach (var comercial in retirar)
        {
            if (!(await usuarios.RemoveFromRoleAsync(cuenta, comercial)).Succeeded)
                return Error(id, "No se confirmó el retiro de los roles comerciales.");
            var normalizado = usuarios.NormalizeName(comercial);
            var rolId = await contexto.Roles.Where(r => r.NormalizedName == normalizado).Select(r => r.Id).SingleAsync(token);
            await RegistrarCambioAsync(new EventoAuditoria { AccionCodigo = 108, ActorUsuarioId = actor,
                UsuarioAfectadoId = id, RolContextoId = rolId }, 106, "1", "0", token);
        }
        if ((accion is "asignar" or "retirar") && !(await usuarios.UpdateSecurityStampAsync(cuenta)).Succeeded)
            return Error(id, "No se confirmó la actualización de las sesiones.");
        await RegistrarCambioAsync(evento, campo, anterior, nuevo, token);
        await contexto.SaveChangesAsync(token);
        await transaccion.CommitAsync(token);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private async Task RegistrarCambioAsync(EventoAuditoria evento, short campo, string anterior, string nuevo, CancellationToken token)
    {
        auditoria.Agregar(evento);
        await contexto.SaveChangesAsync(token);
        contexto.Add(new DetalleCambioAuditoria { EventoAuditoriaId = evento.EventoAuditoriaId,
            CampoCodigo = campo, ValorAnterior = anterior, ValorNuevo = nuevo });
    }

    private async Task<bool> TienePendientesAsync(string id, string? rol, CancellationToken token)
    {
        var consulta = contexto.Set<Reporte>().Where(r => r.ResponsableUsuarioId == id && (r.Estado == 2 || r.Estado == 3));
        if (rol == InicializacionRoles.Moderador)
            consulta = consulta.Where(r => r.CalificacionReportadaId == null && r.ResenaReportadaId == null);
        if (rol == InicializacionRoles.Gestor)
            consulta = consulta.Where(r => r.CalificacionReportadaId != null || r.ResenaReportadaId != null);
        return await consulta.AnyAsync(token) ||
            (rol is null or InicializacionRoles.Moderador && await contexto.Set<CasoIncumplimiento>()
                .AnyAsync(c => c.ResponsableId == id && c.CerradoEn == null, token));
    }

    private IActionResult Error(string id, string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Detalle), new { id });
    }
}
