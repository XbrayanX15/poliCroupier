using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;
using PoliCroupier.Persistencia;

namespace PoliCroupier.Servicios;

public sealed class RegistroNotificaciones(ContextoPoliCroupier contexto, TimeProvider reloj)
{
    public async Task AgregarAsync(NotificacionInterna aviso, CancellationToken token)
    {
        var correo = await contexto.Users.Where(u => u.Id == aviso.DestinatarioUsuarioId)
            .Select(u => u.Email).SingleAsync(token);
        contexto.Add(aviso);
        await contexto.SaveChangesAsync(token);
        if (!string.IsNullOrWhiteSpace(correo) && !correo.EndsWith(".invalid", StringComparison.OrdinalIgnoreCase))
            contexto.Add(new EntregaCorreo { NotificacionId = aviso.NotificacionId,
                CorreoDestino = correo, ProgramadaEn = reloj.GetUtcNow().UtcDateTime });
    }
}
