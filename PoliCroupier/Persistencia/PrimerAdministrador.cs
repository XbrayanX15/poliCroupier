using System.Data;
using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

internal static class PrimerAdministrador
{
    private const string BaseDemostracion = "PoliCroupier_Demostracion";

    public static async Task<int> EjecutarAsync(IServiceProvider servicios, bool desarrollo, string conexion)
    {
        if (!desarrollo || !EsDemostracion(new SqlConnectionStringBuilder(conexion).InitialCatalog))
            return Rechazar("El comando requiere Development y el catálogo PoliCroupier_Demostracion.");
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return Rechazar("Ejecuta el comando directamente en una terminal interactiva.");

        await using var alcance = servicios.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
        var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<Rol>>();
        await contexto.Database.OpenConnectionAsync();
        await using var comprobarBase = contexto.Database.GetDbConnection().CreateCommand();
        comprobarBase.CommandText = "SELECT DB_NAME();";
        if (!EsDemostracion(await comprobarBase.ExecuteScalarAsync() as string))
            return Rechazar("La base de datos de la conexión activa no es la de demostración.");

        var rol = await roles.FindByNameAsync(InicializacionRoles.Administrador);
        if (rol is null || !await roles.RoleExistsAsync(InicializacionRoles.UsuarioRegistrado))
            return Rechazar("Faltan los roles Administrador o Usuario Registrado. No se creó ninguna cuenta.");
        var asignaciones = contexto.Set<IdentityUserRole<string>>().Where(r => r.RoleId == rol.Id);
        if (await asignaciones.AnyAsync())
            return Rechazar("Ya existe una cuenta con el rol Administrador.");

        Console.Write("Correo del Administrador: ");
        var correo = Console.ReadLine()?.Trim();
        if (correo is not { Length: > 0 and <= 256 } || !MailAddress.TryCreate(correo, out var direccion)
            || direccion.Address != correo)
            return Rechazar("Escribe una dirección de correo válida.");
        if (await usuarios.FindByEmailAsync(correo) is not null)
            return Rechazar("El correo ya pertenece a una cuenta. Usa un correo distinto.");

        Console.Write("Contraseña (entrada oculta, Esc para cancelar): ");
        var contrasena = LeerContrasena();
        if (contrasena is null)
            return Rechazar("Inicialización cancelada.");
        Console.Write("Confirma la contraseña: ");
        if (contrasena != LeerContrasena())
            return Rechazar("Las contraseñas no coinciden.");

        await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await contexto.Database.ExecuteSqlRawAsync("""
            DECLARE @resultado int;
            EXEC @resultado = sp_getapplock @Resource = N'PoliCroupier.PrimerAdministrador',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @resultado < 0 THROW 50001, 'No se pudo coordinar la creación del primer administrador.', 1;
            """);
        if (await asignaciones.AnyAsync() || await usuarios.FindByEmailAsync(correo) is not null)
            return Rechazar("Ya existe un Administrador o una cuenta con ese correo. No se aplicaron cambios.");

        var cuenta = new Usuario
        {
            UserName = $"admin-demo-{Guid.NewGuid():N}",
            Email = correo,
            NombreVisible = "Administrador de demostración",
            EstadoCuenta = 1,
            EstadoVerificacion = 0,
            LockoutEnabled = true
        };
        var resultado = await usuarios.CreateAsync(cuenta, contrasena);
        if (resultado.Succeeded)
            resultado = await usuarios.AddToRolesAsync(cuenta,
                [InicializacionRoles.UsuarioRegistrado, InicializacionRoles.Administrador]);
        if (!resultado.Succeeded)
            return Rechazar("Identity rechazó la creación o asignación de roles: "
                + string.Join(", ", resultado.Errors.Select(error => error.Code)));

        await transaccion.CommitAsync();
        Console.WriteLine("Cuenta de Administrador creada. Inicia sesión con tu correo y el código enviado por Gmail.");
        return 0;
    }

    private static bool EsDemostracion(string? baseDatos) =>
        string.Equals(baseDatos, BaseDemostracion, StringComparison.OrdinalIgnoreCase);

    private static string? LeerContrasena()
    {
        var caracteres = new char[256];
        var longitud = 0;
        try
        {
            while (true)
            {
                var tecla = Console.ReadKey(intercept: true);
                if (tecla.Key == ConsoleKey.Enter)
                    return new string(caracteres, 0, longitud);
                if (tecla.Key == ConsoleKey.Escape)
                    return null;
                if (tecla.Key == ConsoleKey.Backspace && longitud > 0)
                    caracteres[--longitud] = '\0';
                else if (!char.IsControl(tecla.KeyChar))
                {
                    if (longitud == caracteres.Length)
                        return null;
                    caracteres[longitud++] = tecla.KeyChar;
                }
            }
        }
        finally
        {
            Array.Clear(caracteres);
            Console.WriteLine();
        }
    }

    private static int Rechazar(string mensaje)
    {
        Console.Error.WriteLine(mensaje);
        return 1;
    }
}
