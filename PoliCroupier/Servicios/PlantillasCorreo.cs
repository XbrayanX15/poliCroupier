using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace PoliCroupier.Servicios;

internal sealed record CorreoCompuesto(string Asunto, string Texto, string Html)
{
    public MailMessage CrearMensaje(string remitente, string destino)
    {
        var mensaje = new MailMessage(remitente, destino) { Subject = Asunto, SubjectEncoding = Encoding.UTF8 };
        mensaje.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(Texto, Encoding.UTF8, MediaTypeNames.Text.Plain));
        mensaje.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(Html, Encoding.UTF8, MediaTypeNames.Text.Html));
        return mensaje;
    }
}

internal static class PlantillasCorreo
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Mexico_City");

    public static CorreoCompuesto Acceso(string? nombre, string codigo)
    {
        if (codigo.Length != 6 || !codigo.All(char.IsAsciiDigit))
            throw new ArgumentException("El código debe contener seis dígitos.", nameof(codigo));

        return Componer("Código de acceso", "Verifica tu acceso", "ACCESO SEGURO", nombre,
            "Introduce este código en la pantalla de verificación. Tiene una vigencia de cinco minutos desde su emisión.",
            "No compartas el código. Si no solicitaste el acceso, puedes ignorar este mensaje.", null, codigo);
    }

    public static CorreoCompuesto Notificacion(short accion, DateTime fecha, string? nombre, string? url,
        bool variante = false, bool? aprobada = null)
    {
        const string consultar = "Inicia sesión en Poli Croupier para consultar los detalles.";
        var (titulo, categoria, contenido, paso) = accion switch
        {
            103 => ("Alerta de seguridad: bloqueo temporal", "SEGURIDAD",
                $"El {TimeZoneInfo.ConvertTimeFromUtc(fecha, Zona):dd/MM/yyyy HH:mm} (Ciudad de México) se alcanzó el límite de intentos fallidos. El acceso se bloqueó durante cinco minutos.",
                "Si no reconoces la actividad, protege tu correo, revisa tus dispositivos de confianza y contacta al soporte por el canal habitual. No compartas códigos de acceso."),
            109 => ("Expediente recibido", "IDENTIDAD", "Tu expediente ficticio está pendiente de revisión.", "Consulta el estado en Verificación de identidad."),
            110 => ("Identidad verificada", "IDENTIDAD", "La revisión de tu expediente ficticio fue favorable.", "Consulta el estado en Verificación de identidad."),
            111 => ("Expediente rechazado", "IDENTIDAD", "La revisión de tu expediente ficticio concluyó con un rechazo.", "Consulta la decisión en Verificación de identidad."),
            203 => ("Publicación oculta", "MODERACIÓN", "Se ocultó una publicación que te corresponde.", consultar),
            207 => ("Ganaste una subasta simulada", "SUBASTAS", "Tu oferta resultó adjudicada.", "Consulta tu operación y registra el pago simulado dentro del plazo indicado."),
            213 => ("Pago registrado en tu venta", "OPERACIÓN SIMULADA", "Se registró el pago simulado de una venta.", "Consulta la operación para confirmar el pago recibido."),
            214 => ("Envío registrado", "OPERACIÓN SIMULADA", "Se registró el envío simulado del artículo de tu operación.", "Consulta el seguimiento y confirma la recepción cuando corresponda."),
            215 => ("Recepción confirmada", "OPERACIÓN SIMULADA", "Se confirmó la recepción y la operación se completó.", "Consulta el detalle de la operación en tu actividad."),
            216 => ("Venció un plazo de la operación", "OPERACIÓN SIMULADA", "Un plazo simulado venció y el caso quedó sujeto a revisión humana.", consultar),
            218 => ("Revisión de incumplimiento concluida", "OPERACIÓN SIMULADA", "Concluyó la revisión humana del incumplimiento simulado.", consultar),
            220 when aprobada == true => ("Artículo aprobado", "REVISIÓN COMERCIAL", "Tu artículo fue aprobado en la revisión comercial.", "Consulta Mis artículos en revisión."),
            220 when aprobada == false => ("Artículo rechazado", "REVISIÓN COMERCIAL", "Tu artículo fue rechazado en la revisión comercial.", "Consulta la decisión en Mis artículos en revisión."),
            220 => ("Resultado de revisión comercial", "REVISIÓN COMERCIAL", "Ya está disponible el resultado de la revisión de tu artículo.", "Consulta Mis artículos en revisión."),
            224 => ("Pago sin confirmar", "OPERACIÓN SIMULADA", "Se registró un resultado de pago simulado sin confirmar.", consultar),
            225 => ("Envío sin confirmar", "OPERACIÓN SIMULADA", "Se registró un resultado de envío simulado sin confirmar.", consultar),
            226 => ("Entrega sin confirmar", "OPERACIÓN SIMULADA", "Se registró un resultado de entrega simulada sin confirmar.", consultar),
            227 => ("El vendedor confirmó el pago", "OPERACIÓN SIMULADA", "El vendedor confirmó tu pago simulado.", "Consulta el seguimiento del envío en tu operación."),
            228 => ("Pago confirmado por Administración", "OPERACIÓN SIMULADA", "Administración registró la confirmación simulada del pago.", "Consulta el seguimiento en tu operación."),
            301 when variante => ("Irregularidad de pago por revisar", "MODERACIÓN", "Hay un registro de irregularidad de pago simulado para revisión.", "Consulta la bandeja de Moderación."),
            301 => ("Reporte registrado", "REPORTES", "Registramos el reporte que presentaste.", "Consulta su seguimiento en Mis reportes."),
            303 when variante => ("Moderación solicita información", "MODERACIÓN", "El área de Moderación te solicita información sobre una situación en revisión.", "Consulta la solicitud desde tu cuenta."),
            303 => ("Información adicional para tu reporte", "REPORTES", "Se solicitó información adicional sobre un reporte que presentaste.", "Consulta el reporte y responde desde tu cuenta."),
            304 => ("Respuesta recibida", "MODERACIÓN", "Se recibió una respuesta a una solicitud de Moderación.", "Consulta el caso desde tu bandeja."),
            306 => ("Aviso entre responsables", "MODERACIÓN Y REPUTACIÓN", "Recibiste un aviso en tu espacio de trabajo.", "Inicia sesión para leerlo en el centro de notificaciones."),
            307 => ("Reporte resuelto", "REPORTES", "Se resolvió el reporte que presentaste.", "Consulta el resultado en Mis reportes."),
            308 => ("Reporte rechazado", "REPORTES", "Concluyó la revisión del reporte que presentaste y fue rechazado.", "Consulta la decisión en Mis reportes."),
            309 => ("Solicitud de información cerrada", "MODERACIÓN", "Se cerró la solicitud de información que estaba pendiente.", consultar),
            409 => ("Advertencia registrada", "SANCIONES", "Hay una advertencia asociada a tu cuenta.", "Consulta la medida en Mis sanciones."),
            410 => ("Suspensión temporal aplicada", "SANCIONES", "Se aplicó una suspensión temporal a tu cuenta.", "Consulta la medida en Mis sanciones."),
            411 => ("Actualización sobre una sanción", "SANCIONES", "Se aplicó una medida asociada a tu cuenta.", "Si necesitas información, utiliza el canal habitual de soporte."),
            412 => ("Sanción revocada", "SANCIONES", "Se revocó una sanción asociada a tu cuenta.", "Consulta la actualización en Mis sanciones."),
            505 => ("Controversia resuelta", "REPUTACIÓN", "Ya hay una decisión sobre tu controversia.", "Consulta su resolución en Mis controversias."),
            506 => ("Calificación oculta", "REPUTACIÓN", "Se ocultó una calificación que publicaste.", consultar),
            507 => ("Reseña oculta", "REPUTACIÓN", "Se ocultó una reseña que publicaste.", consultar),
            _ => ("Nueva notificación", "TU CUENTA", "Hay una actualización disponible en tu cuenta.", consultar)
        };
        return Componer(titulo, titulo, categoria, nombre, contenido, paso, EnlacePublico(url));
    }

    private static string? EnlacePublico(string? valor)
    {
        if (!Uri.TryCreate(valor, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || uri.IsLoopback || uri.HostNameType != UriHostNameType.Dns || !uri.Host.Contains('.')
            || uri.Host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            || uri.UserInfo.Length != 0 || uri.Query.Length != 0 || uri.Fragment.Length != 0
            || uri.AbsolutePath != "/")
            return null;
        return uri.AbsoluteUri;
    }

    private static CorreoCompuesto Componer(string asunto, string titulo, string categoria, string? nombre,
        string contenido, string paso, string? url, string? codigo = null)
    {
        static string H(string valor) => WebUtility.HtmlEncode(valor);
        var saludo = string.IsNullOrWhiteSpace(nombre) ? "Hola:" : $"Hola, {nombre.Trim()}:";
        var altCodigo = codigo is null ? "" : $"Código: {codigo}\n\n";
        var celdas = codigo is null ? "" : string.Concat(codigo.Select(digito =>
            $"<td width=\"16%\" align=\"center\" bgcolor=\"#E5F0F0\" style=\"border:2px solid #ffffff;border-radius:8px;padding:12px 0;color:#152B30;font:bold 24px Arial,sans-serif\">{digito}</td>"));
        var bloqueCodigo = codigo is null ? "" :
            $"<table role=\"presentation\" width=\"100%\" cellspacing=\"0\" cellpadding=\"0\" style=\"margin:0 0 20px\"><tr>{celdas}</tr></table>";
        var boton = url is null ? "" :
            $"<p style=\"margin:24px 0 0\"><a href=\"{H(url)}\" style=\"display:inline-block;background:#087B83;border-radius:8px;padding:12px 22px;color:#ffffff;font-weight:bold;text-decoration:none\">Abrir Poli Croupier</a></p>";
        var icono = categoria switch
        {
            "ACCESO SEGURO" or "AVISO DE ACCESO" => "✉",
            "SEGURIDAD" or "SANCIONES" => "!",
            "IDENTIDAD" or "REVISIÓN COMERCIAL" => "✓",
            "REPUTACIÓN" => "☆",
            "OPERACIÓN SIMULADA" or "SUBASTAS" => "↔",
            _ => "◆"
        };
        var html = $$"""
            <!doctype html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>{{H(titulo)}}</title></head>
            <body style="margin:0;background:#F8FCFC;color:#353535;font:16px/1.5 Arial,sans-serif">
              <table role="presentation" width="100%" cellspacing="0" cellpadding="0" bgcolor="#F8FCFC"><tr><td align="center" style="padding:24px 12px">
                <!--[if mso]><table role="presentation" width="600" align="center"><tr><td><![endif]-->
                <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:600px;border:1px solid #D8D8D8;border-radius:14px;background:#ffffff">
                  <tr><td bgcolor="#E5F0F0" style="padding:22px 24px;border-radius:14px 14px 0 0;border-top:4px solid #087B83">
                    <strong style="font: bold 28px Arial,sans-serif;color:#152B30;letter-spacing:-1px">poli<span style="color:#087B83">.</span>croupier<span style="color:#087B83">.</span></strong>
                  </td></tr>
                  <tr><td style="padding:24px;font:16px/1.5 Arial,sans-serif;color:#353535">
                    <div style="color:#254D60;font-size:13px;font-weight:bold;letter-spacing:1px"><span aria-hidden="true">{{H(icono)}}</span>&nbsp; {{H(categoria)}}</div>
                    <h1 style="font: bold 27px/1.2 Arial,sans-serif;color:#152B30;margin:8px 0 18px">{{H(titulo)}}</h1>
                    <p style="margin:0 0 10px">{{H(saludo)}}</p>
                    <p style="margin:0 0 18px">{{H(contenido)}}</p>
                    {{bloqueCodigo}}
                    <table role="presentation" width="100%" cellspacing="0" cellpadding="0"><tr><td bgcolor="#E5F0F0" style="padding:13px 15px;border-left:3px solid #087B83;color:#254D60;font:15px/1.5 Arial,sans-serif">{{H(paso)}}</td></tr></table>
                    {{boton}}
                  </td></tr>
                  <tr><td style="border-top:1px solid #D8D8D8;padding:14px 24px;color:#666666;font:13px Arial,sans-serif">Notificación automática de Poli Croupier.</td></tr>
                </table>
                <!--[if mso]></td></tr></table><![endif]-->
              </td></tr></table>
            </body></html>
            """;
        var texto = $"Poli Croupier\n{titulo}\n\n{saludo}\n\n{contenido}\n\n{altCodigo}{paso}";
        if (url is not null)
            texto += $"\n\nAbrir Poli Croupier: {url}";
        return new($"Poli Croupier · {asunto}", texto, html);
    }
}
