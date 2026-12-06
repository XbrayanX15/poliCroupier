using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarAuditoria(ModelBuilder modelo)
    {
        ConfigurarEventoAuditoria(modelo);
        ConfigurarDetalleCambioAuditoria(modelo);
        ConfigurarNotificacionInterna(modelo);
        ConfigurarEntregaCorreo(modelo);
        ConfigurarIntentoEntregaCorreo(modelo);
    }

    private static void ConfigurarEventoAuditoria(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<EventoAuditoria>();
        configuracion.ToTable("EventoAuditoria", tabla =>
        {
            tabla.HasCheckConstraint("CK_EventoAuditoria_ReferenciasPorAccion", CatalogoAuditoria.RestriccionReferencias);
        });
        configuracion.HasKey("EventoAuditoriaId").HasName("PK_EventoAuditoria");
        configuracion.Property(entidad => entidad.EventoAuditoriaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.OcurridoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.ActorUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.JustificacionHistorica)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.UsuarioAfectadoId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.RolContextoId)
            .HasMaxLength(128);
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("ActorUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Usuario_ActorUsuarioId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioAfectadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Usuario_UsuarioAfectadoId");
        configuracion.HasOne<Rol>().WithMany()
            .HasForeignKey("RolContextoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Rol_RolContextoId");
        configuracion.HasOne<OperacionSimulada>().WithMany()
            .HasForeignKey("OperacionAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_OperacionSimulada_OperacionAfectadaId");
        configuracion.HasOne<PublicacionSimulada>().WithMany()
            .HasForeignKey("PublicacionAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_PublicacionSimulada_PublicacionAfectadaId");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteAfectadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Reporte_ReporteAfectadoId");
        configuracion.HasOne<IntercambioInformacionReporte>().WithMany()
            .HasForeignKey("ReporteAfectadoId", "NumeroIntercambioContexto")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_IntercambioInformacionReporte_ReporteAfectadoId_NumeroIntercambioContexto");
        configuracion.HasOne<ObservacionReporte>().WithMany()
            .HasForeignKey("ObservacionAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_ObservacionReporte_ObservacionAfectadaId");
        configuracion.HasOne<AvisoEntreResponsables>().WithMany()
            .HasForeignKey("AvisoAfectadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_AvisoEntreResponsables_AvisoAfectadoId");
        configuracion.HasOne<NivelGravedad>().WithMany()
            .HasForeignKey("NivelGravedadAfectadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_NivelGravedad_NivelGravedadAfectadoId");
        configuracion.HasOne<ReglaPoliticaSancion>().WithMany()
            .HasForeignKey("ReglaPoliticaAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_ReglaPoliticaSancion_ReglaPoliticaAfectadaId");
        configuracion.HasOne<PropuestaSancion>().WithMany()
            .HasForeignKey("PropuestaAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_PropuestaSancion_PropuestaAfectadaId");
        configuracion.HasOne<SancionAplicada>().WithMany()
            .HasForeignKey("SancionAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_SancionAplicada_SancionAfectadaId");
        configuracion.HasOne<Calificacion>().WithMany()
            .HasForeignKey("CalificacionAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Calificacion_CalificacionAfectadaId");
        configuracion.HasOne<Resena>().WithMany()
            .HasForeignKey("ResenaAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Resena_ResenaAfectadaId");
        configuracion.HasOne<RespuestaResena>().WithMany()
            .HasForeignKey("RespuestaResenaAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_RespuestaResena_RespuestaResenaAfectadaId");
        configuracion.HasOne<Controversia>().WithMany()
            .HasForeignKey("ControversiaAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Controversia_ControversiaAfectadaId");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteOrigenId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Reporte_ReporteOrigenId");
        configuracion.HasOne<Controversia>().WithMany()
            .HasForeignKey("ControversiaOrigenId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_Controversia_ControversiaOrigenId");
        configuracion.HasOne<EntregaCorreo>().WithMany()
            .HasForeignKey("EntregaCorreoAfectadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EventoAuditoria_EntregaCorreo_EntregaCorreoAfectadaId");
        configuracion.HasIndex(["OcurridoEn", "EventoAuditoriaId"], "IX_EventoAuditoria_OcurridoEn_EventoAuditoriaId");
        configuracion.HasIndex(["AccionCodigo", "OcurridoEn"], "IX_EventoAuditoria_AccionCodigo_OcurridoEn");
        configuracion.HasIndex(["ActorUsuarioId", "OcurridoEn"], "IX_EventoAuditoria_ActorUsuarioId_OcurridoEn");
        configuracion.HasIndex(["UsuarioAfectadoId", "OcurridoEn"], "IX_EventoAuditoria_UsuarioAfectadoId_OcurridoEn");
        configuracion.HasIndex(["ReporteAfectadoId", "OcurridoEn"], "IX_EventoAuditoria_ReporteAfectadoId_OcurridoEn")
            .HasFilter("[ReporteAfectadoId] IS NOT NULL");
        configuracion.HasIndex(["ReporteOrigenId", "OcurridoEn"], "IX_EventoAuditoria_ReporteOrigenId_OcurridoEn")
            .HasFilter("[ReporteOrigenId] IS NOT NULL");
        configuracion.HasIndex(["SancionAfectadaId", "OcurridoEn"], "IX_EventoAuditoria_SancionAfectadaId_OcurridoEn")
            .HasFilter("[SancionAfectadaId] IS NOT NULL");
        configuracion.HasIndex(["ControversiaAfectadaId", "OcurridoEn"], "IX_EventoAuditoria_ControversiaAfectadaId_OcurridoEn")
            .HasFilter("[ControversiaAfectadaId] IS NOT NULL");
        configuracion.HasIndex(["AvisoAfectadoId"], "UX_EventoAuditoria_EmisionAviso")
            .IsUnique()
            .HasFilter("[AccionCodigo] = 306");
        configuracion.HasIndex(["EntregaCorreoAfectadaId"], "UX_EventoAuditoria_EntregaTerminal")
            .IsUnique()
            .HasFilter("[AccionCodigo] IN (601, 602)");
    }

    private static void ConfigurarDetalleCambioAuditoria(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<DetalleCambioAuditoria>();
        configuracion.ToTable("DetalleCambioAuditoria", tabla =>
        {
            tabla.HasCheckConstraint("CK_DetalleCambioAuditoria_CampoPermitido",
                "[CampoCodigo] IN (101, 102, 103, 104, 105, 106, 201, 301, 302, 303, 304, 305, 306, 401, 402, 403, 404, 405, 406, 407, 408, 409, 410, 411, 412, 501, 502, 503, 504, 505)");
            tabla.HasCheckConstraint("CK_DetalleCambioAuditoria_ValorPresente",
                "[ValorAnterior] IS NOT NULL OR [ValorNuevo] IS NOT NULL");
        });
        configuracion.HasKey("EventoAuditoriaId", "CampoCodigo").HasName("PK_DetalleCambioAuditoria");
        configuracion.Property(entidad => entidad.ValorAnterior)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.ValorNuevo)
            .HasMaxLength(2000);
        configuracion.HasOne<EventoAuditoria>().WithMany()
            .HasForeignKey("EventoAuditoriaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_DetalleCambioAuditoria_EventoAuditoria_EventoAuditoriaId");
    }

    private static void ConfigurarNotificacionInterna(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<NotificacionInterna>();
        configuracion.ToTable("NotificacionInterna");
        configuracion.HasKey("NotificacionId").HasName("PK_NotificacionInterna");
        configuracion.Property(entidad => entidad.NotificacionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.FechaLectura).HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.DestinatarioUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.MensajeConservado)
            .HasMaxLength(2000);
        configuracion.HasOne<EventoAuditoria>().WithMany()
            .HasForeignKey("EventoAuditoriaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_NotificacionInterna_EventoAuditoria_EventoAuditoriaId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("DestinatarioUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_NotificacionInterna_Usuario_DestinatarioUsuarioId");
        configuracion.HasIndex(["EventoAuditoriaId", "DestinatarioUsuarioId"], "UX_NotificacionInterna_Evento_Destinatario")
            .IsUnique();
        configuracion.HasIndex(["DestinatarioUsuarioId", "EventoAuditoriaId"], "IX_NotificacionInterna_Destinatario_Evento");
    }

    private static void ConfigurarEntregaCorreo(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<EntregaCorreo>();
        configuracion.ToTable("EntregaCorreo");
        configuracion.HasKey("NotificacionId").HasName("PK_EntregaCorreo");
        configuracion.Property(entidad => entidad.NotificacionId).ValueGeneratedNever();
        configuracion.Property(entidad => entidad.CorreoDestino)
            .HasMaxLength(256);
        configuracion.Property(entidad => entidad.ProgramadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<NotificacionInterna>().WithOne()
            .HasForeignKey<EntregaCorreo>("NotificacionId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EntregaCorreo_NotificacionInterna_NotificacionId");
        configuracion.HasIndex(["ProgramadaEn", "NotificacionId"], "IX_EntregaCorreo_ProgramadaEn_NotificacionId");
    }

    private static void ConfigurarIntentoEntregaCorreo(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<IntentoEntregaCorreo>();
        configuracion.ToTable("IntentoEntregaCorreo", tabla =>
        {
            tabla.HasCheckConstraint("CK_IntentoEntregaCorreo_NumeroPermitido",
                "[NumeroIntento] BETWEEN 1 AND 4");
            tabla.HasCheckConstraint("CK_IntentoEntregaCorreo_ResultadoCoherente",
                "([Resultado] IS NULL AND [FinalizadoEn] IS NULL AND [MotivoFallo] IS NULL) OR ([Resultado] IS NOT NULL AND [FinalizadoEn] IS NOT NULL AND [FinalizadoEn] >= [IniciadoEn] AND (([Resultado] = 1 AND [MotivoFallo] IS NULL) OR ([Resultado] IN (2, 3) AND [MotivoFallo] IS NOT NULL)))");
        });
        configuracion.HasKey("NotificacionId", "NumeroIntento").HasName("PK_IntentoEntregaCorreo");
        configuracion.Property(entidad => entidad.IniciadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.FinalizadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.MotivoFallo)
            .HasMaxLength(500);
        configuracion.HasOne<EntregaCorreo>().WithMany()
            .HasForeignKey("NotificacionId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_IntentoEntregaCorreo_EntregaCorreo_NotificacionId");
        configuracion.HasIndex(["NotificacionId"], "UX_IntentoEntregaCorreo_AbiertoPorEntrega")
            .IsUnique()
            .HasFilter("[FinalizadoEn] IS NULL");
        configuracion.HasIndex(["IniciadoEn"], "IX_IntentoEntregaCorreo_AbiertoIniciadoEn")
            .HasFilter("[FinalizadoEn] IS NULL");
    }
}
