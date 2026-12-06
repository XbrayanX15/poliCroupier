using System.Diagnostics;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;
using PoliCroupier.Servicios;

const string baseDePruebas = "PoliCroupier_Pruebas";
var configuracion = new ConfigurationBuilder().AddEnvironmentVariables().Build();
var conexion = configuracion["ConnectionStrings:PruebasPoliCroupier"];
if (args is not ["--ejecutar"] || string.IsNullOrWhiteSpace(conexion)
    || !string.Equals(new SqlConnectionStringBuilder(conexion).InitialCatalog, baseDePruebas, StringComparison.Ordinal))
{
    Console.Error.WriteLine($"Define ConnectionStrings__PruebasPoliCroupier con destino {baseDePruebas} y pasa --ejecutar.");
    return 2;
}

var aprobadas = 0;
var fallidas = 0;
var ahora = new DateTimeOffset(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);
var reloj = new RelojDePrueba(ahora);
var identidad = new IdentidadFicticia(reloj);
Verificar("18 años cumplidos", identidad.MayorDeEdad(new DateOnly(2008, 11, 24)));
Verificar("menor de edad", !identidad.MayorDeEdad(new DateOnly(2008, 11, 25)));
Verificar("fecha futura", !identidad.MayorDeEdad(new DateOnly(2027, 1, 1)));
Verificar("día civil de México todavía anterior al cumpleaños", !new IdentidadFicticia(new RelojDePrueba(
    new DateTimeOffset(2026, 11, 24, 1, 0, 0, TimeSpan.Zero))).MayorDeEdad(new DateOnly(2008, 11, 24)));
var plantillaUno = IdentidadFicticia.Plantilla(1);
var plantillaDos = IdentidadFicticia.Plantilla(2);
Verificar("plantillas ficticias intactas aceptadas", await IdentidadFicticia.ValidarPlantillasAsync(
    Archivo(plantillaUno, "identificacion.txt"), Archivo(plantillaDos, "comprobante.txt"), default));
plantillaDos[^1] ^= 1;
Verificar("plantilla ficticia alterada rechazada", !await IdentidadFicticia.ValidarPlantillasAsync(
    Archivo(plantillaUno, "identificacion.txt"), Archivo(plantillaDos, "comprobante.txt"), default));
Verificar("archivos externos con otra extensión rechazados", !await IdentidadFicticia.ValidarPlantillasAsync(
    Archivo(plantillaUno, "identificacion.pdf"), Archivo(IdentidadFicticia.Plantilla(2), "comprobante.txt"), default));

var corte = ahora.UtcDateTime.AddMinutes(-5);
Verificar("instante anterior al corte", CicloComercial.EnPlazo(corte.AddTicks(-1), corte));
Verificar("instante exacto del corte", !CicloComercial.EnPlazo(corte, corte));
Verificar("instante posterior al corte", !CicloComercial.EnPlazo(corte.AddTicks(1), corte));
var fila = new CumplimientoOperacionSimulada { PagoVenceEn = ahora.UtcDateTime };
Verificar("pago vencido", CicloComercial.TipoVencido(fila, ahora.UtcDateTime) == 1);
fila.PagadaEn = ahora.UtcDateTime.AddHours(-72);
fila.EnvioVenceEn = ahora.UtcDateTime;
Verificar("envío vencido", CicloComercial.TipoVencido(fila, ahora.UtcDateTime) == 2);
fila.EnviadaEn = ahora.UtcDateTime.AddDays(-7);
fila.EntregaVenceEn = ahora.UtcDateTime;
Verificar("entrega vencida", CicloComercial.TipoVencido(fila, ahora.UtcDateTime) == 3);
fila.EntregadaEn = ahora.UtcDateTime;
Verificar("operación entregada no genera un caso", CicloComercial.TipoVencido(fila, ahora.UtcDateTime) == 0);

var servicios = new ServiceCollection();
servicios.AddLogging();
servicios.AddSingleton<IConfiguration>(configuracion);
servicios.AddSingleton<TimeProvider>(reloj);
servicios.AddScoped<RegistroAuditoria>();
servicios.AddScoped<RegistroNotificaciones>();
servicios.AddScoped<ComercioSimulado>();
servicios.AddScoped<CicloComercial>();
servicios.AddScoped<ConfianzaDispositivo>();
servicios.AddDbContext<ContextoPoliCroupier>(opciones => opciones.UseSqlServer(conexion,
    sql => sql.MigrationsHistoryTable("HistorialMigraciones", "dbo")));
servicios.AddIdentityCore<Usuario>(opciones =>
{
    opciones.Stores.SchemaVersion = IdentitySchemaVersions.Version2;
    opciones.Stores.MaxLengthForKeys = 128;
}).AddRoles<Rol>().AddEntityFrameworkStores<ContextoPoliCroupier>();
await using var proveedor = servicios.BuildServiceProvider();
await using var alcance = proveedor.CreateAsyncScope();
var db = alcance.ServiceProvider.GetRequiredService<ContextoPoliCroupier>();
await db.Database.MigrateAsync();
Verificar("migraciones aplicadas en base independiente", !(await db.Database.GetPendingMigrationsAsync()).Any());
var lote = $"PRUEBA-{Guid.NewGuid():N}";
db.AddRange(Enumerable.Range(1, 1000).Select(numero => new OperacionSimulada
{
    IdentificadorOperacion = $"{lote}-{numero:D4}", TipoOperacion = (byte)(1 + numero % 3),
    EstadoOperacion = (byte)(1 + numero % 2), DescripcionSimulacion = "Registro de rendimiento en base aislada."
}));
await db.SaveChangesAsync();
var cronometro = Stopwatch.StartNew();
var consulta = db.Set<OperacionSimulada>().AsNoTracking().Where(o => o.IdentificadorOperacion.StartsWith(lote));
var total = await consulta.CountAsync();
var pagina = await consulta.OrderByDescending(o => o.OperacionId).Take(25).ToListAsync();
cronometro.Stop();
Verificar("lectura de 1,000 operaciones y paginación", total == 1000 && pagina.Count == 25);
Console.WriteLine($"Lectura SQL (conteo y primera página): {cronometro.ElapsedMilliseconds} ms.");
var vencida = new OperacionSimulada { IdentificadorOperacion = lote + "-VENCIDA", TipoOperacion = 2,
    EstadoOperacion = 1, DescripcionSimulacion = "Vencimiento aislado para pruebas." };
db.Add(vencida);
await db.SaveChangesAsync();
db.Add(new CumplimientoOperacionSimulada { OperacionId = vencida.OperacionId, Importe = 100,
    AcordadaEn = ahora.UtcDateTime.AddHours(-72), PagoVenceEn = ahora.UtcDateTime });
await db.SaveChangesAsync();
await Task.WhenAll(Detectar(), Detectar());
Verificar("dos detectores concurrentes producen un caso en el límite de pago",
    await db.Set<CasoIncumplimiento>().CountAsync(c => c.OperacionId == vencida.OperacionId && c.Tipo == 1) == 1);
Verificar("detección auditada una sola vez y sin actor ficticio",
    await db.Set<EventoAuditoria>().CountAsync(e => e.AccionCodigo == 216 && e.OperacionAfectadaId == vencida.OperacionId
        && e.ActorUsuarioId == null) == 1);
var usuarios = alcance.ServiceProvider.GetRequiredService<UserManager<Usuario>>();
var alias = $"prueba-{Guid.NewGuid():N}";
var cuenta = new Usuario { UserName = alias, Email = $"{alias}@example.invalid",
    NombreVisible = "Cuenta aislada", EstadoCuenta = 1 };
var creada = await usuarios.CreateAsync(cuenta, $"Prueba1!{Convert.ToHexString(RandomNumberGenerator.GetBytes(16))}");
if (!creada.Succeeded)
    throw new InvalidOperationException("Falló la preparación de la cuenta ficticia.");
var confianza = alcance.ServiceProvider.GetRequiredService<ConfianzaDispositivo>();
var dispositivo = confianza.Crear(cuenta);
await db.SaveChangesAsync();
Verificar("confianza válida para su titular", await confianza.ValidarAsync(cuenta, dispositivo, default));
Verificar("token manipulado rechazado", !await confianza.ValidarAsync(cuenta, dispositivo[..^1] +
    (dispositivo[^1] == 'A' ? 'B' : 'A'), default));
var vencimiento = new ConfianzaDispositivo(db, usuarios, new RelojDePrueba(ahora.AddDays(60)));
Verificar("confianza vencida en el límite de 60 días", !await vencimiento.ValidarAsync(cuenta, dispositivo, default));
var anterior = cuenta.SecurityStamp;
cuenta.SecurityStamp = Guid.NewGuid().ToString();
Verificar("cambio de sello invalida confianza", !await confianza.ValidarAsync(cuenta, dispositivo, default));
cuenta.SecurityStamp = anterior;
var persistido = await db.Set<DispositivoConfiable>().SingleAsync(d => d.UsuarioId == cuenta.Id);
persistido.RevocadoEn = ahora.UtcDateTime;
await db.SaveChangesAsync();
Verificar("revocación persistida rechaza token", !await confianza.ValidarAsync(cuenta, dispositivo, default));
Console.WriteLine($"Aprobadas: {aprobadas}; fallidas: {fallidas}; total: {aprobadas + fallidas}.");
return fallidas == 0 ? 0 : 1;

async Task Detectar()
{
    await using var alcanceDetector = proveedor.CreateAsyncScope();
    await alcanceDetector.ServiceProvider.GetRequiredService<CicloComercial>().DetectarAsync(default);
}

static FormFile Archivo(byte[] bytes, string nombre) =>
    new(new MemoryStream(bytes), 0, bytes.Length, "documento", nombre);

void Verificar(string nombre, bool condicion)
{
    if (condicion) aprobadas++;
    else fallidas++;
    Console.WriteLine($"{(condicion ? "OK" : "FALLO")} {nombre}");
}

sealed class RelojDePrueba(DateTimeOffset instante) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => instante;
}

