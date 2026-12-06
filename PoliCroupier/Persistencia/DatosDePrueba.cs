using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

internal static class DatosDePrueba
{
    public static async Task EjecutarAsync(IServiceProvider servicios, IConfiguration configuracion)
    {
        var identidades = new (string Clave, string Nombre, string Rol)[]
        {
            ("Administrador", "Administración de prueba", InicializacionRoles.Administrador),
            ("Comprador", "Compra de prueba", InicializacionRoles.Comprador),
            ("Vendedor", "Venta de prueba", InicializacionRoles.Vendedor),
            ("Moderador", "Moderación de prueba", InicializacionRoles.Moderador),
            ("Gestor", "Reputación de prueba", InicializacionRoles.Gestor),
            ("Usuario", "Usuario de prueba", InicializacionRoles.UsuarioRegistrado)
        };
        var datos = identidades.Select(i => (i.Clave, i.Nombre, i.Rol,
            Correo: configuracion[$"Pruebas:{i.Clave}:Correo"]?.Trim(),
            Contrasena: configuracion[$"Pruebas:{i.Clave}:Contrasena"])).ToArray();
        if (datos.Any(i => string.IsNullOrEmpty(i.Correo) || string.IsNullOrEmpty(i.Contrasena))
            || datos.Select(i => i.Correo).Distinct(StringComparer.OrdinalIgnoreCase).Count() != datos.Length)
            throw new InvalidOperationException("Configura seis correos de prueba distintos y sus contraseñas mediante Secretos de usuario.");

        await InicializacionRoles.EjecutarAsync(servicios);
        await using var alcance = servicios.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var reloj = alcance.ServiceProvider.GetRequiredService<TimeProvider>();
        var auditoria = alcance.ServiceProvider.GetRequiredService<RegistroAuditoria>();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var cuentas = new Dictionary<string, Usuario>();

        foreach (var dato in datos.OrderBy(d => d.Correo, StringComparer.OrdinalIgnoreCase))
        {
            if (await usuarios.FindByEmailAsync(dato.Correo!) is not null
                || await usuarios.FindByNameAsync($"prueba-{dato.Clave}") is not null)
                throw new InvalidOperationException("Ya existe una cuenta con el correo o nombre de prueba. No se asignaron roles.");
            var cuenta = new Usuario { UserName = $"prueba-{dato.Clave}", NombreVisible = dato.Nombre,
                Email = dato.Correo, EstadoCuenta = 1, EstadoVerificacion = 1, LockoutEnabled = true,
                FechaActualizacionVerificacion = reloj.GetUtcNow().UtcDateTime };
            Exigir(await usuarios.CreateAsync(cuenta, dato.Contrasena!));
            Exigir(await usuarios.AddToRoleAsync(cuenta, InicializacionRoles.UsuarioRegistrado));
            if (dato.Rol != InicializacionRoles.UsuarioRegistrado)
                Exigir(await usuarios.AddToRoleAsync(cuenta, dato.Rol));
            cuentas.Add(dato.Clave, cuenta);
        }

        foreach (var tipo in new byte[] { 1, 2, 3 })
        {
            var operacion = new OperacionSimulada { IdentificadorOperacion = $"PRUEBA-{tipo}",
                TipoOperacion = tipo, EstadoOperacion = 2, DescripcionSimulacion = "Operación ficticia de prueba." };
            contexto.Add(operacion);
            await contexto.SaveChangesAsync();
            contexto.Add(new ParticipacionOperacion { OperacionId = operacion.OperacionId,
                UsuarioId = cuentas[tipo == 3 ? "Usuario" : "Vendedor"].Id, FuncionParticipante = tipo == 3 ? (byte)4 : (byte)2 });
            if (tipo != 3)
            {
                contexto.Add(new ParticipacionOperacion { OperacionId = operacion.OperacionId,
                    UsuarioId = cuentas["Comprador"].Id, FuncionParticipante = tipo == 1 ? (byte)1 : (byte)3 });
                var acuerdo = reloj.GetUtcNow().UtcDateTime.AddDays(-2);
                contexto.Add(new CumplimientoOperacionSimulada { OperacionId = operacion.OperacionId, Importe = 100,
                    AcordadaEn = acuerdo, PagoVenceEn = tipo == 2 ? acuerdo.AddHours(72) : null,
                    PagadaEn = acuerdo.AddHours(1), ConfirmadorPagoId = cuentas["Comprador"].Id, EnvioVenceEn = acuerdo.AddHours(73),
                    EnviadaEn = acuerdo.AddHours(2), ConfirmadorEnvioId = cuentas["Vendedor"].Id,
                    ReferenciaEnvio = $"ENVIO-DEMO-{Guid.NewGuid():N}", EntregaVenceEn = acuerdo.AddHours(2).AddDays(7),
                    EntregadaEn = acuerdo.AddHours(3), ConfirmadorEntregaId = cuentas["Comprador"].Id });
            }
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 201, ActorUsuarioId = cuentas["Administrador"].Id,
                OperacionAfectadaId = operacion.OperacionId });
            await contexto.SaveChangesAsync();
        }

        var publicacion = new PublicacionSimulada { AutorUsuarioId = cuentas["Vendedor"].Id,
            Titulo = "Publicación de prueba", Descripcion = "Contenido ficticio para probar consultas y reportes.",
            EstadoVisibilidad = 1 };
        contexto.Add(publicacion);
        await contexto.SaveChangesAsync();
        auditoria.Agregar(new EventoAuditoria { AccionCodigo = 202, ActorUsuarioId = cuentas["Administrador"].Id,
            PublicacionAfectadaId = publicacion.PublicacionId });
        await contexto.SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    private static void Exigir(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
            throw new InvalidOperationException("Error al preparar datos de prueba: "
                + string.Join(", ", resultado.Errors.Select(e => e.Code)));
    }
}
