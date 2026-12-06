using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

internal static class InicializacionRoles
{
    public const string Administrador = "Administrador";
    public const string UsuarioRegistrado = "Usuario Registrado";
    public const string Moderador = "Moderador";
    public const string Gestor = "Gestor de Reputación";
    public const string Comprador = "Comprador";
    public const string Vendedor = "Vendedor";
    public static IReadOnlyList<string> Catalogo { get; } =
        [Administrador, Comprador, Gestor, Moderador, UsuarioRegistrado, Vendedor];

    public static async Task EjecutarAsync(IServiceProvider servicios)
    {
        await using var alcance = servicios.CreateAsyncScope();
        var contexto = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
        var roles = alcance.ServiceProvider.GetRequiredService<RoleManager<Rol>>();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable);

        await contexto.Database.ExecuteSqlRawAsync("""
            DECLARE @resultado int;
            EXEC @resultado = sp_getapplock @Resource = N'PoliCroupier.InicializacionRoles',
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
            IF @resultado < 0 THROW 50001, 'No se pudo coordinar la inicialización de roles.', 1;
            """);

        foreach (var nombre in Catalogo)
        {
            if (await roles.RoleExistsAsync(nombre))
                continue;

            var resultado = await roles.CreateAsync(new Rol { Name = nombre });
            if (!resultado.Succeeded)
                throw new InvalidOperationException($"No se pudo inicializar el rol {nombre}: "
                    + string.Join(", ", resultado.Errors.Select(error => error.Code)));
        }

        await transaccion.CommitAsync();
    }
}
