namespace PoliCroupier.Servicios;

public sealed record EvidenciaGuardada(string Clave, byte Formato, int Tamano);

public sealed class RepositorioEvidencia(IConfiguration configuracion)
{
    private string Raiz => configuracion["Evidencias:Directorio"] ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PoliCroupier", "Evidencias");

    public async Task<LoteEvidencia> GuardarAsync(IReadOnlyList<IFormFile>? archivos, CancellationToken token)
    {
        if (archivos?.Count > 3)
            throw new InvalidDataException("Se permiten hasta tres archivos por envío.");
        var lote = new LoteEvidencia(this);
        try
        {
            foreach (var archivo in archivos ?? [])
            {
                if (archivo.Length is < 1 or > 5_000_000)
                    throw new InvalidDataException("Cada archivo debe pesar entre 1 y 5,000,000 bytes.");
                using var entrada = archivo.OpenReadStream();
                var firma = new byte[8];
                var leidos = await entrada.ReadAtLeastAsync(firma, firma.Length, false, token);
                var formato = Identificar(firma.AsSpan(0, leidos), Path.GetExtension(archivo.FileName));
                Directory.CreateDirectory(Raiz);
                var clave = Guid.NewGuid().ToString("N");
                await using var destino = new FileStream(Ruta(clave), FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, 81920, FileOptions.Asynchronous);
                lote.Agregar(new EvidenciaGuardada(clave, formato, (int)archivo.Length));
                await destino.WriteAsync(firma.AsMemory(0, leidos), token);
                await entrada.CopyToAsync(destino, token);
                if (destino.Length != archivo.Length)
                    throw new InvalidDataException("No se pudo comprobar el tamaño del archivo.");
            }
            return lote;
        }
        catch
        {
            lote.Dispose();
            throw;
        }
    }

    public Stream Abrir(string clave) => new FileStream(Ruta(clave), FileMode.Open, FileAccess.Read, FileShare.Read);

    private string Ruta(string clave) => Guid.TryParseExact(clave, "N", out var id)
        ? Path.Combine(Raiz, id.ToString("N"))
        : throw new InvalidDataException("Referencia de evidencia inválida.");

    private static byte Identificar(ReadOnlySpan<byte> firma, string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" when firma.StartsWith(new byte[] { 255, 216, 255 }) => 1,
            ".png" when firma.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) => 2,
            ".pdf" when firma.StartsWith("%PDF-"u8) => 3,
            _ => throw new InvalidDataException("Se aceptan archivos JPG, PNG o PDF con firma compatible.")
        };
    }

    public sealed class LoteEvidencia(RepositorioEvidencia repositorio) : IDisposable
    {
        private readonly List<EvidenciaGuardada> archivos = [];
        private bool confirmado;
        public IReadOnlyList<EvidenciaGuardada> Archivos => archivos;
        internal void Agregar(EvidenciaGuardada archivo) => archivos.Add(archivo);
        public void Conservar() => confirmado = true;
        public void Dispose()
        {
            if (!confirmado)
                foreach (var archivo in archivos)
                    File.Delete(repositorio.Ruta(archivo.Clave));
        }
    }
}
