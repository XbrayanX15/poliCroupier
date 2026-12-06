using System.Globalization;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class FlujoAcceso(
    ContextoPoliCroupier contexto, UserManager<Usuario> usuarios, IPasswordHasher<Usuario> contrasenas,
    ElegibilidadAcceso elegibilidad, CorreoAcceso correo, RegistroAuditoria auditoria,
    TimeProvider reloj, IConfiguration configuracion, ConfianzaDispositivo confianza, RegistroNotificaciones notificaciones)
{
    public const int LimiteFallos = 5;
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(5);
    private static readonly Usuario CuentaSenuelo = new();
    private static readonly Lazy<string> ResumenSenuelo = new(() =>
        new PasswordHasher<Usuario>().HashPassword(CuentaSenuelo, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));
    private IQueryable<DesafioAcceso> Desafios => contexto.Set<DesafioAcceso>();

    public async Task<InicioAcceso?> IniciarAsync(string identificador, string contrasena, string? dispositivo, CancellationToken cancelacion)
    {
        var resumenSenuelo = ResumenSenuelo.Value;
        var esCorreo = identificador.Contains('@');
        var normalizado = esCorreo ? usuarios.NormalizeEmail(identificador) : usuarios.NormalizeName(identificador);
        var cuenta = await contexto.Users
            .Where(u => (esCorreo && u.NormalizedEmail == normalizado) || u.NormalizedUserName == normalizado)
            .OrderByDescending(u => esCorreo && u.NormalizedEmail == normalizado)
            .Select(u => new { u.Id, CoincideCorreo = esCorreo && u.NormalizedEmail == normalizado })
            .FirstOrDefaultAsync(cancelacion);
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        var usuario = cuenta is null ? null : await BloquearUsuarioAsync(cuenta.Id, cancelacion);
        var ahora = reloj.GetUtcNow();
        if (usuario?.LockoutEnd > ahora)
        {
            contrasenas.VerifyHashedPassword(CuentaSenuelo, resumenSenuelo, contrasena);
            return null;
        }

        var coincideCuenta = usuario is not null
            && (cuenta!.CoincideCorreo ? usuario.NormalizedEmail : usuario.NormalizedUserName) == normalizado;
        var resumen = coincideCuenta ? usuario!.PasswordHash : null;
        var resultadoClave = contrasenas.VerifyHashedPassword(resumen is null ? CuentaSenuelo : usuario!,
            resumen ?? resumenSenuelo, contrasena);
        if (usuario is null || resumen is null || resultadoClave == PasswordVerificationResult.Failed)
        {
            await RegistrarFalloAsync(coincideCuenta ? usuario : null, 1, ahora, cancelacion);
            await contexto.SaveChangesAsync(cancelacion);
            await transaccion.CommitAsync(cancelacion);
            return null;
        }

        if (!await elegibilidad.PermiteAccesoAsync(usuario!, cancelacion))
            return null;

        if (await confianza.ValidarAsync(usuario!, dispositivo, cancelacion))
        {
            usuario!.AccessFailedCount = 0;
            usuario.LockoutEnd = null;
            usuario.ConcurrencyStamp = Guid.NewGuid().ToString();
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 112, ActorUsuarioId = usuario.Id });
            await contexto.SaveChangesAsync(cancelacion);
            await transaccion.CommitAsync(cancelacion);
            return new InicioAcceso(null, usuario);
        }

        if (!correo.Disponible || !short.TryParse(configuracion["Acceso:VersionClave"], out var version)
            || version <= 0 || ObtenerClave(version) is not { } clave || usuario!.Email is not { } destino
            || destino.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
            return null;

        var desafio = await Desafios.SingleOrDefaultAsync(d => d.UsuarioId == usuario.Id, cancelacion);
        if (desafio is null)
        {
            desafio = new DesafioAcceso { UsuarioId = usuario.Id };
            contexto.Add(desafio);
        }
        var id = Guid.NewGuid();
        var codigo = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        var emitidoEn = MilisegundoUtc(reloj.GetUtcNow());
        desafio.DesafioId = id;
        desafio.EmitidoEn = emitidoEn;
        desafio.VersionClaveVerificador = version;
        desafio.VerificadorCodigo = Verificador(clave, id, codigo, usuario.SecurityStamp);
        desafio.ConsumidoEn = null;
        desafio.EstadoEntrega = 0;
        desafio.CantidadIntentosEntrega = 0;
        var sello = usuario.SecurityStamp;
        await contexto.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        await transaccion.DisposeAsync();

        return await EntregarAsync(usuario.Id, id, destino, sello, codigo, emitidoEn, usuario.NombreVisible, cancelacion) ? new InicioAcceso(id, null) : null;
    }

    public async Task<AccesoVerificado?> VerificarAsync(Guid id, string codigo, bool recordar, CancellationToken cancelacion)
    {
        var usuarioId = await Desafios.Where(d => d.DesafioId == id).Select(d => d.UsuarioId)
            .SingleOrDefaultAsync(cancelacion);
        if (usuarioId is null)
            return null;

        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        var usuario = await BloquearUsuarioAsync(usuarioId, cancelacion);
        var desafio = await Desafios.SingleOrDefaultAsync(d => d.DesafioId == id, cancelacion);
        var ahora = reloj.GetUtcNow();
        if (usuario is null || usuario.LockoutEnd > ahora || desafio is null
            || desafio.EstadoEntrega != 1 || desafio.ConsumidoEn is not null
            || ahora.UtcDateTime < desafio.EmitidoEn || ahora.UtcDateTime >= desafio.EmitidoEn.AddMinutes(5)
            || ObtenerClave(desafio.VersionClaveVerificador) is not { } clave
            || !await elegibilidad.PermiteAccesoAsync(usuario, cancelacion))
            return null;

        // La hora efectiva se toma bajo el bloqueo de la cuenta, tras revalidar elegibilidad.
        ahora = reloj.GetUtcNow();
        if (ahora.UtcDateTime >= desafio.EmitidoEn.AddMinutes(5))
            return null;

        var valido = CryptographicOperations.FixedTimeEquals(desafio.VerificadorCodigo,
            Verificador(clave, id, codigo, usuario.SecurityStamp));
        string? dispositivo = null;
        if (valido)
        {
            desafio.ConsumidoEn = MilisegundoUtc(ahora);
            usuario.AccessFailedCount = 0;
            usuario.LockoutEnd = null;
            usuario.ConcurrencyStamp = Guid.NewGuid().ToString();
            auditoria.Agregar(new EventoAuditoria { AccionCodigo = 101, ActorUsuarioId = usuario.Id });
            if (recordar && !await confianza.EsPrivilegiadoAsync(usuario))
            {
                dispositivo = confianza.Crear(usuario);
                auditoria.Agregar(new EventoAuditoria { AccionCodigo = 113, ActorUsuarioId = usuario.Id });
            }
        }
        else
        {
            await RegistrarFalloAsync(usuario, 2, ahora, cancelacion);
        }

        await contexto.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return valido ? new AccesoVerificado(usuario, dispositivo) : null;
    }

    private async Task<bool> EntregarAsync(string usuarioId, Guid id, string destino, string? sello,
        string codigo, DateTime emitidoEn, string? nombre, CancellationToken cancelacion)
    {
        for (byte intento = 1; intento <= 4; intento++)
        {
            if (!await ActualizarEntregaAsync(usuarioId, id, destino, sello, emitidoEn, intento, null, cancelacion))
                return false;
            byte resultado = 1;
            try
            {
                await correo.EnviarAsync(destino, codigo, cancelacion, nombre);
            }
            catch (SmtpException) { resultado = 2; }
            catch (OperationCanceledException) when (!cancelacion.IsCancellationRequested) { resultado = 2; }

            var guardado = await ActualizarEntregaAsync(usuarioId, id, destino, sello, emitidoEn,
                intento, resultado, cancelacion);
            if (!guardado || resultado == 1)
                return guardado && resultado == 1;
            if (intento < 4)
                await Task.Delay(TimeSpan.FromSeconds(intento), cancelacion);
        }
        return false;
    }

    private async Task<bool> ActualizarEntregaAsync(string usuarioId, Guid id, string destino, string? sello,
        DateTime emitidoEn, byte intento, byte? resultado, CancellationToken cancelacion)
    {
        contexto.ChangeTracker.Clear();
        await using var transaccion = await contexto.Database.BeginTransactionAsync(cancelacion);
        var usuario = await BloquearUsuarioAsync(usuarioId, cancelacion);
        var desafio = await Desafios.SingleOrDefaultAsync(d => d.DesafioId == id, cancelacion);
        if (usuario is null || usuario.SecurityStamp != sello || usuario.Email != destino
            || desafio is null || desafio.EstadoEntrega != 0
            || !await elegibilidad.PermiteAccesoAsync(usuario, cancelacion))
            return false;

        if (resultado is null)
        {
            if (reloj.GetUtcNow().UtcDateTime >= emitidoEn.AddMinutes(5)
                || desafio.CantidadIntentosEntrega != intento - 1)
                return false;
            desafio.CantidadIntentosEntrega = intento;
        }
        else
        {
            if (desafio.CantidadIntentosEntrega != intento)
                return false;
            if (resultado == 1)
                desafio.EstadoEntrega = 1;
            else if (intento == 4)
            {
                desafio.EstadoEntrega = 2;
                auditoria.Agregar(new EventoAuditoria { AccionCodigo = 104, UsuarioAfectadoId = usuarioId });
            }
        }

        await contexto.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return true;
    }

    private Task<Usuario?> BloquearUsuarioAsync(string id, CancellationToken cancelacion) =>
        contexto.Users.FromSqlInterpolated(
            $"SELECT * FROM dbo.Usuario WITH (UPDLOCK, HOLDLOCK) WHERE UsuarioId = {id}")
            .SingleOrDefaultAsync(cancelacion);

    public async Task<IndicadorIntentosAcceso?> ConsultarIntentosDesafioAsync(Guid id, CancellationToken token)
    {
        var ahora = reloj.GetUtcNow();
        var vigenteDesde = ahora.UtcDateTime.AddMinutes(-5);
        var datos = await (from desafio in Desafios.AsNoTracking()
            join cuenta in contexto.Users.AsNoTracking() on desafio.UsuarioId equals cuenta.Id
            where desafio.DesafioId == id && desafio.EstadoEntrega == 1 && desafio.ConsumidoEn == null && cuenta.EstadoCuenta == 1
                && desafio.EmitidoEn > vigenteDesde && desafio.EmitidoEn <= ahora.UtcDateTime
            select new { cuenta.AccessFailedCount, cuenta.LockoutEnd }).SingleOrDefaultAsync(token);
        if (datos is null)
            return null;
        var vence = datos.LockoutEnd > ahora ? datos.LockoutEnd : null;
        return new(vence.HasValue ? LimiteFallos : datos.AccessFailedCount % LimiteFallos, vence, true);
    }

    private async Task RegistrarFalloAsync(Usuario? usuario, byte clase, DateTimeOffset ahora, CancellationToken token)
    {
        contexto.Add(new IntentoAccesoFallido
        {
            UsuarioId = usuario?.Id, ClaseFallo = clase, OcurridoEn = ahora.UtcDateTime
        });
        if (usuario is null)
            return;

        usuario.AccessFailedCount++;
        usuario.ConcurrencyStamp = Guid.NewGuid().ToString();
        if (usuario.AccessFailedCount % LimiteFallos == 0)
        {
            usuario.LockoutEnd = ahora + DuracionBloqueo;
            var evento = new EventoAuditoria { AccionCodigo = 103, UsuarioAfectadoId = usuario.Id };
            auditoria.Agregar(evento);
            await contexto.SaveChangesAsync(token);
            await notificaciones.AgregarAsync(new NotificacionInterna
            {
                EventoAuditoriaId = evento.EventoAuditoriaId, DestinatarioUsuarioId = usuario.Id,
                MensajeConservado = "El acceso a tu cuenta se bloqueó temporalmente durante cinco minutos por intentos fallidos. Si no reconoces esta actividad, revisa la seguridad de tu cuenta."
            }, token);
        }
    }

    private byte[]? ObtenerClave(short version)
    {
        var valor = configuracion[$"Acceso:Claves:{version}"];
        if (string.IsNullOrWhiteSpace(valor))
            return null;
        Span<byte> bytes = stackalloc byte[128];
        return Convert.TryFromBase64String(valor, bytes, out var longitud) && longitud >= 32
            ? bytes[..longitud].ToArray() : null;
    }

    private static byte[] Verificador(byte[] clave, Guid id, string codigo, string? sello) =>
        HMACSHA256.HashData(clave, Encoding.UTF8.GetBytes($"{id:N}:{codigo}:{sello}"));

    private static DateTime MilisegundoUtc(DateTimeOffset instante)
    {
        var ticks = instante.UtcTicks;
        return new DateTime(ticks - ticks % TimeSpan.TicksPerMillisecond, DateTimeKind.Utc);
    }
}


public sealed record InicioAcceso(Guid? Desafio, Usuario? Cuenta);
public sealed record AccesoVerificado(Usuario Cuenta, string? Dispositivo);
public sealed record IndicadorIntentosAcceso(int Fallos, DateTimeOffset? BloqueadoHasta, bool EsCuenta = false);
