using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

var inicializarRoles = args is ["--inicializar-roles"];
var prepararPruebas = args is ["--preparar-pruebas"];
var prepararMercado = args is ["--preparar-mercado"];
var crearPrimerAdministrador = args is ["--crear-primer-administrador"];
var constructor = WebApplication.CreateBuilder(inicializarRoles || prepararPruebas || prepararMercado || crearPrimerAdministrador ? [] : args);
var conexion = constructor.Configuration.GetConnectionString("PoliCroupier")
    ?? throw new InvalidOperationException("Configura la conexión a la base de datos de Poli Croupier.");

constructor.Services.AddControllersWithViews();
constructor.Services.AddRateLimiter(opciones =>
{
    opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    opciones.AddFixedWindowLimiter("registro", limite =>
    {
        limite.PermitLimit = 10;
        limite.Window = TimeSpan.FromMinutes(1);
    });
});
constructor.Services.AddSingleton(TimeProvider.System);
constructor.Services.AddScoped<RegistroAuditoria>();
constructor.Services.AddScoped<FlujoAcceso>();
constructor.Services.AddScoped<ElegibilidadAcceso>();
constructor.Services.AddScoped<RestriccionesCuenta>();
constructor.Services.AddScoped<ComercioSimulado>();
constructor.Services.AddScoped<ModalidadesComerciales>();
constructor.Services.AddSingleton<IdentidadFicticia>();
constructor.Services.AddScoped<PresentacionIdentidad>();
constructor.Services.AddScoped<ConfianzaDispositivo>();
constructor.Services.AddScoped<CicloComercial>();
constructor.Services.AddHostedService<ProcesadorCumplimiento>();
constructor.Services.AddScoped<DemostracionMercado>();
constructor.Services.AddHostedService<ProcesadorSubastas>();
constructor.Services.AddSingleton<RepositorioEvidencia>();
constructor.Services.AddSingleton<CorreoAcceso>();
constructor.Services.AddScoped<RegistroNotificaciones>();
constructor.Services.AddHostedService<ProcesadorCorreo>();
constructor.Services.AddHostedService<ProcesadorVencimientos>();
constructor.Services.AddSingleton<ProteccionAuditoria>();
constructor.Services.AddDbContext<ContextoPoliCroupier>((servicios, opciones) =>
{
    opciones.UseSqlServer(conexion, sql => sql.MigrationsHistoryTable("HistorialMigraciones", "dbo"));
    opciones.AddInterceptors(servicios.GetRequiredService<ProteccionAuditoria>());
});
constructor.Services.AddIdentity<Usuario, Rol>(opciones =>
    {
        opciones.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
        opciones.Stores.MaxLengthForKeys = 128;
        opciones.User.RequireUniqueEmail = true;
        opciones.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<ContextoPoliCroupier>()
    .AddClaimsPrincipalFactory<IdentidadPrincipal>();
constructor.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Acceso/Inicio";
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Events.OnValidatePrincipal = contexto =>
        contexto.HttpContext.RequestServices.GetRequiredService<ElegibilidadAcceso>().ValidarSesionAsync(contexto);
});

var aplicacion = constructor.Build();
if (crearPrimerAdministrador)
{
    Environment.ExitCode = await PrimerAdministrador.EjecutarAsync(
        aplicacion.Services, aplicacion.Environment.IsDevelopment(), conexion);
    return;
}
if (prepararMercado)
{
    if (!aplicacion.Environment.IsDevelopment())
        throw new InvalidOperationException("El catálogo ficticio solo se prepara en Development.");
    await InicializacionRoles.EjecutarAsync(aplicacion.Services);
    await using var alcance = aplicacion.Services.CreateAsyncScope();
    await alcance.ServiceProvider.GetRequiredService<DemostracionMercado>().PrepararAsync();
    aplicacion.Logger.LogInformation("Catálogo de demostración preparado.");
    return;
}
if (prepararPruebas)
{
    if (!aplicacion.Environment.IsDevelopment())
        throw new InvalidOperationException("Los datos de prueba solo se preparan en Development.");
    await DatosDePrueba.EjecutarAsync(aplicacion.Services, aplicacion.Configuration);
    aplicacion.Logger.LogInformation("Cuentas y operaciones de prueba preparadas.");
    return;
}
if (inicializarRoles)
{
    await InicializacionRoles.EjecutarAsync(aplicacion.Services);
    aplicacion.Logger.LogInformation("Catálogo de roles inicializado.");
    return;
}

aplicacion.UseHttpsRedirection();
aplicacion.UseStaticFiles();
aplicacion.UseRouting();
aplicacion.UseRateLimiter();
aplicacion.UseAuthentication();
aplicacion.UseAuthorization();
aplicacion.MapControllerRoute("portada", "", new { controller = "Mercado", action = "Inicio" });
aplicacion.MapControllerRoute("principal", "{controller}/{action=Inicio}/{id?}");
aplicacion.Run();
