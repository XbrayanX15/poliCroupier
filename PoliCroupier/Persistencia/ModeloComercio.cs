using Microsoft.EntityFrameworkCore;
using PoliCroupier.Dominio;

namespace PoliCroupier.Persistencia;

public sealed partial class ContextoPoliCroupier
{
    private static void ConfigurarComercio(ModelBuilder m)
    {
        var categoria = m.Entity<CategoriaArticulo>();
        categoria.ToTable("CategoriaArticulo");
        categoria.Property(x => x.Nombre).HasMaxLength(80);
        categoria.HasIndex(x => x.Nombre).IsUnique();

        var articulo = m.Entity<ArticuloSimulado>();
        articulo.HasKey(x => x.ArticuloId);
        articulo.ToTable("ArticuloSimulado", t => t.HasCheckConstraint("CK_ArticuloSimulado_Modalidad",
            "([Modalidad]=1 AND [Precio] IS NOT NULL AND [Precio]>0) OR ([Modalidad]=2 AND [Precio] IS NULL)"));
        articulo.Property(x => x.Imagen).HasMaxLength(128);
        articulo.Property(x => x.Precio).HasPrecision(12, 2);
        articulo.HasOne(x => x.Publicacion).WithOne().HasForeignKey<ArticuloSimulado>(x => x.PublicacionId).OnDelete(DeleteBehavior.NoAction);
        articulo.HasOne(x => x.Categoria).WithMany().HasForeignKey(x => x.CategoriaArticuloId).OnDelete(DeleteBehavior.NoAction);
        articulo.HasIndex(x => x.PublicacionId).IsUnique();
        articulo.HasIndex(x => new { x.Modalidad, x.CategoriaArticuloId });

        var compra = m.Entity<CompraSimulada>();
        compra.ToTable("CompraSimulada", t => t.HasCheckConstraint("CK_CompraSimulada_Importe", "[ImporteAcordado]>0"));
        compra.HasKey(x => x.OperacionId);
        compra.Property(x => x.OperacionId).ValueGeneratedNever();
        compra.Property(x => x.ImporteAcordado).HasPrecision(12, 2);
        compra.HasOne<OperacionSimulada>().WithOne().HasForeignKey<CompraSimulada>(x => x.OperacionId).OnDelete(DeleteBehavior.NoAction);
        compra.HasOne<ArticuloSimulado>().WithOne().HasForeignKey<CompraSimulada>(x => x.ArticuloId).OnDelete(DeleteBehavior.NoAction);
        compra.HasIndex(x => x.ArticuloId).IsUnique();

        var subasta = m.Entity<SubastaSimulada>();
        subasta.HasKey(x => x.SubastaId);
        subasta.ToTable("SubastaSimulada", t =>
        {
            t.HasCheckConstraint("CK_SubastaSimulada_Plazo", "[CierraEn]>[AbreEn] AND [PrecioInicial]>0 AND [IncrementoMinimo]>0");
            t.HasCheckConstraint("CK_SubastaSimulada_Adjudicacion", "([Estado]=2 AND [OperacionId] IS NOT NULL) OR ([Estado] IN (1,3,4) AND [OperacionId] IS NULL)");
        });
        subasta.Property(x => x.AbreEn).HasColumnType("datetime2(3)");
        subasta.Property(x => x.ModalidadSubasta).HasDefaultValue((byte)1);
        subasta.Property(x => x.CierraEn).HasColumnType("datetime2(3)");
        subasta.Property(x => x.PrecioInicial).HasPrecision(12, 2);
        subasta.Property(x => x.IncrementoMinimo).HasPrecision(12, 2);
        subasta.HasOne<ArticuloSimulado>().WithOne().HasForeignKey<SubastaSimulada>(x => x.ArticuloId).OnDelete(DeleteBehavior.NoAction);
        subasta.HasOne<OperacionSimulada>().WithOne().HasForeignKey<SubastaSimulada>(x => x.OperacionId).OnDelete(DeleteBehavior.NoAction);
        subasta.HasIndex(x => x.ArticuloId).IsUnique();
        subasta.HasIndex(x => x.OperacionId).IsUnique().HasFilter("[OperacionId] IS NOT NULL");
        subasta.HasIndex(x => new { x.Estado, x.CierraEn });

        var puja = m.Entity<PujaSimulada>();
        puja.HasKey(x => x.PujaId);
        puja.ToTable("PujaSimulada", t => t.HasCheckConstraint("CK_PujaSimulada_Importe", "[Importe]>0"));
        puja.Property(x => x.Importe).HasPrecision(12, 2);
        puja.Property(x => x.PresentadaEn).HasColumnType("datetime2(3)");
        puja.HasOne<SubastaSimulada>().WithMany().HasForeignKey(x => x.SubastaId).OnDelete(DeleteBehavior.NoAction);
        puja.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.NoAction);
        puja.HasIndex(x => new { x.SubastaId, x.Importe }).IsUnique();
        puja.HasIndex(x => new { x.UsuarioId, x.PujaId });

        var evento = m.Entity<EventoDeportivoSimulado>();
        evento.HasKey(x => x.EventoDeportivoId);
        m.HasSequence<int>("SecuenciaEventoDeportivo", "dbo").StartsAt(1);
        evento.Property(x => x.EventoDeportivoId).HasDefaultValueSql("NEXT VALUE FOR dbo.SecuenciaEventoDeportivo");
        evento.ToTable("EventoDeportivoSimulado", t => t.HasCheckConstraint("CK_EventoDeportivoSimulado_Programacion",
            "[Deporte] IN (1,2,3) AND [CierraEn]<=[ComienzaEn] AND [Local]<>[Visitante]"));
        evento.Property(x => x.Local).HasMaxLength(100);
        evento.Property(x => x.Visitante).HasMaxLength(100);
        evento.Property(x => x.Imagen).HasMaxLength(128);
        evento.Property(x => x.ComienzaEn).HasColumnType("datetime2(3)");
        evento.Property(x => x.CierraEn).HasColumnType("datetime2(3)");
        evento.HasIndex(x => new { x.Deporte, x.ComienzaEn });
        evento.HasOne<OpcionPronostico>().WithMany().HasForeignKey(x => new { x.EventoDeportivoId, x.Resultado }).OnDelete(DeleteBehavior.NoAction);

        var opcion = m.Entity<OpcionPronostico>();
        opcion.ToTable("OpcionPronostico", t => t.HasCheckConstraint("CK_OpcionPronostico_Cuota", "[NumeroOpcion]>0 AND [Cuota]>=1"));
        opcion.HasKey(x => new { x.EventoDeportivoId, x.NumeroOpcion });
        opcion.Property(x => x.Etiqueta).HasMaxLength(100);
        opcion.Property(x => x.Cuota).HasPrecision(7, 2);
        opcion.HasOne<EventoDeportivoSimulado>().WithMany().HasForeignKey(x => x.EventoDeportivoId).OnDelete(DeleteBehavior.NoAction);

        var pronostico = m.Entity<PronosticoSimulado>();
        pronostico.ToTable("PronosticoSimulado", t => t.HasCheckConstraint("CK_PronosticoSimulado_Valores", "[ImporteFicticio]>0 AND [CuotaAcordada]>=1"));
        pronostico.HasKey(x => x.OperacionId);
        pronostico.Property(x => x.OperacionId).ValueGeneratedNever();
        pronostico.Property(x => x.ImporteFicticio).HasPrecision(12, 2);
        pronostico.Property(x => x.CuotaAcordada).HasPrecision(7, 2);
        pronostico.HasOne<ParticipacionOperacion>().WithMany().HasForeignKey(x => new { x.OperacionId, x.UsuarioId }).OnDelete(DeleteBehavior.NoAction);
        pronostico.HasOne<OpcionPronostico>().WithMany().HasForeignKey(x => new { x.EventoDeportivoId, x.NumeroOpcion }).OnDelete(DeleteBehavior.NoAction);
        pronostico.HasIndex(x => new { x.EventoDeportivoId, x.UsuarioId }).IsUnique();
    }
}
