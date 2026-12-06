using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

internal sealed class ProteccionAuditoria : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData datos, InterceptionResult<int> resultado)
    {
        Validar(datos.Context);
        return resultado;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData datos, InterceptionResult<int> resultado,
        CancellationToken cancelacion = default)
        => ValueTask.FromResult(SavingChanges(datos, resultado));

    private static void Validar(DbContext? contexto)
    {
        if (contexto?.ChangeTracker.Entries().Any(entrada =>
            entrada.Entity is (EventoAuditoria or DetalleCambioAuditoria)
            && entrada.State is (EntityState.Modified or EntityState.Deleted)) == true)
        {
            throw new InvalidOperationException("Los registros de auditoría son de solo inserción.");
        }
    }
}
