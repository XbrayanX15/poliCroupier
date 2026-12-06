using System.Security.Cryptography;
using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

public sealed record ResumenReputacion(string? Nombre, int Disponibles, int Activos, int Controversias, int Cerrados);

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccesoController(FlujoAcceso acceso, SignInManager<Usuario> sesiones,
    UserManager<Usuario> usuarios, ContextoPoliCroupier contexto, RegistroAuditoria auditoria,
    IDataProtectionProvider proteccion, ILogger<AccesoController> registro, TimeProvider reloj) : Controller
{
    internal const string IdentificadorTrasRegistro = "Acceso.IdentificadorTrasRegistro";
    private const string CookieDesafio = "PoliCroupier.Desafio";
    private const string CookieIntentos = "PoliCroupier.IntentosVisibles";
    private IDataProtector ProtectorIntentos => proteccion.CreateProtector("PoliCroupier.Acceso.IntentosVisibles.v2");
    private ITimeLimitedDataProtector Protector =>
        proteccion.CreateProtector("PoliCroupier.Acceso.Desafio.v1").ToTimeLimitedDataProtector();

    [HttpGet]
    public IActionResult Inicio(string? returnUrl)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        ViewData["CorreoAcceso"] = TempData[IdentificadorTrasRegistro] as string;
        return User.Identity?.IsAuthenticated == true ? Continuar(returnUrl) : View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Inicio(string? correo, string? contrasena, string? returnUrl, CancellationToken cancelacion)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        if (User.Identity?.IsAuthenticated == true)
            return Continuar(returnUrl);

        correo = correo?.Trim();
        ViewData["CorreoAcceso"] = correo is { Length: <= 256 } ? correo : null;
        if (string.IsNullOrEmpty(correo) || correo.Length > 256
            || string.IsNullOrEmpty(contrasena))
        {
            ViewData["AvisoAcceso"] = "Introduce tu correo o nombre de usuario y tu contraseña.";
            return View();
        }
        var contextoPublico = IdentificarContextoPublico(correo);
        var intentos = LeerIntentosPublicos(contextoPublico);

        var medicion = Stopwatch.StartNew();
        var demoraPublica = TimeSpan.FromMilliseconds(RandomNumberGenerator.GetInt32(600, 751));
        var inicio = await acceso.IniciarAsync(correo, contrasena, Request.Cookies[ConfianzaDispositivo.Cookie], cancelacion);
        if (inicio?.Cuenta is { } confiable)
        {
            Response.Cookies.Delete(CookieIntentos, OpcionesIntentos());
            await sesiones.SignInAsync(confiable, isPersistent: false, authenticationMethod: "DispositivoConfiable");
            return Continuar(returnUrl);
        }
        if (inicio?.Desafio is not Guid desafio)
        {
            var espera = demoraPublica - medicion.Elapsed;
            if (espera > TimeSpan.Zero)
                await Task.Delay(espera, cancelacion);
            var fallos = Math.Min(intentos.Fallos + 1, FlujoAcceso.LimiteFallos);
            var ahora = reloj.GetUtcNow();
            ViewData["Intentos"] = new IndicadorIntentosAcceso(fallos, null);
            var caduca = ahora.AddMinutes(15);
            Response.Cookies.Append(CookieIntentos, ProtectorIntentos.Protect(
                FormattableString.Invariant($"{contextoPublico}:{fallos}:{caduca.ToUnixTimeMilliseconds()}")), OpcionesIntentos(caduca));
            return View();
        }

        Response.Cookies.Delete(CookieIntentos, OpcionesIntentos());
        Response.Cookies.Append(CookieDesafio, Protector.Protect(desafio.ToString("N"), TimeSpan.FromMinutes(5)),
            OpcionesDesafio());
        return RedirectToAction(nameof(Verificar), new { returnUrl = RetornoLocal(returnUrl) });
    }

    [HttpGet]
    public async Task<IActionResult> Verificar(string? returnUrl, CancellationToken cancelacion)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        if (User.Identity?.IsAuthenticated == true)
            return Continuar(returnUrl);
        if (LeerDesafio() is Guid id && await acceso.ConsultarIntentosDesafioAsync(id, cancelacion) is { } intentos)
        {
            ViewData["Intentos"] = intentos;
            return View();
        }
        return RedirectToAction(nameof(Inicio), new { returnUrl = RetornoLocal(returnUrl) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verificar(string? codigo, bool recordar, string? returnUrl, CancellationToken cancelacion)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        if (User.Identity?.IsAuthenticated == true)
            return Continuar(returnUrl);
        if (LeerDesafio() is not Guid id)
            return RedirectToAction(nameof(Inicio), new { returnUrl = RetornoLocal(returnUrl) });

        if (codigo is { Length: 6 } && codigo.All(char.IsAsciiDigit)
            && await acceso.VerificarAsync(id, codigo, recordar, cancelacion) is { } accesoVerificado)
        {
            await sesiones.SignInAsync(accesoVerificado.Cuenta, isPersistent: false, authenticationMethod: "CodigoCorreo");
            if (accesoVerificado.Dispositivo is { } token)
                Response.Cookies.Append(ConfianzaDispositivo.Cookie, token, ConfianzaDispositivo.OpcionesCookie());
            Response.Cookies.Delete(CookieDesafio, OpcionesDesafio());
            return Continuar(returnUrl);
        }

        ViewData["AvisoAcceso"] = "No se pudo verificar el código. Comprueba el código o vuelve a iniciar sesión.";
        ViewData["Intentos"] = await acceso.ConsultarIntentosDesafioAsync(id, cancelacion);
        return View();
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Sesion(CancellationToken cancelacion, bool reputacion = false)
    {
        if (!User.IsInRole(InicializacionRoles.Administrador) && !User.IsInRole(InicializacionRoles.Moderador)
            && !User.IsInRole(InicializacionRoles.Gestor))
            return RedirectToAction("Inicio", "Mercado");
        var cuenta = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var moderador = User.IsInRole(InicializacionRoles.Moderador);
        var gestor = User.IsInRole(InicializacionRoles.Gestor);
        if (gestor && (reputacion || !moderador && !User.IsInRole(InicializacionRoles.Administrador)))
        {
            var reportes = contexto.Set<Reporte>().AsNoTracking().Where(r =>
                r.TipoCasoIncumplimiento == null && (r.CalificacionReportadaId != null || r.ResenaReportadaId != null));
            var totales = await reportes.Where(r => r.Estado == 1 || r.ResponsableUsuarioId == cuenta)
                .GroupBy(r => r.Estado).Select(g => new { Estado = g.Key, Total = g.Count() })
                .ToDictionaryAsync(g => g.Estado, g => g.Total, cancelacion);
            var pendientes = await contexto.Set<Controversia>().CountAsync(c => c.ResueltaEn == null, cancelacion);
            var nombre = await contexto.Users.Where(u => u.Id == cuenta).Select(u => u.NombreVisible)
                .SingleOrDefaultAsync(cancelacion);
            ViewData["EspacioReputacion"] = true;
            return View("SesionReputacion", new ResumenReputacion(nombre, totales.GetValueOrDefault((byte)1),
                totales.GetValueOrDefault((byte)2) + totales.GetValueOrDefault((byte)3), pendientes,
                totales.GetValueOrDefault((byte)4) + totales.GetValueOrDefault((byte)5)));
        }
        if (moderador || gestor)
            ViewData["ReportesPendientes"] = await contexto.Set<Reporte>().CountAsync(r => r.TipoCasoIncumplimiento == null
                && (r.Estado == 1 || (r.ResponsableUsuarioId == cuenta && (r.Estado == 2 || r.Estado == 3)))
                && (r.CalificacionReportadaId != null || r.ResenaReportadaId != null ? gestor : moderador), cancelacion);
        if (User.IsInRole(InicializacionRoles.Administrador) || moderador)
        {
            ViewData["IdentidadPendiente"] = await contexto.Set<ExpedienteIdentidad>().CountAsync(e => e.Estado == 0, cancelacion);
            ViewData["ArticulosPendientes"] = await contexto.Set<RevisionComercial>().CountAsync(r => r.RevisadaEn == null, cancelacion);
        }
        if (gestor)
            ViewData["ControversiasPendientes"] = await contexto.Set<Controversia>().CountAsync(c => c.ResueltaEn == null, cancelacion);
        if (User.IsInRole(InicializacionRoles.Administrador))
            ViewData["PropuestasPendientes"] = await contexto.Set<PropuestaSancion>().CountAsync(p => p.DecididaEn == null, cancelacion);
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cerrar(CancellationToken cancelacion)
    {
        var usuarioId = usuarios.GetUserId(User);
        if (usuarioId is null)
            return Challenge();

        await sesiones.SignOutAsync();
        try
        {
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 102, ActorUsuarioId = usuarioId });
            await contexto.SaveChangesAsync(cancelacion);
        }
        catch (Exception error) when (error is Microsoft.EntityFrameworkCore.DbUpdateException
            or Microsoft.Data.SqlClient.SqlException or OperationCanceledException)
        {
            registro.LogError(error, "No se confirmó el registro de auditoría del cierre de sesión.");
        }
        return RedirectToAction("Inicio", "Mercado");
    }

    private string? RetornoLocal(string? destino) => destino is { Length: <= 2048 } && Url.IsLocalUrl(destino)
        ? destino : null;

    private IActionResult Continuar(string? destino) => RetornoLocal(destino) is string local
        ? LocalRedirect(local) : RedirectToAction(nameof(Sesion));

    private Guid? LeerDesafio()
    {
        if (!Request.Cookies.TryGetValue(CookieDesafio, out var cookie))
            return null;
        try { return Guid.TryParseExact(Protector.Unprotect(cookie), "N", out var id) ? id : null; }
        catch (CryptographicException) { return null; }
    }

    private static CookieOptions OpcionesDesafio() => new()
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/Acceso/Verificar"
    };

    private string IdentificarContextoPublico(string identificador)
    {
        var normalizado = identificador.Contains('@') ? usuarios.NormalizeEmail(identificador) : usuarios.NormalizeName(identificador);
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(normalizado ?? identificador)));
    }

    private IndicadorIntentosAcceso LeerIntentosPublicos(string contextoPublico)
    {
        if (Request.Cookies.TryGetValue(CookieIntentos, out var cookie))
        {
            try
            {
                if (ProtectorIntentos.Unprotect(cookie).Split(':') is [var previo, var cantidad, var fecha]
                    && previo == contextoPublico
                    && int.TryParse(cantidad, CultureInfo.InvariantCulture, out var fallos) && fallos is >= 1 and <= FlujoAcceso.LimiteFallos
                    && long.TryParse(fecha, CultureInfo.InvariantCulture, out var milisegundos))
                {
                    var vence = DateTimeOffset.FromUnixTimeMilliseconds(milisegundos);
                    if (vence > reloj.GetUtcNow())
                        return new(fallos, null);
                }
            }
            catch (CryptographicException) { }
        }
        return new(0, null);
    }

    private static CookieOptions OpcionesIntentos(DateTimeOffset? vence = null) => new()
    {
        HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/", Expires = vence
    };
}
