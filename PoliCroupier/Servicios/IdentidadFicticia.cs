using PoliCroupier.Dominio;

namespace PoliCroupier.Servicios;

public sealed class IdentidadFicticia(TimeProvider reloj, IConfiguration? configuracion = null)
{
    private static readonly TimeZoneInfo Mexico = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");
    private string Raiz => configuracion?["Identidad:Directorio"] is { Length: > 0 } configurado
        ? Path.GetFullPath(configurado)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PoliCroupier", "IdentidadPrivada");

    public bool MayorDeEdad(DateOnly fecha) => fecha.Year >= 1900 &&
        fecha <= DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(reloj.GetUtcNow(), Mexico).DateTime).AddYears(-18);

    public DateTime Ahora => reloj.GetUtcNow().UtcDateTime;

    public static byte[] Plantilla(byte tipo) => System.Text.Encoding.UTF8.GetBytes(tipo switch
    {
        1 => "POLI-COUPIER-DEMO/1\nIDENTIFICACION FICTICIA\nSIN VALIDEZ OFICIAL\n",
        2 => "POLI-COUPIER-DEMO/1\nCOMPROBANTE DOMICILIO FICTICIO\nSIN VALIDEZ OFICIAL\n",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo))
    });

    public static async Task<bool> ValidarPlantillasAsync(IFormFile? identificacion, IFormFile? comprobante, CancellationToken token)
    {
        if (identificacion is null && comprobante is null)
            return true;
        return identificacion is not null && comprobante is not null
            && await CoincideAsync(identificacion, 1, token) && await CoincideAsync(comprobante, 2, token);
    }

    private static async Task<bool> CoincideAsync(IFormFile archivo, byte tipo, CancellationToken token)
    {
        var plantilla = Plantilla(tipo);
        if (archivo.Length != plantilla.Length
            || !string.Equals(Path.GetExtension(archivo.FileName), ".txt", StringComparison.OrdinalIgnoreCase))
            return false;
        using var entrada = archivo.OpenReadStream();
        var contenido = new byte[plantilla.Length];
        var leidos = await entrada.ReadAtLeastAsync(contenido, contenido.Length, false, token);
        return leidos == contenido.Length && entrada.ReadByte() == -1 && contenido.AsSpan().SequenceEqual(plantilla);
    }

    public async Task<DocumentoIdentidad> GenerarAsync(int expediente, byte tipo, CancellationToken token)
    {
        var clave = Guid.NewGuid().ToString("N");
        var nombre = tipo == 1 ? "IDENTIFICACION FICTICIA" : "COMPROBANTE DE DOMICILIO FICTICIO";
        Directory.CreateDirectory(Raiz);
        var contenido = $"POLI CROUPIER / DOCUMENTO EXCLUSIVAMENTE DE DEMOSTRACION\n{nombre}\nExpediente simulado {expediente}\nSin validez oficial. Sin datos personales reales.\n";
        await File.WriteAllTextAsync(Ruta(clave), contenido, token);
        return new DocumentoIdentidad { ExpedienteIdentidadId = expediente, Tipo = tipo, ClavePrivada = clave };
    }

    public Stream Abrir(string clave) => File.OpenRead(Ruta(clave));
    private string Ruta(string clave) => Guid.TryParseExact(clave, "N", out var id)
        ? Path.Combine(Raiz, id.ToString("N") + ".txt") : throw new InvalidDataException("Referencia inválida.");
}
