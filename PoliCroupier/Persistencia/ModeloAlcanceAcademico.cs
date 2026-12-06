using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarAlcanceAcademico(ModelBuilder modelo)
    {
        var revision = modelo.Entity<RevisionComercial>();
        revision.ToTable("RevisionComercial", t => t.HasCheckConstraint("CK_RevisionComercial_Decision",
            "[ValorPropuesto]>0 AND (([RevisadaEn] IS NULL AND [RevisorId] IS NULL AND [ValorEstimado] IS NULL AND [Autenticado] IS NULL AND [ValuacionAceptada] IS NULL AND [SubastaValidada] IS NULL AND [Justificacion] IS NULL) OR ([RevisadaEn]>=[PresentadaEn] AND [RevisorId] IS NOT NULL AND [ValorEstimado]>0 AND [Autenticado] IS NOT NULL AND [ValuacionAceptada] IS NOT NULL AND [Justificacion] IS NOT NULL))"));
        revision.HasOne<ArticuloSimulado>().WithMany().HasForeignKey(x => x.ArticuloId).OnDelete(DeleteBehavior.NoAction);
        revision.HasOne<Usuario>().WithMany().HasForeignKey(x => x.RevisorId).OnDelete(DeleteBehavior.NoAction);
        revision.HasIndex(x => x.ArticuloId).IsUnique().HasFilter("[RevisadaEn] IS NULL");
        revision.Property(x => x.ValorPropuesto).HasPrecision(12, 2);
        revision.Property(x => x.ValorEstimado).HasPrecision(12, 2);
        revision.Property(x => x.Justificacion).HasMaxLength(1000);
        var dispositivo = modelo.Entity<DispositivoConfiable>();
        dispositivo.ToTable("DispositivoConfiable", t => t.HasCheckConstraint("CK_DispositivoConfiable_Vigencia",
            "[ExpiraEn]=DATEADD(day,60,[EmitidoEn]) AND ([RevocadoEn] IS NULL OR [RevocadoEn]>=[EmitidoEn])"));
        dispositivo.Property(x => x.DispositivoConfiableId).ValueGeneratedNever();
        dispositivo.Property(x => x.Verificador).HasColumnType("binary(32)");
        dispositivo.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        dispositivo.HasIndex(x => new { x.UsuarioId, x.ExpiraEn });
        var perfil = modelo.Entity<PerfilIdentidad>();
        perfil.ToTable("PerfilIdentidad").HasKey(x => x.UsuarioId);
        perfil.HasOne<Usuario>().WithOne().HasForeignKey<PerfilIdentidad>(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        perfil.Property(x => x.Nombres).HasMaxLength(60);
        perfil.Property(x => x.ApellidoPaterno).HasMaxLength(45);
        perfil.Property(x => x.ApellidoMaterno).HasMaxLength(45);

        var expediente = modelo.Entity<ExpedienteIdentidad>();
        expediente.ToTable("ExpedienteIdentidad", t => t.HasCheckConstraint("CK_ExpedienteIdentidad_Decision",
            "([Estado]=0 AND [RevisorId] IS NULL AND [RevisadoEn] IS NULL AND [Justificacion] IS NULL) OR ([Estado] IN (1,2) AND [RevisorId] IS NOT NULL AND [RevisorId]<>[UsuarioId] AND [RevisadoEn] IS NOT NULL AND [RevisadoEn]>=[PresentadoEn] AND [Justificacion] IS NOT NULL)"));
        expediente.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        expediente.HasOne<Usuario>().WithMany().HasForeignKey(x => x.RevisorId).OnDelete(DeleteBehavior.NoAction);
        expediente.HasIndex(x => x.UsuarioId).IsUnique().HasFilter("[Estado]=0");
        expediente.Property(x => x.Nombres).HasMaxLength(60);
        expediente.Property(x => x.ApellidoPaterno).HasMaxLength(45);
        expediente.Property(x => x.ApellidoMaterno).HasMaxLength(45);
        expediente.Property(x => x.CurpFicticia).HasMaxLength(37);
        expediente.Property(x => x.TarjetaDemo).HasMaxLength(40);
        expediente.Property(x => x.Justificacion).HasMaxLength(1000);
        expediente.Property(x => x.PresentadoEn).HasColumnType("datetime2(3)");
        expediente.Property(x => x.RevisadoEn).HasColumnType("datetime2(3)");

        var documento = modelo.Entity<DocumentoIdentidad>();
        documento.ToTable("DocumentoIdentidad", t => t.HasCheckConstraint("CK_DocumentoIdentidad_Tipo", "[Tipo] IN (1,2)"));
        documento.HasKey(x => new { x.ExpedienteIdentidadId, x.Tipo });
        documento.HasOne<ExpedienteIdentidad>().WithMany().HasForeignKey(x => x.ExpedienteIdentidadId).OnDelete(DeleteBehavior.NoAction);
        documento.Property(x => x.ClavePrivada).HasMaxLength(32);
        documento.HasIndex(x => x.ClavePrivada).IsUnique();

        var cumplimiento = modelo.Entity<CumplimientoOperacionSimulada>();
        cumplimiento.ToTable("CumplimientoOperacionSimulada", t =>
        {
            t.HasCheckConstraint("CK_Cumplimiento_Importe", "[Importe] > 0");
            t.HasCheckConstraint("CK_Cumplimiento_Hitos", "([PagadaEn] IS NULL AND [ConfirmadorPagoId] IS NULL AND [EnvioVenceEn] IS NULL OR [PagadaEn] IS NOT NULL AND [ConfirmadorPagoId] IS NOT NULL AND [PagadaEn]>=[AcordadaEn]) AND ([EnviadaEn] IS NULL AND [ConfirmadorEnvioId] IS NULL AND [EntregaVenceEn] IS NULL AND [ReferenciaEnvio] IS NULL OR [EnviadaEn] IS NOT NULL AND [PagadaEn] IS NOT NULL AND [EnviadaEn]>=[PagadaEn] AND [ConfirmadorEnvioId] IS NOT NULL AND [EntregaVenceEn] IS NOT NULL AND [ReferenciaEnvio] IS NOT NULL) AND ([EntregadaEn] IS NULL AND [ConfirmadorEntregaId] IS NULL OR [EntregadaEn] IS NOT NULL AND [EnviadaEn] IS NOT NULL AND [EntregadaEn]>=[EnviadaEn] AND [ConfirmadorEntregaId] IS NOT NULL)");
        });
        cumplimiento.ToTable(t => t.HasCheckConstraint("CK_Cumplimiento_ConfirmacionVendedor",
            "([PagoConfirmadoEn] IS NULL AND [ReceptorPagoId] IS NULL) OR ([PagoConfirmadoEn] IS NOT NULL AND [ReceptorPagoId] IS NOT NULL AND [PagadaEn] IS NOT NULL AND [PagoConfirmadoEn] >= [PagadaEn] AND [EnvioVenceEn] IS NOT NULL AND ([EnviadaEn] IS NULL OR [EnviadaEn] >= [PagoConfirmadoEn]))"));
        cumplimiento.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ReceptorPagoId).OnDelete(DeleteBehavior.NoAction);
        cumplimiento.Property(x => x.PagoConfirmadoEn).HasColumnType("datetime2(3)");
        cumplimiento.HasKey(x => x.OperacionId);
        cumplimiento.HasOne<OperacionSimulada>().WithOne().HasForeignKey<CumplimientoOperacionSimulada>(x => x.OperacionId).OnDelete(DeleteBehavior.NoAction);
        cumplimiento.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ConfirmadorPagoId).OnDelete(DeleteBehavior.NoAction);
        cumplimiento.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ConfirmadorEnvioId).OnDelete(DeleteBehavior.NoAction);
        cumplimiento.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ConfirmadorEntregaId).OnDelete(DeleteBehavior.NoAction);
        cumplimiento.Property(x => x.ReferenciaEnvio).HasMaxLength(45);
        cumplimiento.Property(x => x.Importe).HasPrecision(12, 2);

        var caso = modelo.Entity<CasoIncumplimiento>();
        caso.ToTable("CasoIncumplimiento", t => t.HasCheckConstraint("CK_CasoIncumplimiento_Estado",
            "[Tipo] IN (1,2,3) AND (([CerradoEn] IS NULL AND [Decision] IS NULL) OR ([CerradoEn] IS NOT NULL AND [Decision] IS NOT NULL AND [ResponsableId] IS NOT NULL))"));
        caso.HasKey(x => new { x.OperacionId, x.Tipo });
        caso.HasOne<CumplimientoOperacionSimulada>().WithMany().HasForeignKey(x => x.OperacionId).OnDelete(DeleteBehavior.NoAction);
        caso.HasOne<Usuario>().WithMany().HasForeignKey(x => x.ResponsableId).OnDelete(DeleteBehavior.NoAction);
        caso.Property(x => x.Decision).HasMaxLength(1000);
        modelo.Entity<Reporte>().HasOne<CasoIncumplimiento>().WithMany()
            .HasForeignKey(x => new { x.OperacionReportadaId, x.TipoCasoIncumplimiento })
            .OnDelete(DeleteBehavior.NoAction);

        var propuesta = modelo.Entity<PropuestaSancion>();
        propuesta.HasOne<CasoIncumplimiento>().WithMany().HasForeignKey(p => new { p.CasoOperacionId, p.CasoTipo })
            .OnDelete(DeleteBehavior.NoAction);
        propuesta.HasIndex(p => new { p.CasoOperacionId, p.CasoTipo }).IsUnique().HasFilter("[CasoOperacionId] IS NOT NULL");
        propuesta.ToTable("PropuestaSancion", t => t.HasCheckConstraint("CK_PropuestaSancion_CasoExclusivo",
            "([CasoOperacionId] IS NULL AND [CasoTipo] IS NULL) OR ([CasoOperacionId] IS NOT NULL AND [CasoTipo] IS NOT NULL AND [ReporteOrigenId] IS NULL)"));
    }
}
