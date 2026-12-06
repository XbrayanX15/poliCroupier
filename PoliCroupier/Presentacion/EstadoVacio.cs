namespace PoliCroupier.Presentacion;

public sealed record EstadoVacio(string Icono, string Titulo, string Descripcion,
    string? Controlador = null, string? Accion = null, string? Etiqueta = null, byte? Modalidad = null);
