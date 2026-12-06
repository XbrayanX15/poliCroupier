using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed class RegistroAuditoria(ContextoPoliCroupier contexto, TimeProvider reloj)
{
    // El llamador confirma el evento junto con la operación que lo originó.
    public void Agregar(EventoAuditoria evento)
    {
        evento.OcurridoEn = reloj.GetUtcNow().UtcDateTime;
        contexto.Add(evento);
    }
}
