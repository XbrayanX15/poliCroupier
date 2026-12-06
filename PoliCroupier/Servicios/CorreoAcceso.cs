using System.Net;
using System.Net.Mail;

namespace PoliCroupier.Servicios;

public sealed class CorreoAcceso(IConfiguration configuracion)
{
    public bool Disponible => !string.IsNullOrWhiteSpace(configuracion["Gmail:Correo"])
        && !string.IsNullOrWhiteSpace(configuracion["Gmail:ContrasenaAplicacion"]);

    public Task EnviarAsync(string destino, string codigo, CancellationToken cancelacion, string? nombre = null) =>
        EnviarMensajeAsync(destino, PlantillasCorreo.Acceso(nombre, codigo), TimeSpan.FromSeconds(15), cancelacion);

    internal Task EnviarNotificacionAsync(string destino, short accion, DateTime fecha, string? nombre,
        bool variante, bool? aprobada, TimeSpan tiempo, CancellationToken cancelacion) =>
        EnviarMensajeAsync(destino, PlantillasCorreo.Notificacion(accion, fecha, nombre,
            configuracion["Correo:UrlPublica"], variante, aprobada), tiempo, cancelacion);

    private async Task EnviarMensajeAsync(string destino, CorreoCompuesto contenido, TimeSpan tiempo, CancellationToken cancelacion)
    {
        var remitente = configuracion["Gmail:Correo"]!;
        using var cliente = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(remitente, configuracion["Gmail:ContrasenaAplicacion"])
        };
        using var mensaje = contenido.CrearMensaje(remitente, destino);
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelacion);
        limite.CancelAfter(tiempo);
        await cliente.SendMailAsync(mensaje, limite.Token);
    }
}

