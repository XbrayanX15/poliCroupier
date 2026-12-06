using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarAcceso(ModelBuilder modelo)
    {
        ConfigurarDesafioAcceso(modelo);
        ConfigurarIntentoAccesoFallido(modelo);
    }

    private static void ConfigurarDesafioAcceso(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<DesafioAcceso>();
        configuracion.ToTable("DesafioAcceso", tabla =>
        {
            tabla.HasCheckConstraint("CK_DesafioAcceso_VersionClavePositiva",
                "[VersionClaveVerificador] > 0");
            tabla.HasCheckConstraint("CK_DesafioAcceso_EntregaValida",
                "[EstadoEntrega] IN (0, 1, 2) AND [CantidadIntentosEntrega] <= 4 AND ([EstadoEntrega] <> 1 OR [CantidadIntentosEntrega] > 0)");
            tabla.HasCheckConstraint("CK_DesafioAcceso_ConsumoValido",
                "[ConsumidoEn] IS NULL OR ([EstadoEntrega] = 1 AND [ConsumidoEn] >= [EmitidoEn] AND [ConsumidoEn] < DATEADD(minute, 5, [EmitidoEn]))");
        });
        configuracion.HasKey("UsuarioId").HasName("PK_DesafioAcceso");
        configuracion.Property(entidad => entidad.UsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.EmitidoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.VerificadorCodigo)
            .HasColumnType("binary(32)");
        configuracion.Property(entidad => entidad.EstadoEntrega)
            .HasDefaultValue((byte)0, "DF_DesafioAcceso_EstadoEntrega");
        configuracion.Property(entidad => entidad.CantidadIntentosEntrega)
            .HasDefaultValue((byte)0, "DF_DesafioAcceso_CantidadIntentosEntrega");
        configuracion.Property(entidad => entidad.ConsumidoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Usuario>().WithOne()
            .HasForeignKey<DesafioAcceso>("UsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_DesafioAcceso_Usuario_UsuarioId");
        configuracion.HasIndex(["DesafioId"], "UX_DesafioAcceso_DesafioId")
            .IsUnique();
    }

    private static void ConfigurarIntentoAccesoFallido(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<IntentoAccesoFallido>();
        configuracion.ToTable("IntentoAccesoFallido", tabla =>
        {
            tabla.HasCheckConstraint("CK_IntentoAccesoFallido_ClaseValida",
                "[ClaseFallo] IN (1, 2) AND ([ClaseFallo] <> 2 OR [UsuarioId] IS NOT NULL)");
        });
        configuracion.HasKey("IntentoId").HasName("PK_IntentoAccesoFallido");
        configuracion.Property(entidad => entidad.IntentoId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.UsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.OcurridoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_IntentoAccesoFallido_Usuario_UsuarioId");
        configuracion.HasIndex(["UsuarioId", "OcurridoEn"], "IX_IntentoAccesoFallido_UsuarioId_OcurridoEn");
    }
}
