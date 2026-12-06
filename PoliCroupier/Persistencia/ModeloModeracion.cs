using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarModeracion(ModelBuilder modelo)
    {
        ConfigurarReporte(modelo);
        ConfigurarObservacionReporte(modelo);
        ConfigurarIntercambioInformacionReporte(modelo);
        ConfigurarEvidenciaReporte(modelo);
        ConfigurarAvisoEntreResponsables(modelo);
    }

    private static void ConfigurarReporte(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<Reporte>();
        configuracion.ToTable("Reporte", tabla =>
        {
            tabla.HasCheckConstraint("CK_Reporte_DestinoExclusivo",
                "CASE WHEN [UsuarioReportadoId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [PublicacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [OperacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [CalificacionReportadaId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [ResenaReportadaId] IS NULL THEN 0 ELSE 1 END = 1");
            tabla.HasCheckConstraint("CK_Reporte_CuentaReportadaDistinta",
                "[UsuarioReportadoId] IS NULL OR [UsuarioReportadoId] <> [DenuncianteUsuarioId]");
            tabla.HasCheckConstraint("CK_Reporte_MotivoCompatible",
                "([MotivoCodigo] IN (1,9) AND [UsuarioReportadoId] IS NOT NULL) OR ([MotivoCodigo] IN (2,3) AND ([PublicacionReportadaId] IS NOT NULL OR [ResenaReportadaId] IS NOT NULL)) OR ([MotivoCodigo] IN (10,11) AND [PublicacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] IN (4,6,7,8,12,13,14) AND [OperacionReportadaId] IS NOT NULL) OR ([MotivoCodigo] = 5 AND [CalificacionReportadaId] IS NOT NULL)");
            tabla.HasCheckConstraint("CK_Reporte_CasoIncumplimiento",
                "([MotivoCodigo] IN (6,7,8) AND [TipoCasoIncumplimiento] IS NOT NULL AND [TipoCasoIncumplimiento]=[MotivoCodigo]-5) OR ([MotivoCodigo] NOT IN (6,7,8) AND [TipoCasoIncumplimiento] IS NULL)");
            tabla.HasCheckConstraint("CK_Reporte_TomaCoherente",
                "([Estado] = 1 AND [ResponsableUsuarioId] IS NULL AND [TomadoEn] IS NULL) OR ([Estado] IN (2, 3, 4, 5) AND [ResponsableUsuarioId] IS NOT NULL AND [TomadoEn] IS NOT NULL AND [TomadoEn] >= [RegistradoEn])");
            tabla.HasCheckConstraint("CK_Reporte_CierreCoherente",
                "([Estado] IN (1, 2, 3) AND [CerradoEn] IS NULL AND [JustificacionCierre] IS NULL AND [MedidaAplicada] IS NULL) OR ([Estado] IN (4, 5) AND [CerradoEn] IS NOT NULL AND [TomadoEn] IS NOT NULL AND [CerradoEn] >= [TomadoEn] AND [JustificacionCierre] IS NOT NULL AND (([Estado] = 4 AND [MedidaAplicada] IS NOT NULL) OR ([Estado] = 5 AND [MedidaAplicada] IS NULL)))");
            tabla.HasCheckConstraint("CK_Reporte_MedidaCompatible",
                "[MedidaAplicada] IS NULL OR ([MedidaAplicada] = 1 AND ([UsuarioReportadoId] IS NOT NULL OR [PublicacionReportadaId] IS NOT NULL OR [OperacionReportadaId] IS NOT NULL)) OR ([MedidaAplicada] = 2 AND [PublicacionReportadaId] IS NOT NULL) OR ([MedidaAplicada] = 3 AND [ResenaReportadaId] IS NOT NULL) OR ([MedidaAplicada] = 4 AND [CalificacionReportadaId] IS NOT NULL)");
        });
        configuracion.HasKey("ReporteId").HasName("PK_Reporte");
        configuracion.Property(entidad => entidad.ReporteId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.DenuncianteUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.Descripcion)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.RegistradoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.Estado)
            .HasDefaultValue((byte)1, "DF_Reporte_Estado");
        configuracion.Property(entidad => entidad.UsuarioReportadoId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.ResponsableUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.TomadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.CerradoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.JustificacionCierre)
            .HasMaxLength(2000);
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("DenuncianteUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_Usuario_DenuncianteUsuarioId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioReportadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_Usuario_UsuarioReportadoId");
        configuracion.HasOne<PublicacionSimulada>().WithMany()
            .HasForeignKey("PublicacionReportadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_PublicacionSimulada_PublicacionReportadaId");
        configuracion.HasOne<OperacionSimulada>().WithMany()
            .HasForeignKey("OperacionReportadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_OperacionSimulada_OperacionReportadaId");
        configuracion.HasOne<Calificacion>().WithMany()
            .HasForeignKey("CalificacionReportadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_Calificacion_CalificacionReportadaId");
        configuracion.HasOne<Resena>().WithMany()
            .HasForeignKey("ResenaReportadaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_Resena_ResenaReportadaId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("ResponsableUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Reporte_Usuario_ResponsableUsuarioId");
        configuracion.HasIndex(["DenuncianteUsuarioId", "UsuarioReportadoId", "MotivoCodigo"], "UX_Reporte_AbiertoPorUsuario")
            .IsUnique()
            .HasFilter("[UsuarioReportadoId] IS NOT NULL AND [Estado] IN (1, 2, 3)");
        configuracion.HasIndex(["DenuncianteUsuarioId", "PublicacionReportadaId", "MotivoCodigo"], "UX_Reporte_AbiertoPorPublicacion")
            .IsUnique()
            .HasFilter("[PublicacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");
        configuracion.HasIndex(["DenuncianteUsuarioId", "OperacionReportadaId", "MotivoCodigo"], "UX_Reporte_AbiertoPorOperacion")
            .IsUnique()
            .HasFilter("[OperacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");
        configuracion.HasIndex(["DenuncianteUsuarioId", "CalificacionReportadaId", "MotivoCodigo"], "UX_Reporte_AbiertoPorCalificacion")
            .IsUnique()
            .HasFilter("[CalificacionReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");
        configuracion.HasIndex(["DenuncianteUsuarioId", "ResenaReportadaId", "MotivoCodigo"], "UX_Reporte_AbiertoPorResena")
            .IsUnique()
            .HasFilter("[ResenaReportadaId] IS NOT NULL AND [Estado] IN (1, 2, 3)");
        configuracion.HasIndex(["DenuncianteUsuarioId", "RegistradoEn"], "IX_Reporte_Denunciante_RegistradoEn");
        configuracion.HasIndex(["ResponsableUsuarioId", "Estado"], "IX_Reporte_Responsable_Estado");
        configuracion.HasIndex(["Estado", "RegistradoEn"], "IX_Reporte_Estado_RegistradoEn");
    }

    private static void ConfigurarObservacionReporte(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<ObservacionReporte>();
        configuracion.ToTable("ObservacionReporte");
        configuracion.HasKey("ObservacionId").HasName("PK_ObservacionReporte");
        configuracion.Property(entidad => entidad.ObservacionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.Texto)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.RegistradaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_ObservacionReporte_Reporte_ReporteId");
        configuracion.HasIndex(["ReporteId", "RegistradaEn"], "IX_ObservacionReporte_ReporteId_RegistradaEn");
    }

    private static void ConfigurarIntercambioInformacionReporte(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<IntercambioInformacionReporte>();
        configuracion.ToTable("IntercambioInformacionReporte", tabla =>
        {
            tabla.HasCheckConstraint("CK_IntercambioInformacionReporte_NumeroPositivo",
                "[NumeroIntercambio] > 0");
            tabla.HasCheckConstraint("CK_IntercambioInformacionReporte_RespuestaCoherente",
                "([RespondidoEn] IS NULL AND [TextoRespuesta] IS NULL) OR ([RespondidoEn] IS NOT NULL AND [RespondidoEn] >= [SolicitadoEn])");
        });
        configuracion.ToTable(t => t.HasCheckConstraint("CK_Intercambio_CierreCoherente",
            "[CerradoSinRespuestaEn] IS NULL OR ([UsuarioReportadoDestinatarioId] IS NOT NULL AND [RespondidoEn] IS NULL AND [CerradoSinRespuestaEn] >= [SolicitadoEn])"));
        configuracion.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioReportadoDestinatarioId).OnDelete(DeleteBehavior.NoAction);
        configuracion.Property(x => x.CerradoSinRespuestaEn).HasColumnType("datetime2(3)");
        configuracion.HasKey("ReporteId", "NumeroIntercambio").HasName("PK_IntercambioInformacionReporte");
        configuracion.Property(entidad => entidad.DatosSolicitados)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.JustificacionSolicitud)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.SolicitadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.TextoRespuesta)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.RespondidoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_IntercambioInformacionReporte_Reporte_ReporteId");
        configuracion.HasIndex(["ReporteId"], "UX_IntercambioInformacionReporte_Pendiente")
            .IsUnique()
            .HasFilter("[RespondidoEn] IS NULL AND [CerradoSinRespuestaEn] IS NULL");
    }

    private static void ConfigurarEvidenciaReporte(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<EvidenciaReporte>();
        configuracion.ToTable("EvidenciaReporte", tabla =>
        {
            tabla.HasCheckConstraint("CK_EvidenciaReporte_PosicionPermitida",
                "[PosicionEvidencia] BETWEEN 1 AND 3");
            tabla.HasCheckConstraint("CK_EvidenciaReporte_FormatoPermitido",
                "[FormatoValidado] IN (1, 2, 3)");
            tabla.HasCheckConstraint("CK_EvidenciaReporte_TamanoPermitido",
                "[TamanoArchivo] BETWEEN 1 AND 5000000");
        });
        configuracion.HasKey("EvidenciaId").HasName("PK_EvidenciaReporte");
        configuracion.Property(entidad => entidad.EvidenciaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.UbicacionProtegida)
            .HasMaxLength(256);
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EvidenciaReporte_Reporte_ReporteId");
        configuracion.HasOne<IntercambioInformacionReporte>().WithMany()
            .HasForeignKey("ReporteId", "NumeroIntercambio")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_EvidenciaReporte_IntercambioInformacionReporte_ReporteId_NumeroIntercambio");
        configuracion.HasIndex(["UbicacionProtegida"], "UX_EvidenciaReporte_UbicacionProtegida")
            .IsUnique();
        configuracion.HasIndex(["ReporteId", "PosicionEvidencia"], "UX_EvidenciaReporte_EnvioInicial")
            .IsUnique()
            .HasFilter("[NumeroIntercambio] IS NULL");
        configuracion.HasIndex(["ReporteId", "NumeroIntercambio", "PosicionEvidencia"], "UX_EvidenciaReporte_Respuesta")
            .IsUnique()
            .HasFilter("[NumeroIntercambio] IS NOT NULL");
    }

    private static void ConfigurarAvisoEntreResponsables(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<AvisoEntreResponsables>();
        configuracion.ToTable("AvisoEntreResponsables", tabla =>
        {
            tabla.HasCheckConstraint("CK_AvisoEntreResponsables_CuentasDistintas",
                "[RemitenteUsuarioId] <> [DestinatarioUsuarioId]");
        });
        configuracion.HasKey("AvisoId").HasName("PK_AvisoEntreResponsables");
        configuracion.Property(entidad => entidad.AvisoId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.RemitenteUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.DestinatarioUsuarioId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.TextoAviso)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.EnviadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_AvisoEntreResponsables_Reporte_ReporteId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("RemitenteUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_AvisoEntreResponsables_Usuario_RemitenteUsuarioId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("DestinatarioUsuarioId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_AvisoEntreResponsables_Usuario_DestinatarioUsuarioId");
        configuracion.HasIndex(["ReporteId", "EnviadoEn"], "IX_AvisoEntreResponsables_ReporteId_EnviadoEn");
    }
}
