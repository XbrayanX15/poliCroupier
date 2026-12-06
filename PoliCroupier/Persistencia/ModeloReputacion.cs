using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarReputacion(ModelBuilder modelo)
    {
        ConfigurarCalificacion(modelo);
        ConfigurarResena(modelo);
        ConfigurarRespuestaResena(modelo);
        ConfigurarControversia(modelo);
        ConfigurarEvidenciaControversia(modelo);
    }

    private static void ConfigurarCalificacion(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<Calificacion>();
        configuracion.ToTable("Calificacion", tabla =>
        {
            tabla.HasCheckConstraint("CK_Calificacion_EstrellasPermitidas",
                "[Estrellas] BETWEEN 1 AND 5");
            tabla.HasCheckConstraint("CK_Calificacion_ContrapartesDistintas",
                "[EvaluadorUsuarioId] <> [EvaluadoUsuarioId]");
            tabla.HasCheckConstraint("CK_Calificacion_OcultamientoCoherente",
                "[OcultadaEn] IS NULL OR [OcultadaEn] >= [PublicadaEn]");
        });
        configuracion.HasKey("CalificacionId").HasName("PK_Calificacion");
        configuracion.Property(entidad => entidad.CalificacionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.EvaluadorUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.EvaluadoUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.PublicadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.OcultadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<ParticipacionOperacion>().WithMany()
            .HasForeignKey("OperacionId", "EvaluadorUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadorUsuarioId");
        configuracion.HasOne<ParticipacionOperacion>().WithMany()
            .HasForeignKey("OperacionId", "EvaluadoUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Calificacion_ParticipacionOperacion_OperacionId_EvaluadoUsuarioId");
        configuracion.HasIndex(["OperacionId", "EvaluadorUsuarioId"], "UX_Calificacion_OperacionId_EvaluadorUsuarioId")
            .IsUnique();
        configuracion.HasIndex(["EvaluadoUsuarioId"], "IX_Calificacion_Evaluado_Visible")
            .HasFilter("[OcultadaEn] IS NULL")
            .IncludeProperties("Estrellas", "OcultadaEn");
    }

    private static void ConfigurarResena(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<Resena>();
        configuracion.ToTable("Resena");
        configuracion.HasKey("ResenaId").HasName("PK_Resena");
        configuracion.Property(entidad => entidad.ResenaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.TextoResena)
            .HasMaxLength(1000);
        configuracion.Property(entidad => entidad.OcultadaIndependientementeEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Calificacion>().WithOne()
            .HasForeignKey<Resena>("CalificacionId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Resena_Calificacion_CalificacionId");
        configuracion.HasIndex(["CalificacionId"], "UX_Resena_CalificacionId")
            .IsUnique();
    }

    private static void ConfigurarRespuestaResena(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<RespuestaResena>();
        configuracion.ToTable("RespuestaResena");
        configuracion.HasKey("ResenaId").HasName("PK_RespuestaResena");
        configuracion.Property(entidad => entidad.ResenaId).ValueGeneratedNever();
        configuracion.Property(entidad => entidad.TextoRespuesta)
            .HasMaxLength(1000);
        configuracion.Property(entidad => entidad.PublicadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Resena>().WithOne()
            .HasForeignKey<RespuestaResena>("ResenaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_RespuestaResena_Resena_ResenaId");
    }

    private static void ConfigurarControversia(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<Controversia>();
        configuracion.ToTable("Controversia", tabla =>
        {
            tabla.HasCheckConstraint("CK_Controversia_ResolucionCompleta",
                "([Decision] IS NULL AND [JustificacionResolucion] IS NULL AND [GestorResolutorUsuarioId] IS NULL AND [ResueltaEn] IS NULL) OR ([Decision] IS NOT NULL AND [Decision] IN (1, 2) AND [JustificacionResolucion] IS NOT NULL AND [GestorResolutorUsuarioId] IS NOT NULL AND [ResueltaEn] IS NOT NULL AND [ResueltaEn] >= [PresentadaEn])");
        });
        configuracion.HasKey("ControversiaId").HasName("PK_Controversia");
        configuracion.Property(entidad => entidad.ControversiaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.MotivoInconformidad)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.PresentadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.JustificacionResolucion)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.GestorResolutorUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.ResueltaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Calificacion>().WithOne()
            .HasForeignKey<Controversia>("CalificacionId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Controversia_Calificacion_CalificacionId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("GestorResolutorUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Controversia_Usuario_GestorResolutorUsuarioId");
        configuracion.HasIndex(["CalificacionId"], "UX_Controversia_CalificacionId")
            .IsUnique();
        configuracion.HasIndex(["PresentadaEn"], "IX_Controversia_Pendiente_PresentadaEn")
            .HasFilter("[Decision] IS NULL");
    }

    private static void ConfigurarEvidenciaControversia(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<EvidenciaControversia>();
        configuracion.ToTable("EvidenciaControversia", tabla =>
        {
            tabla.HasCheckConstraint("CK_EvidenciaControversia_PosicionPermitida",
                "[PosicionEvidencia] BETWEEN 1 AND 3");
            tabla.HasCheckConstraint("CK_EvidenciaControversia_FormatoPermitido",
                "[FormatoValidado] IN (1, 2, 3)");
            tabla.HasCheckConstraint("CK_EvidenciaControversia_TamanoPermitido",
                "[TamanoArchivo] BETWEEN 1 AND 5000000");
        });
        configuracion.HasKey("ControversiaId", "PosicionEvidencia").HasName("PK_EvidenciaControversia");
        configuracion.Property(entidad => entidad.UbicacionProtegida)
            .HasMaxLength(256);
        configuracion.HasOne<Controversia>().WithMany()
            .HasForeignKey("ControversiaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EvidenciaControversia_Controversia_ControversiaId");
        configuracion.HasIndex(["UbicacionProtegida"], "UX_EvidenciaControversia_UbicacionProtegida")
            .IsUnique();
    }
}
