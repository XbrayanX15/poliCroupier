using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier(
    DbContextOptions<ContextoPoliCroupier> opciones) : IdentityDbContext<Usuario, Rol, string>(opciones)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder convenciones)
    {
        base.ConfigureConventions(convenciones);
        convenciones.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        base.OnModelCreating(modelo);
        modelo.HasDefaultSchema("dbo");

        ConfigurarIdentidad(modelo);
        ConfigurarAcceso(modelo);
        ConfigurarSimulacion(modelo);
        ConfigurarModeracion(modelo);
        ConfigurarSanciones(modelo);
        ConfigurarReputacion(modelo);
        ConfigurarAuditoria(modelo);
        ConfigurarComercio(modelo);
        ConfigurarAlcanceAcademico(modelo);
    }
}
