namespace PoliCroupier.Servicios;

public sealed class ProcesadorSubastas(IServiceScopeFactory alcances, ILogger<ProcesadorSubastas> registro) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        using var reloj = new PeriodicTimer(TimeSpan.FromSeconds(15));
        while (await reloj.WaitForNextTickAsync(token))
        {
            try
            {
                await using var alcance = alcances.CreateAsyncScope();
                await alcance.ServiceProvider.GetRequiredService<ComercioSimulado>().CerrarVencidasAsync(token);
            }
            catch (Exception error) when (!token.IsCancellationRequested)
            {
                registro.LogError(error, "No se pudo cerrar el lote de subastas.");
            }
        }
    }
}
