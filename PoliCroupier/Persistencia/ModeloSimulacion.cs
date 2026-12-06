using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarSimulacion(ModelBuilder modelo)
    {
        ConfigurarOperacionSimulada(modelo);
        ConfigurarParticipacionOperacion(modelo);
        ConfigurarPublicacionSimulada(modelo);
    }

    private static void ConfigurarOperacionSimulada(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<OperacionSimulada>();
        configuracion.ToTable("OperacionSimulada", tabla =>
        {
            tabla.HasCheckConstraint("CK_OperacionSimulada_TipoPermitido",
                "[TipoOperacion] IN (1, 2, 3)");
            tabla.HasCheckConstraint("CK_OperacionSimulada_EstadoPermitido",
                "[EstadoOperacion] IN (1, 2)");
            tabla.HasCheckConstraint("CK_OperacionSimulada_IdentificadorValido",
                "DATALENGTH(TRIM([IdentificadorOperacion])) > 0 AND DATALENGTH([IdentificadorOperacion]) = DATALENGTH(TRIM([IdentificadorOperacion]))");
        });
        configuracion.HasKey("OperacionId").HasName("PK_OperacionSimulada");
        configuracion.Property(entidad => entidad.OperacionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.IdentificadorOperacion)
            .HasMaxLength(64)
            .UseCollation("Latin1_General_100_CI_AS");
        configuracion.Property(entidad => entidad.DescripcionSimulacion)
            .HasMaxLength(1000);
        configuracion.HasIndex(["IdentificadorOperacion"], "UX_OperacionSimulada_IdentificadorOperacion")
            .IsUnique();
    }

    private static void ConfigurarParticipacionOperacion(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<ParticipacionOperacion>();
        configuracion.ToTable("ParticipacionOperacion", tabla =>
        {
            tabla.HasCheckConstraint("CK_ParticipacionOperacion_FuncionPermitida",
                "[FuncionParticipante] IN (1, 2, 3, 4)");
        });
        configuracion.HasKey("OperacionId", "UsuarioId").HasName("PK_ParticipacionOperacion");
        configuracion.Property(entidad => entidad.UsuarioId)
            .HasMaxLength(128);
        configuracion.HasOne<OperacionSimulada>().WithMany()
            .HasForeignKey("OperacionId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_ParticipacionOperacion_OperacionSimulada_OperacionId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_ParticipacionOperacion_Usuario_UsuarioId");
        configuracion.HasIndex(["OperacionId", "FuncionParticipante"], "UX_ParticipacionOperacion_OperacionId_FuncionParticipante")
            .IsUnique();
        configuracion.HasIndex(["UsuarioId", "OperacionId"], "IX_ParticipacionOperacion_UsuarioId_OperacionId");
    }

    private static void ConfigurarPublicacionSimulada(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<PublicacionSimulada>();
        configuracion.ToTable("PublicacionSimulada", tabla =>
        {
            tabla.HasCheckConstraint("CK_PublicacionSimulada_VisibilidadPermitida",
                "[EstadoVisibilidad] IN (1, 2)");
        });
        configuracion.HasKey("PublicacionId").HasName("PK_PublicacionSimulada");
        configuracion.Property(entidad => entidad.PublicacionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.AutorUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.Titulo)
            .HasMaxLength(150);
        configuracion.Property(entidad => entidad.Descripcion)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.EstadoVisibilidad)
            .HasDefaultValue((byte)1, "DF_PublicacionSimulada_EstadoVisibilidad");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("AutorUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PublicacionSimulada_Usuario_AutorUsuarioId");
        configuracion.HasIndex(["AutorUsuarioId"], "IX_PublicacionSimulada_AutorUsuarioId");
    }
}
