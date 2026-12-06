using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarSanciones(ModelBuilder modelo)
    {
        ConfigurarNivelGravedad(modelo);
        ConfigurarReglaPoliticaSancion(modelo);
        ConfigurarPropuestaSancion(modelo);
        ConfigurarSancionAplicada(modelo);
    }

    private static void ConfigurarNivelGravedad(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<NivelGravedad>();
        configuracion.ToTable("NivelGravedad", tabla =>
        {
            tabla.HasCheckConstraint("CK_NivelGravedad_OrdenPermitido",
                "[OrdenGravedad] > 0");
        });
        configuracion.HasKey("NivelGravedadId").HasName("PK_NivelGravedad");
        configuracion.Property(entidad => entidad.NivelGravedadId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.CodigoNivel)
            .HasMaxLength(32)
            .UseCollation("Latin1_General_100_CI_AS");
        configuracion.Property(entidad => entidad.NombreNivel)
            .HasMaxLength(100);
        configuracion.Property(entidad => entidad.RetiradoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasIndex(["CodigoNivel"], "UX_NivelGravedad_CodigoNivel")
            .IsUnique();
        configuracion.HasIndex(["OrdenGravedad"], "UX_NivelGravedad_OrdenActivo")
            .IsUnique()
            .HasFilter("[RetiradoEn] IS NULL");
    }

    private static void ConfigurarReglaPoliticaSancion(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<ReglaPoliticaSancion>();
        configuracion.ToTable("ReglaPoliticaSancion", tabla =>
        {
            tabla.HasCheckConstraint("CK_ReglaPoliticaSancion_DuracionPermitida",
                "[DuracionAutorizada] IS NULL OR [DuracionAutorizada] IN (1, 2, 3, 4)");
            tabla.HasCheckConstraint("CK_ReglaPoliticaSancion_IntervaloCoherente",
                "[RetiradaEn] IS NULL OR [RetiradaEn] >= [VigenteDesde]");
        });
        configuracion.HasKey("ReglaPoliticaId").HasName("PK_ReglaPoliticaSancion");
        configuracion.Property(entidad => entidad.ReglaPoliticaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.TipoMedida)
            .HasComputedColumnSql("CONVERT(tinyint, CASE WHEN [DuracionAutorizada] IS NULL THEN 2 ELSE 1 END)", stored: false);
        configuracion.Property(entidad => entidad.VigenteDesde)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.RetiradaEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<NivelGravedad>().WithMany()
            .HasForeignKey("NivelGravedadId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_ReglaPoliticaSancion_NivelGravedad_NivelGravedadId");
        configuracion.HasIndex(["NivelGravedadId", "DuracionAutorizada"], "UX_ReglaPoliticaSancion_SuspensionActiva")
            .IsUnique()
            .HasFilter("[DuracionAutorizada] IS NOT NULL AND [RetiradaEn] IS NULL");
        configuracion.HasIndex(["NivelGravedadId"], "UX_ReglaPoliticaSancion_BajaActiva")
            .IsUnique()
            .HasFilter("[DuracionAutorizada] IS NULL AND [RetiradaEn] IS NULL");
        configuracion.HasIndex(["NivelGravedadId", "VigenteDesde"], "IX_ReglaPoliticaSancion_Nivel_VigenteDesde");
    }

    private static void ConfigurarPropuestaSancion(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<PropuestaSancion>();
        configuracion.ToTable("PropuestaSancion", tabla =>
        {
            tabla.HasCheckConstraint("CK_PropuestaSancion_DecisionCompleta",
                "([DecisionAdministrativa] IS NULL AND [AdministradorDecisorId] IS NULL AND [DecididaEn] IS NULL AND [JustificacionDecision] IS NULL) OR ([DecisionAdministrativa] IS NOT NULL AND [DecisionAdministrativa] IN (1, 2) AND [AdministradorDecisorId] IS NOT NULL AND [DecididaEn] IS NOT NULL AND [DecididaEn] >= [PresentadaEn] AND [JustificacionDecision] IS NOT NULL)");
        });
        configuracion.HasKey("PropuestaId").HasName("PK_PropuestaSancion");
        configuracion.Property(entidad => entidad.PropuestaId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.UsuarioAfectadoId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.ModeradorProponenteId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.PresentadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.JustificacionPropuesta)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.ResumenAntecedentes)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.AdministradorDecisorId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.DecididaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.JustificacionDecision)
            .HasMaxLength(2000);
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioAfectadoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PropuestaSancion_Usuario_UsuarioAfectadoId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("ModeradorProponenteId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PropuestaSancion_Usuario_ModeradorProponenteId");
        configuracion.HasOne<ReglaPoliticaSancion>().WithMany()
            .HasForeignKey("ReglaPoliticaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PropuestaSancion_ReglaPoliticaSancion_ReglaPoliticaId");
        configuracion.HasOne<Reporte>().WithMany()
            .HasForeignKey("ReporteOrigenId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PropuestaSancion_Reporte_ReporteOrigenId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("AdministradorDecisorId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_PropuestaSancion_Usuario_AdministradorDecisorId");
        configuracion.HasIndex(["UsuarioAfectadoId", "PresentadaEn"], "IX_PropuestaSancion_Afectado_PresentadaEn");
        configuracion.HasIndex(["PresentadaEn"], "IX_PropuestaSancion_Pendientes")
            .HasFilter("[DecisionAdministrativa] IS NULL");
        configuracion.HasIndex(["ReporteOrigenId"], "IX_PropuestaSancion_ReporteOrigenId");
    }

    private static void ConfigurarSancionAplicada(ModelBuilder modelo)
    {
        var configuracion = modelo.Entity<SancionAplicada>();
        configuracion.ToTable("SancionAplicada", tabla =>
        {
            tabla.HasCheckConstraint("CK_SancionAplicada_OrigenExclusivo",
                "([PropuestaId] IS NOT NULL AND [UsuarioAdvertidoId] IS NULL AND [ReporteAdvertenciaId] IS NULL) OR ([PropuestaId] IS NULL AND [UsuarioAdvertidoId] IS NOT NULL AND [ReporteAdvertenciaId] IS NOT NULL)");
            tabla.HasCheckConstraint("CK_SancionAplicada_RevocacionCompleta",
                "([RevocadaEn] IS NULL AND [AdministradorRevocadorId] IS NULL AND [MotivoRevocacion] IS NULL) OR ([RevocadaEn] IS NOT NULL AND [RevocadaEn] >= [AplicadaEn] AND [AdministradorRevocadorId] IS NOT NULL AND [MotivoRevocacion] IS NOT NULL)");
            tabla.HasCheckConstraint("CK_SancionAplicada_VencimientoCoherente",
                "[VencimientoProcesadoEn] IS NULL OR ([PropuestaId] IS NOT NULL AND [RevocadaEn] IS NULL AND [VencimientoProcesadoEn] >= [AplicadaEn])");
        });
        configuracion.HasKey("SancionId").HasName("PK_SancionAplicada");
        configuracion.Property(entidad => entidad.SancionId).UseIdentityColumn();
        configuracion.Property(entidad => entidad.AplicadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.UsuarioAdvertidoId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.RevocadaEn)
            .HasColumnType("datetime2(3)");
        configuracion.Property(entidad => entidad.AdministradorRevocadorId)
            .HasMaxLength(128);
        configuracion.Property(entidad => entidad.MotivoRevocacion)
            .HasMaxLength(2000);
        configuracion.Property(entidad => entidad.VencimientoProcesadoEn)
            .HasColumnType("datetime2(3)");
        configuracion.HasOne<PropuestaSancion>().WithOne()
            .HasForeignKey<SancionAplicada>("PropuestaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_SancionAplicada_PropuestaSancion_PropuestaId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("UsuarioAdvertidoId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_SancionAplicada_Usuario_UsuarioAdvertidoId");
        configuracion.HasOne<Reporte>().WithOne()
            .HasForeignKey<SancionAplicada>("ReporteAdvertenciaId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_SancionAplicada_Reporte_ReporteAdvertenciaId");
        configuracion.HasOne<Usuario>().WithMany()
            .HasForeignKey("AdministradorRevocadorId")
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_SancionAplicada_Usuario_AdministradorRevocadorId");
        configuracion.HasIndex(["PropuestaId"], "UX_SancionAplicada_PropuestaId")
            .IsUnique()
            .HasFilter("[PropuestaId] IS NOT NULL");
        configuracion.HasIndex(["ReporteAdvertenciaId"], "UX_SancionAplicada_ReporteAdvertenciaId")
            .IsUnique()
            .HasFilter("[ReporteAdvertenciaId] IS NOT NULL");
        configuracion.HasIndex(["UsuarioAdvertidoId", "AplicadaEn"], "IX_SancionAplicada_UsuarioAdvertidoId_AplicadaEn");
    }
}
