using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

namespace PoliCroupier.Controladores;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RegistroController(UserManager<Usuario> usuarios, ContextoPoliCroupier contexto,
    ModalidadesComerciales modalidades, IdentidadFicticia identidad, PresentacionIdentidad presentacion) : Controller
{
    [HttpGet]
    public IActionResult Inicio(string? returnUrl)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        return User.Identity?.IsAuthenticated == true ? RedirectToAction("Sesion", "Acceso") : View(new DatosRegistro());
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("registro")]
    public async Task<IActionResult> Inicio(DatosRegistro datos, string? returnUrl, CancellationToken cancelacion)
    {
        if (User.Identity?.IsAuthenticated == true)
            return Forbid();
        var retorno = RetornoLocal(returnUrl);
        ViewData["Retorno"] = retorno;
        if (datos.Nacimiento is not DateOnly nacimiento || !identidad.MayorDeEdad(nacimiento))
            ModelState.AddModelError(nameof(datos.Nacimiento), "Debes tener al menos 18 años cumplidos.");
        if ((datos.Nombre?.Trim().Length ?? 0) + (datos.ApellidoPaterno?.Trim().Length ?? 0)
            + (datos.ApellidoMaterno?.Trim().Length ?? 0) > 148)
            ModelState.AddModelError(nameof(datos.Nombre), "El nombre completo supera la longitud permitida.");
        if ((datos.IdentificacionDemo is not null || datos.ComprobanteDemo is not null)
            && (!datos.PresentarIdentidad || !await IdentidadFicticia.ValidarPlantillasAsync(
                datos.IdentificacionDemo, datos.ComprobanteDemo, cancelacion)))
            ModelState.AddModelError("", "Para adjuntar documentos, selecciona la presentación y utiliza ambas plantillas ficticias intactas.");
        if (!ModelState.IsValid)
            return View(datos);

        var correo = datos.Correo.Trim();
        var cuenta = new Usuario
        {
            UserName = datos.NombreUsuario,
            Email = correo,
            NombreVisible = string.Join(" ", new[] { datos.Nombre!.Trim(), datos.ApellidoPaterno!.Trim(), datos.ApellidoMaterno?.Trim() }
                .Where(parte => !string.IsNullOrWhiteSpace(parte))),
            EstadoCuenta = 1,
            EstadoVerificacion = 0,
            LockoutEnabled = true
        };
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        try
        {
            var resultado = await usuarios.CreateAsync(cuenta, datos.Contrasena);
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                {
                    if (error.Code is "DuplicateEmail" or "DuplicateUserName")
                        MarcarDuplicado(error.Code == "DuplicateEmail");
                    else
                        ModelState.AddModelError("", Traducir(error.Code));
                }
                return View(datos);
            }

            resultado = await usuarios.AddToRoleAsync(cuenta, InicializacionRoles.UsuarioRegistrado);
            if (!resultado.Succeeded)
                throw new InvalidOperationException("No se pudo asignar el rol base.");
            await modalidades.HabilitarAsync(cuenta, datos.Modalidad, cancelacion);
            var perfil = new PerfilIdentidad { UsuarioId = cuenta.Id, Nombres = datos.Nombre!.Trim(),
                ApellidoPaterno = datos.ApellidoPaterno!.Trim(), ApellidoMaterno = datos.ApellidoMaterno?.Trim(),
                Nacimiento = datos.Nacimiento!.Value };
            contexto.Add(perfil);
            if (datos.PresentarIdentidad)
                await presentacion.GuardarAsync(perfil, cancelacion);
            else
                await contexto.SaveChangesAsync(cancelacion);
            await transaccion.CommitAsync(cancelacion);
            TempData[AccesoController.IdentificadorTrasRegistro] = cuenta.UserName;
            return RedirectToAction(nameof(AccesoController.Inicio), "Acceso", new { returnUrl = retorno });
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException
            { Number: 2601 or 2627 })
        {
            await transaccion.RollbackAsync(cancelacion);
            contexto.ChangeTracker.Clear();
            var correoOcupado = await usuarios.FindByEmailAsync(correo) is not null;
            var nombreOcupado = await usuarios.FindByNameAsync(datos.NombreUsuario) is not null;
            if (!correoOcupado && !nombreOcupado)
                throw;

            if (correoOcupado) MarcarDuplicado(esCorreo: true);
            if (nombreOcupado) MarcarDuplicado(esCorreo: false);
            return View(datos);
        }
    }

    [HttpGet]
    public IActionResult SolicitudRecibida(string? returnUrl)
    {
        ViewData["Retorno"] = RetornoLocal(returnUrl);
        return View();
    }

    private string? RetornoLocal(string? destino) => destino is { Length: <= 2048 } && Url.IsLocalUrl(destino)
        ? destino : null;

    private void MarcarDuplicado(bool esCorreo)
    {
        if (esCorreo)
        {
            ViewData["CorreoRegistrado"] = true;
            ModelState.AddModelError(nameof(DatosRegistro.Correo), "Este correo electrónico ya está registrado.");
        }
        else
        {
            ModelState.AddModelError(nameof(DatosRegistro.NombreUsuario), "Este nombre de usuario ya está en uso. Elige otro.");
        }
    }

    private static string Traducir(string codigo) => codigo.StartsWith("Password", StringComparison.Ordinal)
        ? "Usa al menos ocho caracteres, con mayúscula, minúscula, número y símbolo."
        : "Revisa los datos y vuelve a intentarlo.";
}
